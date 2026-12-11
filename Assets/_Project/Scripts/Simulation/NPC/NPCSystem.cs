using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.NPC
{
    public enum PlayerInteractionAction
    {
        FriendlyChat = 0,
        HelpTask = 1,
        ShareJoke = 2,
        GiveGift = 3,
        Insult = 4,
        BreakPromise = 5,
        SupportInCrisis = 6,
        AskAboutMemories = 7
    }

    public sealed class InteractionOutcome
    {
        public string NpcReply;
        public float TrustDelta;
        public float AffectionDelta;
        public float RespectDelta;
        public string RecalledMemorySummary;
        public bool MemoryRecorded;
    }

    public sealed class NPCSystem
    {
        private readonly List<NPCProfile> _npcs;
        private readonly NPCMemorySystem _memorySystem;
        private readonly RelationshipSystem _relationshipSystem;
        private readonly WorldSystem _world;
        private readonly List<string> _autonomousActivityLog;

        public IList<NPCProfile> AllNPCs { get { return _npcs; } }
        public IList<string> AutonomousLog { get { return _autonomousActivityLog; } }

        public NPCSystem(
            WorldSystem world,
            NPCMemorySystem memorySystem,
            RelationshipSystem relationshipSystem,
            DeterministicRng rng)
        {
            _world = world;
            _memorySystem = memorySystem;
            _relationshipSystem = relationshipSystem;
            _npcs = NavjeevanRosterFactory.CreateInitialRoster(world, relationshipSystem, rng);
            _autonomousActivityLog = new List<string>();
        }

        public NPCProfile GetById(string npcId)
        {
            for (int i = 0; i < _npcs.Count; i++)
            {
                if (_npcs[i].Id == npcId) return _npcs[i];
            }
            return null;
        }

        public void TickNPCs(int simMinutes, int currentHour, int totalSimDay, WorldPosition playerPos, SimulationConfig config, DeterministicRng rng)
        {
            if (simMinutes <= 0) return;

            for (int i = 0; i < _npcs.Count; i++)
            {
                NPCProfile npc = _npcs[i];

                // Determine simulation tier based on distance to player
                float dist = WorldPosition.Distance(playerPos, npc.Position);
                if (dist <= config.FullSimulationRadiusMeters)
                    npc.Tier = NPCSimulationTier.Full;
                else if (dist <= config.SimplifiedSimulationRadiusMeters)
                    npc.Tier = NPCSimulationTier.Simplified;
                else
                    npc.Tier = NPCSimulationTier.Statistical;

                // Resolve scheduled location
                ScheduleSlot slot = GetSlotForHour(npc.DailySchedule, currentHour);
                if (slot != null)
                {
                    npc.CurrentLocation = slot.Location;
                    npc.CurrentActivity = slot.ActivityLabel;

                    WorldPosition target = _world.GetLocation(slot.Location).EntrancePosition;
                    if (npc.Tier == NPCSimulationTier.Statistical)
                    {
                        // Statistical tier snaps directly on schedule changes (zero pathfinding overhead)
                        npc.Position = target;
                    }
                    else
                    {
                        // Simplified & Full tiers smoothly advance toward scheduled target
                        float moveStep = (npc.Tier == NPCSimulationTier.Full ? 2.8f : 4.2f) * simMinutes;
                        npc.Position = WorldPosition.MoveTowards(npc.Position, target, moveStep);
                    }
                }
            }

            // Autonomous NPC-to-NPC social interactions when sharing a location
            if (rng.Chance(0.06f * (simMinutes / 5f)))
            {
                RunAutonomousNpcInteraction(totalSimDay, rng);
            }
        }

        private void RunAutonomousNpcInteraction(int totalSimDay, DeterministicRng rng)
        {
            if (_npcs.Count < 2) return;
            int idxA = rng.Range(0, _npcs.Count);
            NPCProfile a = _npcs[idxA];
            for (int i = 0; i < _npcs.Count; i++)
            {
                if (i == idxA) continue;
                NPCProfile b = _npcs[i];
                if (b.CurrentLocation == a.CurrentLocation && b.LastAutonomousChatDay != totalSimDay && a.CurrentActivity != "Sleeping")
                {
                    a.LastAutonomousChatDay = totalSimDay;
                    b.LastAutonomousChatDay = totalSimDay;
                    a.Emotion = a.Personality.Warmth > 0.6f ? EmotionalState.Happy : EmotionalState.Content;
                    b.Emotion = b.Personality.Warmth > 0.6f ? EmotionalState.Happy : EmotionalState.Content;

                    string note = string.Format("{0} and {1} talked at {2}.",
                        a.FullName, b.FullName, _world.GetLocation(a.CurrentLocation).DisplayName);
                    _autonomousActivityLog.Insert(0, note);
                    if (_autonomousActivityLog.Count > 20) _autonomousActivityLog.RemoveAt(_autonomousActivityLog.Count - 1);
                    break;
                }
            }
        }

        public InteractionOutcome InteractWithPlayer(
            string npcId,
            PlayerInteractionAction action,
            int playerAge,
            NeedsSystem playerNeeds,
            long simMinutes,
            string formattedDate)
        {
            NPCProfile npc = GetById(npcId);
            if (npc == null)
            {
                return new InteractionOutcome { NpcReply = "No one is nearby." };
            }

            float hygienePenalty = playerNeeds.GetSocialImpressionModifier();
            RelationshipRecord rel = _relationshipSystem.EnsureRelationship(npcId, RelationshipType.Acquaintance);
            List<NPCMemoryEntry> recalled = _memorySystem.RecallMemories(npcId, 3);
            string recalledSummary = recalled.Count > 0 ? recalled[0].Summary : string.Empty;

            float trustD = 0f;
            float affD = 0f;
            float respD = 0f;
            float famD = 2.5f;
            string reply;
            bool recordMem = false;
            MemoryEventType memType = MemoryEventType.FriendlyChat;
            string memSummary = string.Empty;
            float memImp = 0.1f;
            float memEmo = 0f;
            string timelineNote = null;

            switch (action)
            {
                case PlayerInteractionAction.HelpTask:
                    trustD = 7f + npc.Personality.Warmth * 3f;
                    affD = 5f;
                    respD = 6f;
                    memType = MemoryEventType.Helped;
                    memSummary = "You helped " + npc.FullName + " when they needed a hand.";
                    memImp = 0.72f;
                    memEmo = 0.7f;
                    recordMem = true;
                    timelineNote = formattedDate + ": Helped " + npc.FullName;
                    npc.Emotion = EmotionalState.Happy;
                    reply = "Thank you so much for helping me! I won't forget this.";
                    break;

                case PlayerInteractionAction.ShareJoke:
                    float humorFactor = 0.5f + npc.Personality.Humor;
                    affD = 5.5f * humorFactor + hygienePenalty * 5f;
                    trustD = 2.5f * humorFactor;
                    respD = 1.5f;
                    npc.Emotion = EmotionalState.Happy;
                    reply = npc.Personality.Humor > 0.6f
                        ? "Haha! That actually made my day. Always fun talking to you!"
                        : "Heh, not bad. Good to see you smiling.";
                    break;

                case PlayerInteractionAction.GiveGift:
                    trustD = 5f;
                    affD = 9f;
                    respD = 4f;
                    memType = MemoryEventType.GiftGiven;
                    memSummary = "You gave " + npc.FullName + " a thoughtful gift.";
                    memImp = 0.65f;
                    memEmo = 0.65f;
                    recordMem = true;
                    timelineNote = formattedDate + ": Shared a gift";
                    npc.Emotion = EmotionalState.Excited;
                    reply = "Oh! You really brought this for me? That is very kind of you!";
                    break;

                case PlayerInteractionAction.SupportInCrisis:
                    trustD = 12f;
                    affD = 10f;
                    respD = 9f;
                    memType = MemoryEventType.SupportedInCrisis;
                    memSummary = "You stood by " + npc.FullName + " during a difficult time.";
                    memImp = 0.92f;
                    memEmo = 0.9f;
                    recordMem = true;
                    timelineNote = formattedDate + ": Stood together in tough times";
                    npc.Emotion = EmotionalState.Happy;
                    reply = "Having you stand by me right now means everything. I truly trust you.";
                    break;

                case PlayerInteractionAction.Insult:
                    trustD = -11f;
                    affD = -14f;
                    respD = -10f;
                    memType = MemoryEventType.Insulted;
                    memSummary = "You insulted " + npc.FullName + " in public.";
                    memImp = 0.85f;
                    memEmo = -0.85f;
                    recordMem = true;
                    timelineNote = formattedDate + ": Heated insult damaged bond";
                    npc.Emotion = EmotionalState.Angry;
                    reply = "Why would you say something like that? Stay away from me for a while.";
                    break;

                case PlayerInteractionAction.BreakPromise:
                    trustD = -15f;
                    affD = -7f;
                    respD = -12f;
                    memType = MemoryEventType.BrokenPromise;
                    memSummary = "You broke an important promise made to " + npc.FullName + ".";
                    memImp = 0.88f;
                    memEmo = -0.8f;
                    recordMem = true;
                    timelineNote = formattedDate + ": Broke a promise";
                    npc.Emotion = EmotionalState.Sad;
                    reply = "You gave your word and didn't show up. It's hard to trust you now.";
                    break;

                case PlayerInteractionAction.AskAboutMemories:
                    if (recalled.Count > 0)
                    {
                        reply = string.Format("I still remember ({0}): \"{1}\"", recalled[0].FormattedDate, recalled[0].Summary);
                    }
                    else
                    {
                        reply = "We haven't made any major shared memories yet—let's spend more time together.";
                    }
                    famD = 1f;
                    break;

                default: // FriendlyChat
                    trustD = (2.5f + npc.Personality.Warmth * 2f) + hygienePenalty * 4f;
                    affD = (3.0f + npc.Personality.Warmth * 2f) + hygienePenalty * 4f;
                    respD = 2f + hygienePenalty * 3f;
                    if (playerNeeds.HasPoorHygiene)
                    {
                        reply = "Hey... nice seeing you, though maybe freshen up when you get home!";
                    }
                    else if (rel.Trust < 25f)
                    {
                        reply = "Keep it brief. I still haven't forgotten how things went earlier.";
                    }
                    else if (recalled.Count > 0 && recalled[0].EmotionalSignificance > 0.5f)
                    {
                        reply = string.Format("Always good to see you! I still appreciate when: {0}", recalled[0].Summary);
                    }
                    else
                    {
                        reply = string.Format("Good to see you! I'm currently {0}. Goal lately: {1}.",
                            npc.CurrentActivity.ToLower(), npc.Personality.PersonalGoal);
                    }
                    break;
            }

            _relationshipSystem.ApplyInteractionDelta(
                npcId, trustD, affD, respD, famD, timelineNote, playerAge, npc.AgeYears);

            bool saved = false;
            if (recordMem)
            {
                saved = _memorySystem.RecordMemory(
                    npcId, memType, memSummary, simMinutes, formattedDate,
                    "Player, " + npc.FullName, memEmo, memImp, trustD + affD * 0.5f);
            }

            // Socializing helps player social connection need
            playerNeeds.ApplyDeltas(social: action == PlayerInteractionAction.Insult ? -3f : 9f, mental: action == PlayerInteractionAction.Insult ? -5f : 3f);

            return new InteractionOutcome
            {
                NpcReply = reply,
                TrustDelta = trustD,
                AffectionDelta = affD,
                RespectDelta = respD,
                RecalledMemorySummary = recalledSummary,
                MemoryRecorded = saved
            };
        }

        public void OnNewYearPassed()
        {
            for (int i = 0; i < _npcs.Count; i++)
            {
                _npcs[i].AgeYears++;
            }
        }

        private static ScheduleSlot GetSlotForHour(List<ScheduleSlot> slots, int hour)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (hour >= slots[i].StartHour && hour < slots[i].EndHour)
                {
                    return slots[i];
                }
            }
            return slots.Count > 0 ? slots[0] : null;
        }

        public List<object> ToList()
        {
            var list = new List<object>();
            for (int i = 0; i < _npcs.Count; i++)
            {
                NPCProfile n = _npcs[i];
                var d = new Dictionary<string, object>();
                d["id"] = n.Id;
                d["age"] = n.AgeYears;
                d["emo"] = (int)n.Emotion;
                d["loc"] = (int)n.CurrentLocation;
                d["px"] = n.Position.X;
                d["pz"] = n.Position.Z;
                list.Add(d);
            }
            return list;
        }

        public void LoadFromList(List<object> list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i] as Dictionary<string, object>;
                if (d == null) continue;
                NPCProfile npc = GetById(JsonCodec.GetString(d, "id", ""));
                if (npc == null) continue;
                npc.AgeYears = JsonCodec.GetInt(d, "age", npc.AgeYears);
                npc.Emotion = (EmotionalState)JsonCodec.GetInt(d, "emo", 0);
                npc.CurrentLocation = (NavjeevanLocationId)JsonCodec.GetInt(d, "loc", (int)npc.HomeLocation);
                npc.Position = new WorldPosition(
                    JsonCodec.GetFloat(d, "px", npc.Position.X),
                    0f,
                    JsonCodec.GetFloat(d, "pz", npc.Position.Z)
                );
            }
        }
    }
}
