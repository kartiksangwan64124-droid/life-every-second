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
        public float Jealousy;      // 0..100
        public float ConflictLevel; // 0..100
        public List<string> Timeline;

        public float OverallBond
        {
            get
            {
                float bond = (Trust * 0.32f) + (Affection * 0.28f) + (Respect * 0.22f) + (Familiarity * 0.18f);
                bond -= ConflictLevel * 0.12f;
                return bond < 0f ? 0f : (bond > 100f ? 100f : bond);
            }
        }
    }

    public sealed class RelationshipSystem
    {
        private readonly Dictionary<string, RelationshipRecord> _relationships;
        private readonly Dictionary<string, float> _npcPairBonds;

        public RelationshipSystem()
        {
            _relationships = new Dictionary<string, RelationshipRecord>();
            _npcPairBonds = new Dictionary<string, float>();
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
                    Jealousy = 0f,
                    ConflictLevel = 0f,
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

        public static float ComputePersonalityCompatibility(PersonalityProfile a, PersonalityProfile b)
        {
            if (a == null || b == null) return 55f;
            float diffKind = Math.Abs(a.Kindness - b.Kindness);
            float diffHonest = Math.Abs(a.Honesty - b.Honesty);
            float diffAmb = Math.Abs(a.Ambition - b.Ambition);
            float extraFit = 1f - Math.Abs(a.Extraversion - b.Extraversion) * 0.6f;
            float aggrPenalty = (a.Aggression + b.Aggression) * 0.25f;
            float raw = 82f - (diffKind * 25f + diffHonest * 24f + diffAmb * 14f) + extraFit * 10f - aggrPenalty * 18f;
            return Clamp(raw);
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

            // Compatibility scales positive relationship growth naturally
            float compatMult = (trustDelta > 0f || affectionDelta > 0f)
                ? (0.80f + (rec.Compatibility / 100f) * 0.40f)
                : 1.0f;

            rec.Trust = Clamp(rec.Trust + trustDelta * compatMult);
            rec.Affection = Clamp(rec.Affection + affectionDelta * compatMult);
            rec.Respect = Clamp(rec.Respect + respectDelta);
            rec.Familiarity = Clamp(rec.Familiarity + familiarityDelta);

            if (trustDelta < -3f || affectionDelta < -3f)
            {
                rec.ConflictLevel = Clamp(rec.ConflictLevel + Math.Abs(trustDelta + affectionDelta) * 0.6f);
            }
            else if (trustDelta > 3f || affectionDelta > 3f)
            {
                rec.ConflictLevel = Clamp(rec.ConflictLevel - 4f);
            }

            if (!string.IsNullOrEmpty(timelineEntry))
            {
                rec.Timeline.Insert(0, timelineEntry);
                if (rec.Timeline.Count > 25) rec.Timeline.RemoveAt(rec.Timeline.Count - 1);
            }

            // Natural relationship evolution (respecting family/teacher roles and child safety)
            if (rec.Type == RelationshipType.Acquaintance || rec.Type == RelationshipType.Classmate || rec.Type == RelationshipType.Neighbour || rec.Type == RelationshipType.Friend || rec.Type == RelationshipType.Rival || rec.Type == RelationshipType.Colleague)
            {
                if (rec.Trust < 18f && rec.Affection < 22f)
                {
                    rec.Type = RelationshipType.Rival;
                }
                else if (rec.Trust >= 78f && rec.Affection >= 75f && rec.Familiarity >= 65f && rec.ConflictLevel < 25f)
                {
                    rec.Type = RelationshipType.BestFriend;
                }
                else if (rec.Trust >= 52f && rec.Familiarity >= 35f && rec.Type != RelationshipType.BestFriend && rec.ConflictLevel < 35f)
                {
                    rec.Type = RelationshipType.Friend;
                }
            }
        }

        public bool TryReconcile(string npcId, float playerCharisma, string formattedDate, out string message)
        {
            RelationshipRecord rec = Get(npcId);
            if (rec == null)
            {
                message = "No relationship history with this person.";
                return false;
            }
            if (rec.ConflictLevel <= 5f && rec.Type != RelationshipType.Rival)
            {
                message = "There is no major conflict to reconcile.";
                return false;
            }

            float recovery = 8f + playerCharisma * 0.14f;
            rec.ConflictLevel = Clamp(rec.ConflictLevel - recovery * 1.4f);
            rec.Jealousy = Clamp(rec.Jealousy - recovery);
            rec.Trust = Clamp(rec.Trust + recovery * 0.65f);
            rec.Affection = Clamp(rec.Affection + recovery * 0.55f);
            if (rec.Type == RelationshipType.Rival && rec.Trust >= 30f && rec.ConflictLevel < 35f)
            {
                rec.Type = RelationshipType.Acquaintance;
            }
            rec.Timeline.Insert(0, formattedDate + ": Made peace and reconciled");
            message = "Sincere apology eased tensions and rebuilt trust.";
            return true;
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

            // Trigger jealousy in any existing romantic partner/spouse if applicable
            foreach (RelationshipRecord other in _relationships.Values)
            {
                if (other.TargetNpcId != npcId && (other.Type == RelationshipType.RomanticPartner || other.Type == RelationshipType.Spouse))
                {
                    other.Jealousy = Clamp(other.Jealousy + 35f);
                    other.Trust = Clamp(other.Trust - 18f);
                    other.ConflictLevel = Clamp(other.ConflictLevel + 22f);
                    other.Timeline.Insert(0, "Felt hurt and jealous over divided affection.");
                }
            }

            rec.Type = RelationshipType.RomanticPartner;
            rec.Timeline.Insert(0, "Started a romantic relationship.");
            statusMessage = "You and this person are now romantic partners.";
            return true;
        }

        public bool TryMarry(string npcId, int playerAge, int npcAge, string formattedDate, out string statusMessage)
        {
            if (playerAge < 21 || npcAge < 18)
            {
                statusMessage = "Marriage requires player age >= 21 and partner age >= 18.";
                return false;
            }

            RelationshipRecord rec = Get(npcId);
            if (rec == null || rec.Type != RelationshipType.RomanticPartner)
            {
                statusMessage = "You must be romantic partners before proposing marriage.";
                return false;
            }

            foreach (RelationshipRecord other in _relationships.Values)
            {
                if (other.Type == RelationshipType.Spouse && other.TargetNpcId != npcId)
                {
                    statusMessage = "You are already married to someone else.";
                    return false;
                }
            }

            if (rec.Trust < 78f || rec.Affection < 78f || rec.ConflictLevel > 25f)
            {
                statusMessage = "Marriage requires strong Trust (>= 78), Affection (>= 78), and low Conflict.";
                return false;
            }

            rec.Type = RelationshipType.Spouse;
            rec.Trust = Clamp(rec.Trust + 8f);
            rec.Affection = Clamp(rec.Affection + 10f);
            rec.Timeline.Insert(0, formattedDate + ": Married in Navjeevan City!");
            statusMessage = "Congratulations! You are now married.";
            return true;
        }

        public RelationshipRecord GetSpouse()
        {
            foreach (RelationshipRecord r in _relationships.Values)
            {
                if (r.Type == RelationshipType.Spouse) return r;
            }
            return null;
        }

        public void SetNpcPairBond(string npcA, string npcB, float bondValue)
        {
            string key = MakePairKey(npcA, npcB);
            if (!string.IsNullOrEmpty(key))
            {
                _npcPairBonds[key] = Clamp(bondValue);
            }
        }

        public float GetNpcPairBond(string npcA, string npcB)
        {
            string key = MakePairKey(npcA, npcB);
            float v;
            return _npcPairBonds.TryGetValue(key, out v) ? v : 45f;
        }

        public void AdjustNpcPairBond(string npcA, string npcB, float delta)
        {
            SetNpcPairBond(npcA, npcB, GetNpcPairBond(npcA, npcB) + delta);
        }

        private static string MakePairKey(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b) return string.Empty;
            return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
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
                d["jealousy"] = r.Jealousy;
                d["conflict"] = r.ConflictLevel;
                var tl = new List<object>();
                for (int i = 0; i < r.Timeline.Count; i++) tl.Add(r.Timeline[i]);
                d["timeline"] = tl;
                list.Add(d);
            }
            return list;
        }

        public Dictionary<string, object> ExportPairBondsDict()
        {
            var d = new Dictionary<string, object>();
            foreach (KeyValuePair<string, float> kv in _npcPairBonds)
            {
                d[kv.Key] = kv.Value;
            }
            return d;
        }

        public void LoadPairBondsDict(Dictionary<string, object> d)
        {
            _npcPairBonds.Clear();
            if (d == null) return;
            foreach (KeyValuePair<string, object> kv in d)
            {
                _npcPairBonds[kv.Key] = Convert.ToSingle(kv.Value);
            }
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
                    Jealousy = JsonCodec.GetFloat(d, "jealousy", 0f),
                    ConflictLevel = JsonCodec.GetFloat(d, "conflict", 0f),
                    Timeline = tl
                };
            }
        }
    }
}
