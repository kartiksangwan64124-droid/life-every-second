using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Consequences;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.Events
{
    public sealed class EventSystem
    {
        private readonly List<GameEventDefinition> _catalog;
        private readonly Dictionary<string, int> _lastTriggeredDay;
        private readonly List<string> _eventHistory;
        private readonly Queue<string> _queuedEventIds;

        public GameEventDefinition ActiveEvent { get; private set; }
        public IList<string> EventHistory { get { return _eventHistory; } }
        public int QueuedCount { get { return _queuedEventIds.Count; } }

        public event Action<GameEventDefinition> OnEventTriggered;
        public event Action<string> OnEventResolved;

        public EventSystem()
        {
            _catalog = NavjeevanEventCatalog.CreateCatalog();
            _lastTriggeredDay = new Dictionary<string, int>();
            _eventHistory = new List<string>();
            _queuedEventIds = new Queue<string>();
        }

        public int CatalogCount { get { return _catalog.Count; } }

        public bool QueueEventById(string eventId)
        {
            if (string.IsNullOrEmpty(eventId) || FindById(eventId) == null) return false;
            if (ActiveEvent != null && ActiveEvent.Id == eventId) return false;
            if (_queuedEventIds.Contains(eventId)) return false;
            _queuedEventIds.Enqueue(eventId);
            return true;
        }

        public GameEventDefinition TryTriggerRandomEvent(
            int ageYears,
            NavjeevanLocationId currentZone,
            float health,
            int totalSimDay,
            DeterministicRng rng)
        {
            return TryTriggerRandomEvent(ageYears, currentZone, health, totalSimDay, rng, Season.Spring, WeatherType.Clear, null);
        }

        public GameEventDefinition TryTriggerRandomEvent(
            int ageYears,
            NavjeevanLocationId currentZone,
            float health,
            int totalSimDay,
            DeterministicRng rng,
            Season season,
            WeatherType weather,
            List<string> decisionHistory)
        {
            if (ActiveEvent != null) return null;

            // Process queued events first while respecting age & duplicate/contradiction rules
            while (_queuedEventIds.Count > 0)
            {
                string queuedId = _queuedEventIds.Dequeue();
                GameEventDefinition qEv = FindById(queuedId);
                if (qEv != null && IsEligible(qEv, ageYears, currentZone, health, totalSimDay, season, weather, decisionHistory))
                {
                    return ActivateEvent(qEv, totalSimDay);
                }
            }

            var eligible = new List<GameEventDefinition>();
            for (int i = 0; i < _catalog.Count; i++)
            {
                GameEventDefinition ev = _catalog[i];
                if (IsEligible(ev, ageYears, currentZone, health, totalSimDay, season, weather, decisionHistory))
                {
                    eligible.Add(ev);
                }
            }

            if (eligible.Count == 0) return null;

            GameEventDefinition pick = eligible[rng.Range(0, eligible.Count)];
            if (!rng.Chance(pick.BaseProbability)) return null;

            return ActivateEvent(pick, totalSimDay);
        }

        private bool IsEligible(
            GameEventDefinition ev,
            int ageYears,
            NavjeevanLocationId currentZone,
            float health,
            int totalSimDay,
            Season season,
            WeatherType weather,
            List<string> decisionHistory)
        {
            if (ageYears < ev.MinAge || ageYears > ev.MaxAge) return false;
            if (ev.RestrictToLocation && ev.RequiredLocation != currentZone) return false;
            if (ev.MaxHealthRequired > 0f && health > ev.MaxHealthRequired) return false;
            if (ev.RestrictToSeason && ev.RequiredSeason != season) return false;
            if (ev.RestrictToWeather && ev.RequiredWeather != weather) return false;

            if (!string.IsNullOrEmpty(ev.RequiredDecisionTag) &&
                (decisionHistory == null || !decisionHistory.Contains(ev.RequiredDecisionTag)))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(ev.BlockedByDecisionTag) &&
                decisionHistory != null && decisionHistory.Contains(ev.BlockedByDecisionTag))
            {
                return false;
            }

            int lastDay;
            if (_lastTriggeredDay.TryGetValue(ev.Id, out lastDay))
            {
                if (totalSimDay - lastDay < ev.CooldownDays) return false;
            }
            return true;
        }

        private GameEventDefinition ActivateEvent(GameEventDefinition ev, int totalSimDay)
        {
            ActiveEvent = ev;
            _lastTriggeredDay[ev.Id] = totalSimDay;
            if (OnEventTriggered != null) OnEventTriggered(ev);
            return ev;
        }

        private GameEventDefinition FindById(string eventId)
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].Id == eventId) return _catalog[i];
            }
            return null;
        }

        public bool ForceTriggerById(string eventId, int totalSimDay)
        {
            GameEventDefinition ev = FindById(eventId);
            if (ev == null) return false;
            ActivateEvent(ev, totalSimDay);
            return true;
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
            List<string> decisionHistory,
            ConsequenceEngine consequences = null,
            int totalSimDays = 0,
            DeterministicRng rng = null)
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
            needs.ApplyDeltas(energy: ch.EnergyDelta, mental: ch.MoodDelta, stress: ch.StressDelta, fitness: ch.FitnessDelta);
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

            if (!string.IsNullOrEmpty(ch.LongTermTag))
            {
                if (consequences != null && rng != null)
                {
                    consequences.RecordDecisionTag(ch.LongTermTag, totalSimDays, decisionHistory, rng);
                }
                else if (decisionHistory != null && !decisionHistory.Contains(ch.LongTermTag))
                {
                    decisionHistory.Insert(0, ch.LongTermTag);
                }
            }

            string logLine = string.Format("{0}: {1} -> {2}", formattedDate, ev.Title, ch.OutcomeText);
            _eventHistory.Insert(0, logLine);
            if (_eventHistory.Count > 45) _eventHistory.RemoveAt(_eventHistory.Count - 1);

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

            var q = new List<object>();
            foreach (string id in _queuedEventIds) q.Add(id);
            d["queue"] = q;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            _lastTriggeredDay.Clear();
            _eventHistory.Clear();
            _queuedEventIds.Clear();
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

            var q = JsonCodec.GetList(d, "queue");
            if (q != null)
            {
                for (int i = 0; i < q.Count; i++)
                {
                    if (q[i] != null) _queuedEventIds.Enqueue(q[i].ToString());
                }
            }
        }
    }
}
