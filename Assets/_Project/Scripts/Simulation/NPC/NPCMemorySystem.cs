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
        LifeEvent = 8
    }

    public sealed class NPCMemoryEntry
    {
        public string Id;
        public string NpcId;
        public MemoryEventType EventType;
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

            var entry = new NPCMemoryEntry
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                NpcId = npcId,
                EventType = eventType,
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
            if (list.Count > 35)
            {
                // Prune weakest low-importance memory
                int weakestIndex = list.Count - 1;
                float weakestScore = float.MaxValue;
                for (int i = 0; i < list.Count; i++)
                {
                    float score = list[i].Strength * 0.6f + list[i].Importance * 0.4f;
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
            List<NPCMemoryEntry> list;
            if (!_memoriesByNpc.TryGetValue(npcId, out list) || list.Count == 0)
            {
                return new List<NPCMemoryEntry>();
            }

            var sorted = new List<NPCMemoryEntry>(list);
            sorted.Sort(delegate(NPCMemoryEntry a, NPCMemoryEntry b)
            {
                float sa = a.Strength * 0.5f + a.Importance * 0.5f;
                float sb = b.Strength * 0.5f + b.Importance * 0.5f;
                return sb.CompareTo(sa);
            });

            if (sorted.Count > maxCount)
            {
                sorted.RemoveRange(maxCount, sorted.Count - maxCount);
            }
            return sorted;
        }

        public void DecayDailyMemories()
        {
            foreach (List<NPCMemoryEntry> list in _memoriesByNpc.Values)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    NPCMemoryEntry m = list[i];
                    float decay = (1.0f - m.Importance) * 0.03f;
                    m.Strength -= decay;
                    if (m.Strength < 0.08f && m.Importance < 0.6f)
                    {
                        list.RemoveAt(i);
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
                npcList.Add(new NPCMemoryEntry
                {
                    Id = JsonCodec.GetString(d, "id", ""),
                    NpcId = npcId,
                    EventType = (MemoryEventType)JsonCodec.GetInt(d, "type", 0),
                    Summary = JsonCodec.GetString(d, "summary", ""),
                    TimestampMinutes = JsonCodec.GetLong(d, "ts", 0),
                    FormattedDate = JsonCodec.GetString(d, "date", ""),
                    PeopleInvolved = JsonCodec.GetString(d, "people", "Player"),
                    EmotionalSignificance = JsonCodec.GetFloat(d, "emo", 0f),
                    Importance = JsonCodec.GetFloat(d, "imp", 0.5f),
                    Strength = JsonCodec.GetFloat(d, "str", 0.5f),
                    RelationshipImpact = JsonCodec.GetFloat(d, "rel", 0f)
                });
            }
        }
    }
}
