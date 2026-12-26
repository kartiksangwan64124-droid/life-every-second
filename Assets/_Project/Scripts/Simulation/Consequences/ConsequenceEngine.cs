using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;

namespace LifeEverySecond.Simulation.Consequences
{
    public sealed class PendingConsequence
    {
        public string Id;
        public string SourceTag;
        public int TriggerSimDay;
        public string Title;
        public string Description;
        public float CashDelta;
        public float ReputationDelta;
        public float StressDelta;
        public float MoodDelta;
        public string TargetNpcId;
        public float NpcTrustDelta;
        public float NpcAffectionDelta;
        public float Probability01;
        public string RequiredTag;
        public bool Resolved;
    }

    /// <summary>
    /// Tracks player decisions and executes immediate, short-term, long-term, delayed,
    /// and conditional consequences across careers, education, NPCs, and finances.
    /// </summary>
    public sealed class ConsequenceEngine
    {
        private readonly List<PendingConsequence> _pending;
        private readonly List<string> _resolvedLog;

        public IList<PendingConsequence> PendingConsequences { get { return _pending; } }
        public IList<string> ResolvedLog { get { return _resolvedLog; } }

        public ConsequenceEngine()
        {
            _pending = new List<PendingConsequence>();
            _resolvedLog = new List<string>();
        }

        public void RecordDecisionTag(string tag, int currentSimDay, List<string> decisionHistory, DeterministicRng rng)
        {
            if (string.IsNullOrEmpty(tag)) return;

            if (decisionHistory != null && !decisionHistory.Contains(tag))
            {
                decisionHistory.Insert(0, tag);
            }

            // Schedule contextual short-term and long-term delayed consequences
            switch (tag)
            {
                case "HonestCitizen":
                    Schedule(new PendingConsequence
                    {
                        Id = "cons_honest_" + currentSimDay,
                        SourceTag = tag,
                        TriggerSimDay = currentSimDay + rng.Range(4, 10),
                        Title = "Community Gratitude",
                        Description = "The wallet owner visited Gupta Kirana and left a heartfelt thank-you gift for your honesty.",
                        CashDelta = 300f,
                        ReputationDelta = 4f,
                        MoodDelta = 10f,
                        TargetNpcId = "npc_harish",
                        NpcTrustDelta = 4f,
                        NpcAffectionDelta = 3f,
                        Probability01 = 0.85f
                    });
                    break;

                case "KeptLostWallet":
                    Schedule(new PendingConsequence
                    {
                        Id = "cons_wallet_guilt_" + currentSimDay,
                        SourceTag = tag,
                        TriggerSimDay = currentSimDay + rng.Range(5, 14),
                        Title = "Word Spreads Near Market",
                        Description = "A shop neighbour recognized the missing wallet near your street, cooling local trust.",
                        ReputationDelta = -6f,
                        StressDelta = 12f,
                        TargetNpcId = "npc_harish",
                        NpcTrustDelta = -8f,
                        NpcAffectionDelta = -5f,
                        Probability01 = 0.65f
                    });
                    break;

                case "ScienceFairWinner":
                    Schedule(new PendingConsequence
                    {
                        Id = "cons_science_recognition_" + currentSimDay,
                        SourceTag = tag,
                        TriggerSimDay = currentSimDay + rng.Range(6, 15),
                        Title = "Academic Recognition",
                        Description = "Mrs. Nair recommended your science project to Navjeevan scholarship mentors.",
                        ReputationDelta = 3f,
                        MoodDelta = 6f,
                        TargetNpcId = "npc_sunita",
                        NpcTrustDelta = 5f,
                        Probability01 = 0.90f
                    });
                    break;

                case "RebelliousStreak":
                    Schedule(new PendingConsequence
                    {
                        Id = "cons_rebel_warning_" + currentSimDay,
                        SourceTag = tag,
                        TriggerSimDay = currentSimDay + rng.Range(3, 8),
                        Title = "Parent-Teacher Follow-Up",
                        Description = "Mrs. Nair mentioned your recent rule-breaking to Rajesh Sharma at home.",
                        StressDelta = 10f,
                        TargetNpcId = "npc_father",
                        NpcTrustDelta = -5f,
                        Probability01 = 0.72f
                    });
                    break;

                case "Hustler":
                    Schedule(new PendingConsequence
                    {
                        Id = "cons_repeat_client_" + currentSimDay,
                        SourceTag = tag,
                        TriggerSimDay = currentSimDay + rng.Range(7, 18),
                        Title = "Repeat Business Referral",
                        Description = "Your weekend accounting work impressed local traders, bringing a follow-up payout.",
                        CashDelta = 900f,
                        ReputationDelta = 3f,
                        StressDelta = 6f,
                        TargetNpcId = "npc_rohan",
                        NpcTrustDelta = 4f,
                        Probability01 = 0.75f
                    });
                    break;

                case "KindToElders":
                    Schedule(new PendingConsequence
                    {
                        Id = "cons_kamla_blessing_" + currentSimDay,
                        SourceTag = tag,
                        TriggerSimDay = currentSimDay + rng.Range(5, 12),
                        Title = "Kamla Dadi's Homemade Sweets",
                        Description = "Kamla Dadi remembered your kindness and shared warm besan laddoos and life advice.",
                        MoodDelta = 12f,
                        StressDelta = -8f,
                        TargetNpcId = "npc_kamla",
                        NpcAffectionDelta = 6f,
                        Probability01 = 0.88f
                    });
                    break;
            }
        }

