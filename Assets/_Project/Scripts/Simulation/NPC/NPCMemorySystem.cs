using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.NPC
{
    public enum MemoryEventType
    {
        Helped = 0,
        Insulted = 1,
        BrokenPromise = 2,
        SupportedInCrisis = 3,
        FriendlyChat = 4,
        GiftGiven = 5,
        SharedAchievement = 6,
        Conflict = 7,
        LifeEvent = 8,
        Reconciled = 9
    }

    public enum MemoryTier
    {
        ShortTerm = 0,
        LongTerm = 1
    }

    public sealed class NPCMemoryEntry
    {
        public string Id;
        public string NpcId;
        public MemoryEventType EventType;
        public MemoryTier Tier;
        public string Summary;
        public long TimestampMinutes;
        public string FormattedDate;
        public string PeopleInvolved;
        public float EmotionalSignificance; // -1..+1
        public float Importance;            // 0..1
        public float Strength;              // 0..1
        public float RelationshipImpact;    // -25..+25
    }

    public sealed class NPCMemorySystem
    {
        public const float MinimumImportanceThreshold = 0.25f;
        public const float LongTermPromotionThreshold = 0.62f;

        private readonly Dictionary<string, List<NPCMemoryEntry>> _memoriesByNpc;

        public NPCMemorySystem()
        {
            _memoriesByNpc = new Dictionary<string, List<NPCMemoryEntry>>();
        }

        public bool RecordMemory(
            string npcId,
            MemoryEventType eventType,
            string summary,
            long simMinutes,
            string formattedDate,
            string peopleInvolved,
            float emotionalSignificance,
            float importance,
            float relationshipImpact)
        {
            if (string.IsNullOrEmpty(npcId) || importance < MinimumImportanceThreshold)
            {
                return false;
            }

            List<NPCMemoryEntry> list;
            if (!_memoriesByNpc.TryGetValue(npcId, out list))
            {
                list = new List<NPCMemoryEntry>();
                _memoriesByNpc[npcId] = list;
            }

            MemoryTier tier = (importance >= LongTermPromotionThreshold || Math.Abs(emotionalSignificance) >= 0.70f)
                ? MemoryTier.LongTerm
                : MemoryTier.ShortTerm;

            var entry = new NPCMemoryEntry
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                NpcId = npcId,
                EventType = eventType,
                Tier = tier,
                Summary = summary,
                TimestampMinutes = simMinutes,
                FormattedDate = formattedDate,
                PeopleInvolved = peopleInvolved,
                EmotionalSignificance = emotionalSignificance,
                Importance = importance,
                Strength = Math.Min(1f, 0.45f + importance * 0.55f),
                RelationshipImpact = relationshipImpact
            };

            list.Insert(0, entry);
            if (list.Count > 45)
            {
                int weakestIndex = list.Count - 1;
                float weakestScore = float.MaxValue;
                for (int i = 0; i < list.Count; i++)
                {
                    float tierBonus = list[i].Tier == MemoryTier.LongTerm ? 0.35f : 0f;
                    float score = list[i].Strength * 0.5f + list[i].Importance * 0.5f + tierBonus;
                    if (score < weakestScore)
                    {
                        weakestScore = score;
                        weakestIndex = i;
                    }
                }
                list.RemoveAt(weakestIndex);
            }
            return true;
        }

        public List<NPCMemoryEntry> RecallMemories(string npcId, int maxCount = 5)
        {
            return RecallContextualMemories(npcId, string.Empty, maxCount);
        }

        public bool RecordNpcToNpcMemory(
            string ownerNpcId,
            string otherNpcName,
            MemoryEventType eventType,
            string summary,
            long simMinutes,
            string formattedDate,
            float emotionalSignificance,
            float importance,
            float relationshipImpact)
        {
            string people = string.IsNullOrEmpty(otherNpcName) ? "Neighbour" : otherNpcName;
            return RecordMemory(ownerNpcId, eventType, summary, simMinutes, formattedDate, people, emotionalSignificance, importance, relationshipImpact);
        }

        public List<NPCMemoryEntry> RecallMemoriesInvolving(string npcId, string personNameKeyword, int maxCount = 5)
        {
            List<NPCMemoryEntry> list;
            if (!_memoriesByNpc.TryGetValue(npcId, out list) || list.Count == 0)
            {
                return new List<NPCMemoryEntry>();
            }

            string kw = string.IsNullOrEmpty(personNameKeyword) ? string.Empty : personNameKeyword.ToLowerInvariant();
            var filtered = new List<NPCMemoryEntry>();
            for (int i = 0; i < list.Count; i++)
            {
                NPCMemoryEntry m = list[i];
                if (string.IsNullOrEmpty(kw)
                    || (!string.IsNullOrEmpty(m.PeopleInvolved) && m.PeopleInvolved.ToLowerInvariant().Contains(kw))
                    || (!string.IsNullOrEmpty(m.Summary) && m.Summary.ToLowerInvariant().Contains(kw)))
                {
                    filtered.Add(m);
                }
            }

            filtered.Sort(delegate(NPCMemoryEntry a, NPCMemoryEntry b)
            {
                return ScoreMemory(b, kw).CompareTo(ScoreMemory(a, kw));
            });

            if (filtered.Count > maxCount) filtered.RemoveRange(maxCount, filtered.Count - maxCount);
            return filtered;
        }

        public List<NPCMemoryEntry> RecallContextualMemories(string npcId, string contextKeyword, int maxCount = 5)
        {
            List<NPCMemoryEntry> list;
            if (!_memoriesByNpc.TryGetValue(npcId, out list) || list.Count == 0)
            {
                return new List<NPCMemoryEntry>();
            }

            string kw = string.IsNullOrEmpty(contextKeyword) ? string.Empty : contextKeyword.ToLowerInvariant();
            var sorted = new List<NPCMemoryEntry>(list);
            sorted.Sort(delegate(NPCMemoryEntry a, NPCMemoryEntry b)
            {
                float sa = ScoreMemory(a, kw);
                float sb = ScoreMemory(b, kw);
                return sb.CompareTo(sa);
            });

            if (sorted.Count > maxCount)
            {
                sorted.RemoveRange(maxCount, sorted.Count - maxCount);
            }
            return sorted;
        }

        private static float ScoreMemory(NPCMemoryEntry m, string kwLower)
        {
            float baseScore = m.Strength * 0.42f + m.Importance * 0.42f + (m.Tier == MemoryTier.LongTerm ? 0.16f : 0f);
            if (!string.IsNullOrEmpty(kwLower) && !string.IsNullOrEmpty(m.Summary) && m.Summary.ToLowerInvariant().Contains(kwLower))
            {
                baseScore += 0.35f;
            }
            return baseScore;
        }

        public int CountByTier(string npcId, MemoryTier tier)
        {
            List<NPCMemoryEntry> list;
            if (!_memoriesByNpc.TryGetValue(npcId, out list)) return 0;
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Tier == tier) count++;
            }
            return count;
        }

        public void DecayDailyMemories()
        {
            foreach (List<NPCMemoryEntry> list in _memoriesByNpc.Values)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    NPCMemoryEntry m = list[i];
                    float tierRate = m.Tier == MemoryTier.LongTerm ? 0.25f : 1.0f;
                    float decay = (1.0f - m.Importance) * 0.03f * tierRate;
                    m.Strength -= decay;
                    if (m.Tier == MemoryTier.ShortTerm && m.Strength < 0.10f)
                    {
                        list.RemoveAt(i);
                    }
                    else if (m.Tier == MemoryTier.LongTerm && m.Strength < 0.20f)
                    {
                        m.Strength = 0.20f;
                    }
                }
            }
        }

        public List<object> ToList()
        {
            var result = new List<object>();
            foreach (List<NPCMemoryEntry> list in _memoriesByNpc.Values)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    NPCMemoryEntry m = list[i];
                    var d = new Dictionary<string, object>();
                    d["id"] = m.Id;
                    d["npcId"] = m.NpcId;
                    d["type"] = (int)m.EventType;
                    d["tier"] = (int)m.Tier;
                    d["summary"] = m.Summary;
                    d["ts"] = m.TimestampMinutes;
                    d["date"] = m.FormattedDate;
                    d["people"] = m.PeopleInvolved;
                    d["emo"] = m.EmotionalSignificance;
                    d["imp"] = m.Importance;
                    d["str"] = m.Strength;
                    d["rel"] = m.RelationshipImpact;
                    result.Add(d);
                }
            }
            return result;
        }

        public void LoadFromList(List<object> list)
        {
            _memoriesByNpc.Clear();
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i] as Dictionary<string, object>;
                if (d == null) continue;
                string npcId = JsonCodec.GetString(d, "npcId", "");
                if (string.IsNullOrEmpty(npcId)) continue;
                List<NPCMemoryEntry> npcList;
                if (!_memoriesByNpc.TryGetValue(npcId, out npcList))
                {
                    npcList = new List<NPCMemoryEntry>();
                    _memoriesByNpc[npcId] = npcList;
                }
                float imp = JsonCodec.GetFloat(d, "imp", 0.5f);
                npcList.Add(new NPCMemoryEntry
                {
                    Id = JsonCodec.GetString(d, "id", ""),
                    NpcId = npcId,
                    EventType = (MemoryEventType)JsonCodec.GetInt(d, "type", 0),
                    Tier = (MemoryTier)JsonCodec.GetInt(d, "tier", imp >= LongTermPromotionThreshold ? (int)MemoryTier.LongTerm : (int)MemoryTier.ShortTerm),
                    Summary = JsonCodec.GetString(d, "summary", ""),
                    TimestampMinutes = JsonCodec.GetLong(d, "ts", 0),
                    FormattedDate = JsonCodec.GetString(d, "date", ""),
                    PeopleInvolved = JsonCodec.GetString(d, "people", "Player"),
                    EmotionalSignificance = JsonCodec.GetFloat(d, "emo", 0f),
                    Importance = imp,
                    Strength = JsonCodec.GetFloat(d, "str", 0.5f),
                    RelationshipImpact = JsonCodec.GetFloat(d, "rel", 0f)
                });
            }
        }
    }
}
