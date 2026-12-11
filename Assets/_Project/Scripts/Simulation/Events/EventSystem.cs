using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.Events
{
    public sealed class EventSystem
    {
        private readonly List<GameEventDefinition> _catalog;
        private readonly Dictionary<string, int> _lastTriggeredDay;
        private readonly List<string> _eventHistory;

        public GameEventDefinition ActiveEvent { get; private set; }
        public IList<string> EventHistory { get { return _eventHistory; } }

        public event Action<GameEventDefinition> OnEventTriggered;
        public event Action<string> OnEventResolved;

        public EventSystem()
        {
            _catalog = NavjeevanEventCatalog.CreateCatalog();
            _lastTriggeredDay = new Dictionary<string, int>();
            _eventHistory = new List<string>();
        }

        public int CatalogCount { get { return _catalog.Count; } }

        public GameEventDefinition TryTriggerRandomEvent(
            int ageYears,
            NavjeevanLocationId currentZone,
            float health,
            int totalSimDay,
            DeterministicRng rng)
        {
            if (ActiveEvent != null) return null;

            var eligible = new List<GameEventDefinition>();
            for (int i = 0; i < _catalog.Count; i++)
            {
                GameEventDefinition ev = _catalog[i];
                if (ageYears < ev.MinAge || ageYears > ev.MaxAge) continue;
                if (ev.RestrictToLocation && ev.RequiredLocation != currentZone) continue;
                if (ev.MaxHealthRequired > 0f && health > ev.MaxHealthRequired) continue;

                int lastDay;
                if (_lastTriggeredDay.TryGetValue(ev.Id, out lastDay))
                {
                    if (totalSimDay - lastDay < ev.CooldownDays) continue;
                }
                eligible.Add(ev);
            }

            if (eligible.Count == 0) return null;

            // Shuffle-like pick of one candidate, then test probability
            GameEventDefinition pick = eligible[rng.Range(0, eligible.Count)];
            if (!rng.Chance(pick.BaseProbability)) return null;

            ActiveEvent = pick;
            _lastTriggeredDay[pick.Id] = totalSimDay;
            if (OnEventTriggered != null) OnEventTriggered(pick);
            return pick;
        }

        public bool ForceTriggerById(string eventId, int totalSimDay)
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].Id == eventId)
                {
                    ActiveEvent = _catalog[i];
                    _lastTriggeredDay[eventId] = totalSimDay;
                    if (OnEventTriggered != null) OnEventTriggered(ActiveEvent);
                    return true;
                }
            }
            return false;
        }

        public string ResolveActiveEvent(
            int choiceIndex,
            CharacterStatsSystem stats,
            NeedsSystem needs,
            HealthSystem health,
            EconomySystem economy,
            NPCSystem npcs,
            NPCMemorySystem memories,
            RelationshipSystem relationships,
            long simMinutes,
            string formattedDate,
            List<string> decisionHistory)
        {
            if (ActiveEvent == null || ActiveEvent.Choices == null || ActiveEvent.Choices.Count == 0)
                return string.Empty;

            if (choiceIndex < 0 || choiceIndex >= ActiveEvent.Choices.Count)
                choiceIndex = 0;

            GameEventDefinition ev = ActiveEvent;
            EventChoiceOption ch = ev.Choices[choiceIndex];

            if (ch.CashDelta > 0f) economy.EarnMoney(ch.CashDelta, ev.Title);
            else if (ch.CashDelta < 0f)
            {
                if (!economy.SpendMoney(-ch.CashDelta, ev.Title))
                {
                    economy.TakeLoan(-ch.CashDelta, ev.Title + " shortfall");
                }
            }

            if (ch.HealthDelta != 0f) health.ModifyHealth(ch.HealthDelta);
            needs.ApplyDeltas(energy: ch.EnergyDelta, mental: ch.MoodDelta);
            if (ch.IntelligenceDelta != 0f) stats.ModifyIntelligence(ch.IntelligenceDelta);
            if (ch.CharismaDelta != 0f) stats.ModifyCharisma(ch.CharismaDelta);
            if (ch.DisciplineDelta != 0f) stats.ModifyDiscipline(ch.DisciplineDelta);
            if (ch.ReputationDelta != 0f) stats.ModifyReputation(ch.ReputationDelta);

            if (!string.IsNullOrEmpty(ch.TargetNpcId))
            {
                NPCProfile npc = npcs.GetById(ch.TargetNpcId);
                int npcAge = npc != null ? npc.AgeYears : 25;
                relationships.ApplyInteractionDelta(
                    ch.TargetNpcId,
                    ch.NpcTrustDelta,
                    ch.NpcAffectionDelta,
                    ch.NpcTrustDelta * 0.5f,
                    3f,
                    formattedDate + ": " + ev.Title,
                    0,
                    npcAge
                );

                memories.RecordMemory(
                    ch.TargetNpcId,
                    MemoryEventType.LifeEvent,
                    ev.Title + " — " + ch.OutcomeText,
                    simMinutes,
                    formattedDate,
                    "Player",
                    ch.NpcAffectionDelta >= 0f ? 0.6f : -0.6f,
                    0.7f,
                    ch.NpcTrustDelta
                );
            }

            if (!string.IsNullOrEmpty(ch.LongTermTag) && decisionHistory != null)
            {
                decisionHistory.Insert(0, ch.LongTermTag);
            }

            string logLine = string.Format("{0}: {1} -> {2}", formattedDate, ev.Title, ch.OutcomeText);
            _eventHistory.Insert(0, logLine);
            if (_eventHistory.Count > 40) _eventHistory.RemoveAt(_eventHistory.Count - 1);

            ActiveEvent = null;
            if (OnEventResolved != null) OnEventResolved(logLine);
            return ch.OutcomeText;
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            var cd = new Dictionary<string, object>();
            foreach (KeyValuePair<string, int> kv in _lastTriggeredDay) cd[kv.Key] = kv.Value;
            d["cooldowns"] = cd;

            var hist = new List<object>();
            for (int i = 0; i < _eventHistory.Count; i++) hist.Add(_eventHistory[i]);
            d["history"] = hist;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            _lastTriggeredDay.Clear();
            _eventHistory.Clear();
            ActiveEvent = null;
            if (d == null) return;

            var cd = JsonCodec.GetDict(d, "cooldowns");
            if (cd != null)
            {
                foreach (KeyValuePair<string, object> kv in cd)
                {
                    _lastTriggeredDay[kv.Key] = Convert.ToInt32(kv.Value);
                }
            }

            var hist = JsonCodec.GetList(d, "history");
            if (hist != null)
            {
                for (int i = 0; i < hist.Count; i++)
                {
                    if (hist[i] != null) _eventHistory.Add(hist[i].ToString());
                }
            }
        }
    }
}