        private void Schedule(PendingConsequence pc)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].Id == pc.Id) return;
            }
            _pending.Add(pc);
        }

        public float GetInterviewModifier(CareerPath path, List<string> decisionHistory, float reputation)
        {
            float mod = (reputation - 50f) * 0.25f;
            if (decisionHistory == null) return mod;

            if (decisionHistory.Contains("HonestCitizen")) mod += 10f;
            if (decisionHistory.Contains("RuleKeeper")) mod += 6f;
            if (decisionHistory.Contains("KeptLostWallet")) mod -= 14f;

            if (path == CareerPath.Engineer || path == CareerPath.Doctor)
            {
                if (decisionHistory.Contains("ScienceFairWinner")) mod += 12f;
                if (decisionHistory.Contains("TechMentee")) mod += 8f;
                if (decisionHistory.Contains("MeritScholar")) mod += 10f;
            }
            else if (path == CareerPath.BusinessOwner || path == CareerPath.Freelancer)
            {
                if (decisionHistory.Contains("Hustler")) mod += 12f;
            }
            else if (path == CareerPath.PoliceOfficer || path == CareerPath.GovernmentEmployee)
            {
                if (decisionHistory.Contains("RebelliousStreak")) mod -= 10f;
            }
            return mod;
        }

        public float GetScholarshipBonus01(List<string> decisionHistory)
        {
            if (decisionHistory == null) return 0f;
            float bonus = 0f;
            if (decisionHistory.Contains("MeritScholar")) bonus += 0.25f;
            if (decisionHistory.Contains("ScienceFairWinner")) bonus += 0.15f;
            if (decisionHistory.Contains("RuleKeeper")) bonus += 0.08f;
            return bonus > 0.55f ? 0.55f : bonus;
        }

        public List<string> TickDaily(
            int currentSimDay,
            string formattedDate,
            List<string> decisionHistory,
            CharacterStatsSystem stats,
            NeedsSystem needs,
            EconomySystem economy,
            NPCSystem npcs,
            NPCMemorySystem memories,
            RelationshipSystem relationships,
            DeterministicRng rng)
        {
            var messages = new List<string>();
            for (int i = 0; i < _pending.Count; i++)
            {
                PendingConsequence pc = _pending[i];
                if (pc.Resolved || currentSimDay < pc.TriggerSimDay) continue;

                pc.Resolved = true;
                if (!string.IsNullOrEmpty(pc.RequiredTag) && (decisionHistory == null || !decisionHistory.Contains(pc.RequiredTag)))
                {
                    continue;
                }

                // Contextual probability influenced slightly by reputation
                float adjustedProb = pc.Probability01 + ((stats.Reputation - 50f) * 0.002f);
                if (!rng.Chance(adjustedProb)) continue;

                if (pc.CashDelta > 0f) economy.EarnMoney(pc.CashDelta, pc.Title);
                else if (pc.CashDelta < 0f) economy.SpendMoney(-pc.CashDelta, pc.Title);

                if (pc.ReputationDelta != 0f) stats.ModifyReputation(pc.ReputationDelta);
                needs.ApplyDeltas(mental: pc.MoodDelta, stress: pc.StressDelta);

                if (!string.IsNullOrEmpty(pc.TargetNpcId))
                {
                    NPCProfile npc = npcs.GetById(pc.TargetNpcId);
                    int npcAge = npc != null ? npc.AgeYears : 25;
                    relationships.ApplyInteractionDelta(
                        pc.TargetNpcId, pc.NpcTrustDelta, pc.NpcAffectionDelta,
                        pc.NpcTrustDelta * 0.5f, 2f, formattedDate + ": " + pc.Title, 0, npcAge);

                    memories.RecordMemory(
                        pc.TargetNpcId, MemoryEventType.LifeEvent, pc.Description,
                        currentSimDay * 1440L, formattedDate, "Player",
                        pc.NpcTrustDelta >= 0f ? 0.55f : -0.55f, 0.65f, pc.NpcTrustDelta);
                }

                string logLine = string.Format("{0} ({1}): {2}", pc.Title, pc.SourceTag, pc.Description);
                _resolvedLog.Insert(0, logLine);
                if (_resolvedLog.Count > 30) _resolvedLog.RemoveAt(_resolvedLog.Count - 1);
                messages.Add(logLine);
            }
            return messages;
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            var list = new List<object>();
            for (int i = 0; i < _pending.Count; i++)
            {
                PendingConsequence p = _pending[i];
                if (p.Resolved) continue;
                var pd = new Dictionary<string, object>();
                pd["id"] = p.Id;
                pd["tag"] = p.SourceTag;
                pd["day"] = p.TriggerSimDay;
                pd["title"] = p.Title;
                pd["desc"] = p.Description;
                pd["cash"] = p.CashDelta;
                pd["rep"] = p.ReputationDelta;
                pd["stress"] = p.StressDelta;
                pd["mood"] = p.MoodDelta;
                pd["npc"] = p.TargetNpcId ?? string.Empty;
                pd["trust"] = p.NpcTrustDelta;
                pd["aff"] = p.NpcAffectionDelta;
                pd["prob"] = p.Probability01;
                pd["req"] = p.RequiredTag ?? string.Empty;
                list.Add(pd);
            }
            d["pending"] = list;

            var logs = new List<object>();
            for (int i = 0; i < _resolvedLog.Count; i++) logs.Add(_resolvedLog[i]);
            d["log"] = logs;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            _pending.Clear();
            _resolvedLog.Clear();
            if (d == null) return;

            var list = JsonCodec.GetList(d, "pending");
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var pd = list[i] as Dictionary<string, object>;
                    if (pd == null) continue;
                    _pending.Add(new PendingConsequence
                    {
                        Id = JsonCodec.GetString(pd, "id", ""),
                        SourceTag = JsonCodec.GetString(pd, "tag", ""),
                        TriggerSimDay = JsonCodec.GetInt(pd, "day", 0),
                        Title = JsonCodec.GetString(pd, "title", ""),
                        Description = JsonCodec.GetString(pd, "desc", ""),
                        CashDelta = JsonCodec.GetFloat(pd, "cash", 0f),
                        ReputationDelta = JsonCodec.GetFloat(pd, "rep", 0f),
                        StressDelta = JsonCodec.GetFloat(pd, "stress", 0f),
                        MoodDelta = JsonCodec.GetFloat(pd, "mood", 0f),
                        TargetNpcId = JsonCodec.GetString(pd, "npc", ""),
                        NpcTrustDelta = JsonCodec.GetFloat(pd, "trust", 0f),
                        NpcAffectionDelta = JsonCodec.GetFloat(pd, "aff", 0f),
                        Probability01 = JsonCodec.GetFloat(pd, "prob", 1f),
                        RequiredTag = JsonCodec.GetString(pd, "req", ""),
                        Resolved = false
                    });
                }
            }

            var logs = JsonCodec.GetList(d, "log");
            if (logs != null)
            {
                for (int i = 0; i < logs.Count; i++)
                {
                    if (logs[i] != null) _resolvedLog.Add(logs[i].ToString());
                }
            }
        }
    }
}
