using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.NPC
{
    public enum RelationshipType
    {
        Acquaintance = 0,
        Parent = 1,
        Sibling = 2,
        Friend = 3,
        BestFriend = 4,
        Classmate = 5,
        Teacher = 6,
        RomanticPartner = 7,
        Spouse = 8,
        Child = 9,
        Colleague = 10,
        Neighbour = 11,
        Rival = 12
    }

    public sealed class RelationshipRecord
    {
        public string TargetNpcId;
        public RelationshipType Type;
        public float Trust;         // 0..100
        public float Affection;     // 0..100
        public float Respect;       // 0..100
        public float Familiarity;   // 0..100
        public float Compatibility; // 0..100
        public List<string> Timeline;

        public float OverallBond
        {
            get { return (Trust * 0.32f) + (Affection * 0.28f) + (Respect * 0.22f) + (Familiarity * 0.18f); }
        }
    }

    public sealed class RelationshipSystem
    {
        private readonly Dictionary<string, RelationshipRecord> _relationships;

        public RelationshipSystem()
        {
            _relationships = new Dictionary<string, RelationshipRecord>();
        }

        public RelationshipRecord EnsureRelationship(
            string npcId,
            RelationshipType defaultType,
            float trust = 35f,
            float affection = 35f,
            float respect = 40f,
            float familiarity = 20f,
            float compatibility = 55f)
        {
            RelationshipRecord rec;
            if (!_relationships.TryGetValue(npcId, out rec))
            {
                rec = new RelationshipRecord
                {
                    TargetNpcId = npcId,
                    Type = defaultType,
                    Trust = trust,
                    Affection = affection,
                    Respect = respect,
                    Familiarity = familiarity,
                    Compatibility = compatibility,
                    Timeline = new List<string>()
                };
                _relationships[npcId] = rec;
            }
            return rec;
        }

        public RelationshipRecord Get(string npcId)
        {
            RelationshipRecord rec;
            return _relationships.TryGetValue(npcId, out rec) ? rec : null;
        }

        public List<RelationshipRecord> GetAll()
        {
            return new List<RelationshipRecord>(_relationships.Values);
        }

        public void ApplyInteractionDelta(
            string npcId,
            float trustDelta,
            float affectionDelta,
            float respectDelta,
            float familiarityDelta,
            string timelineEntry,
            int playerAge,
            int npcAge)
        {
            RelationshipRecord rec = EnsureRelationship(npcId, RelationshipType.Acquaintance);
            rec.Trust = Clamp(rec.Trust + trustDelta);
            rec.Affection = Clamp(rec.Affection + affectionDelta);
            rec.Respect = Clamp(rec.Respect + respectDelta);
            rec.Familiarity = Clamp(rec.Familiarity + familiarityDelta);

            if (!string.IsNullOrEmpty(timelineEntry))
            {
                rec.Timeline.Insert(0, timelineEntry);
                if (rec.Timeline.Count > 20) rec.Timeline.RemoveAt(rec.Timeline.Count - 1);
            }

            // Natural relationship evolution (respecting family/teacher roles and child safety)
            if (rec.Type == RelationshipType.Acquaintance || rec.Type == RelationshipType.Classmate || rec.Type == RelationshipType.Neighbour || rec.Type == RelationshipType.Friend || rec.Type == RelationshipType.Rival)
            {
                if (rec.Trust < 18f && rec.Affection < 22f)
                {
                    rec.Type = RelationshipType.Rival;
                }
                else if (rec.Trust >= 78f && rec.Affection >= 75f && rec.Familiarity >= 65f)
                {
                    rec.Type = RelationshipType.BestFriend;
                }
                else if (rec.Trust >= 52f && rec.Familiarity >= 35f && rec.Type != RelationshipType.BestFriend)
                {
                    rec.Type = RelationshipType.Friend;
                }
            }
        }

        /// <summary>
        /// Enforces strict age-appropriate guardrails: adult romance is restricted strictly to 18+ characters.
        /// </summary>
        public bool TryDevelopAdultRomance(string npcId, int playerAge, int npcAge, out string statusMessage)
        {
            if (playerAge < 18 || npcAge < 18)
            {
                statusMessage = "Adult romance is restricted to characters aged 18 and above.";
                return false;
            }

            RelationshipRecord rec = EnsureRelationship(npcId, RelationshipType.Acquaintance);
            if (rec.Type == RelationshipType.Parent || rec.Type == RelationshipType.Sibling || rec.Type == RelationshipType.Child)
            {
                statusMessage = "Cannot pursue romance with family relatives.";
                return false;
            }

            if (rec.Trust < 65f || rec.Affection < 65f)
            {
                statusMessage = "Trust and affection must be higher before romance can blossom.";
                return false;
            }

            rec.Type = RelationshipType.RomanticPartner;
            rec.Timeline.Insert(0, "Started a romantic relationship.");
            statusMessage = "You and this person are now romantic partners.";
            return true;
        }

        private static float Clamp(float v)
        {
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
        }

        public List<object> ToList()
        {
            var list = new List<object>();
            foreach (RelationshipRecord r in _relationships.Values)
            {
                var d = new Dictionary<string, object>();
                d["id"] = r.TargetNpcId;
                d["type"] = (int)r.Type;
                d["trust"] = r.Trust;
                d["affection"] = r.Affection;
                d["respect"] = r.Respect;
                d["familiarity"] = r.Familiarity;
                d["compatibility"] = r.Compatibility;
                var tl = new List<object>();
                for (int i = 0; i < r.Timeline.Count; i++) tl.Add(r.Timeline[i]);
                d["timeline"] = tl;
                list.Add(d);
            }
            return list;
        }

        public void LoadFromList(List<object> list)
        {
            _relationships.Clear();
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i] as Dictionary<string, object>;
                if (d == null) continue;
                string id = JsonCodec.GetString(d, "id", "");
                if (string.IsNullOrEmpty(id)) continue;
                var tl = new List<string>();
                var tlRaw = JsonCodec.GetList(d, "timeline");
                if (tlRaw != null)
                {
                    for (int j = 0; j < tlRaw.Count; j++)
                    {
                        if (tlRaw[j] != null) tl.Add(tlRaw[j].ToString());
                    }
                }
                _relationships[id] = new RelationshipRecord
                {
                    TargetNpcId = id,
                    Type = (RelationshipType)JsonCodec.GetInt(d, "type", 0),
                    Trust = JsonCodec.GetFloat(d, "trust", 40f),
                    Affection = JsonCodec.GetFloat(d, "affection", 40f),
                    Respect = JsonCodec.GetFloat(d, "respect", 40f),
                    Familiarity = JsonCodec.GetFloat(d, "familiarity", 20f),
                    Compatibility = JsonCodec.GetFloat(d, "compatibility", 55f),
                    Timeline = tl
                };
            }
        }
    }
}
