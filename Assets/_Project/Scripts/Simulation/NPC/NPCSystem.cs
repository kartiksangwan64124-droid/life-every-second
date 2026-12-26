using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC.Dialogue;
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
        AskAboutMemories = 7,
        Reconcile = 8
    }

    public sealed class InteractionOutcome
    {
        public string NpcReply;
        public string DialogueSource;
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
        private IDialogueProvider _dialogueProvider;

        public IList<NPCProfile> AllNPCs { get { return _npcs; } }
        public IList<string> AutonomousLog { get { return _autonomousActivityLog; } }

        public NPCSystem(
            WorldSystem world,
            NPCMemorySystem memorySystem,
            RelationshipSystem relationshipSystem,
            DeterministicRng rng,
            IDialogueProvider dialogueProvider = null)
        {
            _world = world;
            _memorySystem = memorySystem;
            _relationshipSystem = relationshipSystem;
            _npcs = NavjeevanRosterFactory.CreateInitialRoster(world, relationshipSystem, rng);
            _autonomousActivityLog = new List<string>();
            _dialogueProvider = dialogueProvider ?? new RuleBasedDialogueProvider();
        }

        public void SetDialogueProvider(IDialogueProvider provider)
        {
            _dialogueProvider = provider ?? new RuleBasedDialogueProvider();
        }

        public NPCProfile GetById(string npcId)
        {
            for (int i = 0; i < _npcs.Count; i++)
            {
                if (_npcs[i].Id == npcId) return _npcs[i];
            }
            return null;
        }

        public NPCProfile RegisterChildNpc(string childName)
        {
            string id = "npc_child_" + (_npcs.Count + 1);
            var child = NavjeevanRosterFactory.CreateChildNpc(id, string.IsNullOrEmpty(childName) ? "Aarohi Sharma" : childName, _world, _relationshipSystem);
            _npcs.Add(child);
            return child;
        }

        public void TickNPCs(int simMinutes, int currentHour, int totalSimDay, WorldPosition playerPos, SimulationConfig config, DeterministicRng rng)
        {
            if (simMinutes <= 0) return;

            for (int i = 0; i < _npcs.Count; i++)
            {
                NPCProfile npc = _npcs[i];

                // Distance-tiered scalable simulation
                float dist = WorldPosition.Distance(playerPos, npc.Position);
                if (dist <= config.FullSimulationRadiusMeters)
                    npc.Tier = NPCSimulationTier.Full;
                else if (dist <= config.SimplifiedSimulationRadiusMeters)
                    npc.Tier = NPCSimulationTier.Simplified;
                else
                    npc.Tier = NPCSimulationTier.Statistical;

                ScheduleSlot slot = GetSlotForHour(npc.DailySchedule, currentHour);
                if (slot != null)
                {
                    bool scheduleChanged = npc.CurrentLocation != slot.Location;
                    npc.CurrentLocation = slot.Location;
                    npc.CurrentActivity = slot.ActivityLabel;

                    WorldPosition target = _world.GetLocation(slot.Location).EntrancePosition;
                    if (npc.Tier == NPCSimulationTier.Statistical)
                    {
                        // Event-based snap only on schedule change (minimal CPU cost)
                        if (scheduleChanged) npc.Position = target;
                    }
                    else
                    {
                        float moveStep = (npc.Tier == NPCSimulationTier.Full ? 2.8f : 4.2f) * simMinutes;
                        npc.Position = WorldPosition.MoveTowards(npc.Position, target, moveStep);
                    }
                }

                // Autonomous daily personal progression (energy, stress, goal progress, earnings)
                if (npc.LastAutonomousLifeTickDay != totalSimDay && currentHour >= 18)
                {
                    npc.LastAutonomousLifeTickDay = totalSimDay;
                    RunNpcAutonomousDailyLife(npc, rng);
                }
            }

            if (rng.Chance(0.06f * (simMinutes / 5f)))
            {
                RunAutonomousNpcInteraction(totalSimDay, rng);
            }
        }

        private void RunNpcAutonomousDailyLife(NPCProfile npc, DeterministicRng rng)
        {
            if (npc.CurrentActivity != null && npc.CurrentActivity.Contains("Working"))
            {
                npc.WalletINR += rng.Range(350, 1100);
                npc.Stress = Math.Min(100f, npc.Stress + (1f - npc.Personality.Patience) * 8f);
                npc.Energy = Math.Max(20f, npc.Energy - 18f);
                npc.CurrentGoalProgress = Math.Min(100f, npc.CurrentGoalProgress + npc.Personality.Ambition * 2.2f);
            }
            else
            {
                npc.Energy = Math.Min(100f, npc.Energy + 12f);
                npc.Stress = Math.Max(5f, npc.Stress - 6f);
                npc.CurrentGoalProgress = Math.Min(100f, npc.CurrentGoalProgress + npc.Personality.Curiosity * 1.1f);
            }

            if (npc.Stress >= 72f) npc.Emotion = EmotionalState.Stressed;
            else if (npc.Energy < 30f) npc.Emotion = EmotionalState.Tired;
            else if (npc.CurrentGoalProgress > 60f && npc.Personality.Warmth > 0.65f) npc.Emotion = EmotionalState.Happy;
            else npc.Emotion = EmotionalState.Content;
        }

        private void RunAutonomousNpcInteraction(int totalSimDay, DeterministicRng rng)
        {
            if (_npcs.Count < 2) return;
            int idxA = rng.Range(0, _npcs.Count);
            NPCProfile a = _npcs[idxA];
            if (a.CurrentActivity == "Sleeping") return;

            for (int i = 0; i < _npcs.Count; i++)
            {
                if (i == idxA) continue;
                NPCProfile b = _npcs[i];
                if (b.CurrentLocation == a.CurrentLocation && b.LastAutonomousChatDay != totalSimDay && b.CurrentActivity != "Sleeping")
                {
                    a.LastAutonomousChatDay = totalSimDay;
                    b.LastAutonomousChatDay = totalSimDay;

                    float compat = RelationshipSystem.ComputePersonalityCompatibility(a.Personality, b.Personality);
                    bool friction = (a.Personality.Aggression + b.Personality.Aggression) > 0.85f && compat < 48f && rng.Chance(0.4f);

                    if (friction)
                    {
                        _relationshipSystem.AdjustNpcPairBond(a.Id, b.Id, -4.5f);
                        a.Emotion = EmotionalState.Angry;
                        b.Emotion = EmotionalState.Stressed;
                        RecordAutonomousLog(string.Format("{0} and {1} had a disagreement at {2}.",
                            a.FullName, b.FullName, _world.GetLocation(a.CurrentLocation).DisplayName));
                    }
                    else
                    {
                        _relationshipSystem.AdjustNpcPairBond(a.Id, b.Id, 2.5f + compat * 0.03f);
                        a.Emotion = a.Personality.Warmth > 0.6f ? EmotionalState.Happy : EmotionalState.Content;
                        b.Emotion = b.Personality.Warmth > 0.6f ? EmotionalState.Happy : EmotionalState.Content;
                        RecordAutonomousLog(string.Format("{0} and {1} caught up at {2}.",
                            a.FullName, b.FullName, _world.GetLocation(a.CurrentLocation).DisplayName));
                    }
                    break;
                }
            }
        }

        private void RecordAutonomousLog(string note)
        {
            _autonomousActivityLog.Insert(0, note);
            if (_autonomousActivityLog.Count > 25) _autonomousActivityLog.RemoveAt(_autonomousActivityLog.Count - 1);
        }

        public InteractionOutcome InteractWithPlayer(
            string npcId,
            PlayerInteractionAction action,
            int playerAge,
            NeedsSystem playerNeeds,
            long simMinutes,
            string formattedDate,
            string playerName = "Player",
            float playerCharisma = 50f,
            string weatherLabel = "")
        {
            NPCProfile npc = GetById(npcId);
            if (npc == null)
            {
                return new InteractionOutcome { NpcReply = "No one is nearby.", DialogueSource = "None" };
            }

            float hygienePenalty = playerNeeds != null ? playerNeeds.GetSocialImpressionModifier() : 0f;
            RelationshipRecord rel = _relationshipSystem.EnsureRelationship(npcId, RelationshipType.Acquaintance);
            List<NPCMemoryEntry> recalled = _memorySystem.RecallContextualMemories(npcId, action.ToString(), 3);
            string recalledSummary = recalled.Count > 0 ? recalled[0].Summary : string.Empty;

            float trustD = 0f;
            float affD = 0f;
            float respD = 0f;
            float famD = 2.5f;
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
                    break;

                case PlayerInteractionAction.ShareJoke:
                    float humorFactor = 0.5f + npc.Personality.Humor;
                    affD = 5.5f * humorFactor + hygienePenalty * 5f;
                    trustD = 2.5f * humorFactor;
                    respD = 1.5f;
                    npc.Emotion = EmotionalState.Happy;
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
                    break;

                case PlayerInteractionAction.AskAboutMemories:
                    famD = 1f;
                    break;

                case PlayerInteractionAction.Reconcile:
                    string recMsg;
                    if (_relationshipSystem.TryReconcile(npcId, playerCharisma, formattedDate, out recMsg))
                    {
                        memType = MemoryEventType.Reconciled;
                        memSummary = "You apologized sincerely and reconciled with " + npc.FullName + ".";
                        memImp = 0.68f;
                        memEmo = 0.5f;
                        recordMem = true;
                        npc.Emotion = EmotionalState.Content;
                    }
                    famD = 2f;
                    break;

                default: // FriendlyChat
                    float introFactor = npc.Personality.Extraversion >= 0.5f ? 1.1f : 0.9f;
                    trustD = ((2.5f + npc.Personality.Warmth * 2f) * introFactor) + hygienePenalty * 4f;
                    affD = ((3.0f + npc.Personality.Warmth * 2f) * introFactor) + hygienePenalty * 4f;
                    respD = 2f + hygienePenalty * 3f;
                    break;
            }

            if (action != PlayerInteractionAction.Reconcile)
            {
                _relationshipSystem.ApplyInteractionDelta(
                    npcId, trustD, affD, respD, famD, timelineNote, playerAge, npc.AgeYears);
            }

            bool saved = false;
            if (recordMem)
            {
                saved = _memorySystem.RecordMemory(
                    npcId, memType, memSummary, simMinutes, formattedDate,
                    "Player, " + npc.FullName, memEmo, memImp, trustD + affD * 0.5f);
            }

            var req = new DialogueRequest
            {
                Npc = npc,
                Relationship = rel,
                RecalledMemories = recalled,
                Action = action,
                PlayerAgeYears = playerAge,
                PlayerStage = LifeCycleSystem.ComputeStageForAge(playerAge),
                PlayerName = string.IsNullOrEmpty(playerName) ? "Friend" : playerName,
                PlayerPoorHygiene = playerNeeds != null && playerNeeds.HasPoorHygiene,
                WeatherLabel = weatherLabel,
                SeedOffset = (int)(simMinutes % 97) + npc.RecentConversationLines.Count
            };

            DialogueResponse resp = _dialogueProvider.GenerateReply(req);
            if (npc.RecentConversationLines == null) npc.RecentConversationLines = new List<string>();
            npc.RecentConversationLines.Insert(0, formattedDate + ": " + resp.ReplyText);
            if (npc.RecentConversationLines.Count > 12) npc.RecentConversationLines.RemoveAt(npc.RecentConversationLines.Count - 1);

            if (playerNeeds != null)
            {
                playerNeeds.ApplyDeltas(
                    social: action == PlayerInteractionAction.Insult ? -3f : 9f,
                    mental: action == PlayerInteractionAction.Insult ? -5f : 3f,
                    stress: action == PlayerInteractionAction.Insult ? 6f : -2.5f
                );
            }

            return new InteractionOutcome
            {
                NpcReply = resp.ReplyText,
                DialogueSource = resp.SourceProvider,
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
                d["name"] = n.FullName;
                d["role"] = n.RoleLabel;
                d["isFamily"] = n.IsFamily;
                d["age"] = n.AgeYears;
                d["emo"] = (int)n.Emotion;
                d["loc"] = (int)n.CurrentLocation;
                d["px"] = n.Position.X;
                d["pz"] = n.Position.Z;
                d["wallet"] = n.WalletINR;
                d["energy"] = n.Energy;
                d["stress"] = n.Stress;
                d["goalProg"] = n.CurrentGoalProgress;
                d["chatDay"] = n.LastAutonomousChatDay;
                d["lifeDay"] = n.LastAutonomousLifeTickDay;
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
                string id = JsonCodec.GetString(d, "id", "");
                NPCProfile npc = GetById(id);
                if (npc == null && id.StartsWith("npc_child_"))
                {
                    npc = NavjeevanRosterFactory.CreateChildNpc(id, JsonCodec.GetString(d, "name", "Child"), _world, _relationshipSystem);
                    _npcs.Add(npc);
                }
                if (npc == null) continue;
                npc.AgeYears = JsonCodec.GetInt(d, "age", npc.AgeYears);
                npc.Emotion = (EmotionalState)JsonCodec.GetInt(d, "emo", 0);
                npc.CurrentLocation = (NavjeevanLocationId)JsonCodec.GetInt(d, "loc", (int)npc.HomeLocation);
                npc.Position = new WorldPosition(
                    JsonCodec.GetFloat(d, "px", npc.Position.X),
                    0f,
                    JsonCodec.GetFloat(d, "pz", npc.Position.Z)
                );
                npc.WalletINR = JsonCodec.GetFloat(d, "wallet", npc.WalletINR);
                npc.Energy = JsonCodec.GetFloat(d, "energy", 85f);
                npc.Stress = JsonCodec.GetFloat(d, "stress", 18f);
                npc.CurrentGoalProgress = JsonCodec.GetFloat(d, "goalProg", 25f);
                npc.LastAutonomousChatDay = JsonCodec.GetInt(d, "chatDay", -1);
                npc.LastAutonomousLifeTickDay = JsonCodec.GetInt(d, "lifeDay", -1);
            }
        }
    }
}
