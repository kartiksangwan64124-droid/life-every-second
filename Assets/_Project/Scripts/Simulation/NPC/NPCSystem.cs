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

    public sealed class DialogueChoiceOption
    {
        public string Label;
        public PlayerInteractionAction Action;
        public string Hint;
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

        /// <summary>
        /// Builds personality-, relationship-, and memory-aware dialogue options for the player.
        /// </summary>
        public List<DialogueChoiceOption> GetContextualDialogueChoices(string npcId, int playerAge)
        {
            var options = new List<DialogueChoiceOption>();
            NPCProfile npc = GetById(npcId);
            if (npc == null) return options;
            RelationshipRecord rel = _relationshipSystem.Get(npcId);
            float conflict = rel != null ? rel.ConflictLevel : 0f;

            options.Add(new DialogueChoiceOption
            {
                Label = npc.Personality.Warmth >= 0.7f ? "Warm Friendly Chat" : "Polite Catch-Up",
                Action = PlayerInteractionAction.FriendlyChat,
                Hint = "Builds trust & social bond"
            });

            if (npc.Stress >= 55f || npc.Emotion == EmotionalState.Sad || npc.Emotion == EmotionalState.Stressed)
            {
                options.Add(new DialogueChoiceOption
                {
                    Label = "Support Them Through Stress (+High Trust)",
                    Action = PlayerInteractionAction.SupportInCrisis,
                    Hint = "High-importance long-term memory"
                });
            }

            options.Add(new DialogueChoiceOption
            {
                Label = "Offer to Help (" + npc.CurrentActivity + ")",
                Action = PlayerInteractionAction.HelpTask,
                Hint = "Long-term memory & respect"
            });

            if (npc.Personality.Humor >= 0.55f)
            {
                options.Add(new DialogueChoiceOption
                {
                    Label = "Crack a Light Joke",
                    Action = PlayerInteractionAction.ShareJoke,
                    Hint = "Matches their sense of humor"
                });
            }

            options.Add(new DialogueChoiceOption
            {
                Label = "Ask About Shared Memories",
                Action = PlayerInteractionAction.AskAboutMemories,
                Hint = "Recalls stored memories"
            });

            if (conflict > 10f || (rel != null && rel.Type == RelationshipType.Rival))
            {
                options.Add(new DialogueChoiceOption
                {
                    Label = "Apologize & Reconcile",
                    Action = PlayerInteractionAction.Reconcile,
                    Hint = "Reduces conflict level"
                });
            }

            options.Add(new DialogueChoiceOption
            {
                Label = "Insult / Argue (-Trust & Negative Memory)",
                Action = PlayerInteractionAction.Insult,
                Hint = "Damages relationship"
            });

            return options;
        }

        /// <summary>
        /// Generates a proactive greeting when an NPC spots the player nearby,
        /// reacting to stored memories, conflict, family role, and personality.
        /// </summary>
        public string BuildProactiveGreeting(string npcId, string playerName)
        {
            NPCProfile npc = GetById(npcId);
            if (npc == null) return string.Empty;
            string who = string.IsNullOrEmpty(playerName) ? "friend" : playerName;

            var rel = _relationshipSystem.Get(npcId);
            if (rel != null && rel.ConflictLevel > 25f)
            {
                return string.Format("{0}: \"Oh, it's you, {1}. We still need to talk about last time.\"", npc.FullName, who);
            }

            var mems = _memorySystem.RecallMemories(npcId, 1);
            if (mems.Count > 0 && mems[0].Tier == MemoryTier.LongTerm && mems[0].EmotionalSignificance > 0.4f)
            {
                return string.Format("{0}: \"Hey {1}! I still remember when you were there for me.\"", npc.FullName, who);
            }

            if (npc.IsFamily)
            {
                return string.Format("{0}: \"{1}, have you eaten properly today?\"", npc.FullName, who);
            }

            if (npc.Personality.Extraversion >= 0.65f)
            {
                return string.Format("{0}: \"Namaste {1}! Good to see you around Navjeevan City.\"", npc.FullName, who);
            }
            return string.Format("{0}: \"Hello {1}.\"", npc.FullName, who);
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

                // Distance-tiered scalable simulation (optimized for 8 GB RAM / Ryzen 5)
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
                    // Per-NPC deterministic radial spacing prevents NPCs from stacking on one coordinate
                    double angle = (i * 2.39996323) % (Math.PI * 2.0);
                    float ringRadius = 1.6f + (i % 4) * 0.75f;
                    target.X += (float)(Math.Cos(angle) * ringRadius);
                    target.Z += (float)(Math.Sin(angle) * ringRadius);
                    if (npc.Tier == NPCSimulationTier.Statistical)
                    {
                        if (scheduleChanged) npc.Position = target;
                    }
                    else
                    {
                        float moveStep = (npc.Tier == NPCSimulationTier.Full ? 2.8f : 4.2f) * simMinutes;
                        npc.Position = WorldPosition.MoveTowards(npc.Position, target, moveStep);
                    }
                }

                // Event-driven daily autonomous life tick (no per-frame heavy AI)
                if (npc.LastAutonomousLifeTickDay != totalSimDay && currentHour >= 18)
                {
                    npc.LastAutonomousLifeTickDay = totalSimDay;
                    RunNpcAutonomousDailyLife(npc, totalSimDay, rng);
                }
            }

            if (rng.Chance(0.08f * (simMinutes / 5f)))
            {
                RunAutonomousNpcInteraction(totalSimDay, rng);
            }
        }

        /// <summary>
        /// Direct autonomous daily step exposed for deterministic testing and fast simulation.
        /// </summary>
        public void RunNpcAutonomousDailyLife(NPCProfile npc, int totalSimDay, DeterministicRng rng)
        {
            if (npc == null) return;

            // 1. Needs & Energy evolution
            npc.Hunger = Clamp0100(npc.Hunger - rng.RangeFloat(12f, 22f));
            npc.SocialNeed = Clamp0100(npc.SocialNeed - rng.RangeFloat(6f, 14f));
            if (npc.Hunger < 55f) npc.Hunger = Clamp0100(npc.Hunger + 45f); // Eats daily meal

            // 2. Education progression (School -> College -> Graduated)
            if (npc.AgeYears >= 6 && npc.AgeYears <= 17)
            {
                npc.EducationLevel = NPCEducationLevel.School;
                npc.SchoolGrade = Math.Max(1, Math.Min(12, npc.AgeYears - 5));
                npc.SkillScore = Clamp0100(npc.SkillScore + (0.18f + npc.Personality.Curiosity * 0.25f));
                npc.Energy = Clamp0100(npc.Energy - 10f);
                npc.CurrentGoalProgress = Clamp0100(npc.CurrentGoalProgress + npc.Personality.Ambition * 1.4f);
            }
            else if (npc.AgeYears >= 18 && npc.AgeYears <= 22 && npc.EducationLevel != NPCEducationLevel.Graduated)
            {
                npc.EducationLevel = NPCEducationLevel.College;
                npc.SkillScore = Clamp0100(npc.SkillScore + (0.28f + npc.Personality.Ambition * 0.30f));
                npc.CurrentGoalProgress = Clamp0100(npc.CurrentGoalProgress + 1.8f);
            }
            else if (npc.AgeYears >= 23 && npc.EducationLevel == NPCEducationLevel.College)
            {
                npc.EducationLevel = NPCEducationLevel.Graduated;
                RecordAutonomousLog(npc.FullName + " graduated from college in Navjeevan City!");
                _memorySystem.RecordNpcToNpcMemory(npc.Id, npc.FullName, MemoryEventType.SharedAchievement,
                    "Graduated from college and started an adult career.", totalSimDay * 1440L, "Day " + totalSimDay, 0.8f, 0.85f, 0f);
            }

            // 3. Autonomous Career, Earnings, Promotions & Unemployment Recovery
            if (npc.AgeYears >= 18 && npc.AgeYears < 65)
            {
                if (npc.IsEmployed)
                {
                    float dailyWage = Math.Max(250f, npc.MonthlySalaryINR / 22f);
                    npc.WalletINR += dailyWage;
                    npc.Stress = Clamp0100(npc.Stress + (1f - npc.Personality.Patience) * 7f);
                    npc.Energy = Clamp0100(npc.Energy - 16f);
                    npc.SkillScore = Clamp0100(npc.SkillScore + 0.14f + npc.Personality.Ambition * 0.12f);
                    npc.CurrentGoalProgress = Clamp0100(npc.CurrentGoalProgress + npc.Personality.Ambition * 2.0f);

                    // Promotion check
                    if (npc.CareerLevel < 5 && npc.SkillScore >= (55f + npc.CareerLevel * 9f) && rng.Chance(0.015f))
                    {
                        npc.CareerLevel++;
                        npc.MonthlySalaryINR = (float)Math.Round(npc.MonthlySalaryINR * 1.18f, 0);
                        npc.SocialReputation = Clamp0100(npc.SocialReputation + 4f);
                        npc.Emotion = EmotionalState.Excited;
                        RecordAutonomousLog(string.Format("{0} earned a promotion to Level {1} ({2})!", npc.FullName, npc.CareerLevel, npc.CareerTitle));
                        _memorySystem.RecordNpcToNpcMemory(npc.Id, npc.FullName, MemoryEventType.SharedAchievement,
                            "Earned a promotion to Level " + npc.CareerLevel + ".", totalSimDay * 1440L, "Day " + totalSimDay, 0.75f, 0.75f, 0f);
                    }
                    // Occasional unemployment risk under high stress & low patience
                    else if (npc.Stress >= 88f && npc.Personality.Patience < 0.45f && rng.Chance(0.02f))
                    {
                        npc.IsEmployed = false;
                        npc.MonthlySalaryINR = 0f;
                        npc.Emotion = EmotionalState.Sad;
                        RecordAutonomousLog(npc.FullName + " left their job due to burnout and is seeking new work.");
                    }
                }
                else if (npc.AgeYears >= 21 || npc.EducationLevel == NPCEducationLevel.Graduated)
                {
                    // Autonomous job search based on skill & reputation
                    float hireChance = 0.08f + (npc.SkillScore * 0.003f) + (npc.SocialReputation * 0.002f);
                    if (rng.Chance(hireChance))
                    {
                        npc.IsEmployed = true;
                        npc.CareerLevel = Math.Max(1, npc.SkillScore >= 75f ? 2 : 1);
                        npc.CareerTitle = string.IsNullOrEmpty(npc.CareerTitle) || npc.CareerTitle == "Unemployed"
                            ? "Navjeevan Associate"
                            : npc.CareerTitle;
                        npc.MonthlySalaryINR = (float)Math.Round(20000f + npc.SkillScore * 380f, 0);
                        npc.Emotion = EmotionalState.Happy;
                        RecordAutonomousLog(string.Format("{0} landed a job as {1} (Rs.{2:0}/mo).", npc.FullName, npc.CareerTitle, npc.MonthlySalaryINR));
                    }
                }
            }
            else if (npc.AgeYears >= 65 && npc.IsEmployed)
            {
                npc.IsEmployed = false;
                npc.CareerTitle = "Retired Elder";
                npc.MonthlySalaryINR = 12000f; // Pension
                RecordAutonomousLog(npc.FullName + " retired gracefully in Navjeevan City.");
            }

            // 4. Daily rest & emotional state resolution
            npc.Energy = Clamp0100(npc.Energy + 14f);
            npc.Stress = Clamp0100(npc.Stress - 6.5f);

            if (npc.Stress >= 72f) npc.Emotion = EmotionalState.Stressed;
            else if (npc.Energy < 30f) npc.Emotion = EmotionalState.Tired;
            else if (npc.SocialNeed < 25f) npc.Emotion = EmotionalState.Sad;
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
                    ExecuteNpcPairInteraction(a, b, totalSimDay, rng);
                    break;
                }
            }
        }

        /// <summary>
        /// Executes an autonomous social encounter between two NPCs: friendships, conflicts,
        /// jealousy/apologies, adult romance (18+ non-family), marriage, and family creation.
        /// </summary>
        public string ExecuteNpcPairInteraction(NPCProfile a, NPCProfile b, int totalSimDay, DeterministicRng rng)
        {
            if (a == null || b == null || a.Id == b.Id) return string.Empty;
            a.LastAutonomousChatDay = totalSimDay;
            b.LastAutonomousChatDay = totalSimDay;

            float compat = RelationshipSystem.ComputePersonalityCompatibility(a.Personality, b.Personality);
            float bond = _relationshipSystem.GetNpcPairBond(a.Id, b.Id);
            long simMins = totalSimDay * 1440L;
            string dateLabel = "Day " + totalSimDay;
            a.SocialNeed = Clamp0100(a.SocialNeed + 16f);
            b.SocialNeed = Clamp0100(b.SocialNeed + 16f);

            // Conflict / Argument check
            bool friction = (a.Personality.Aggression + b.Personality.Aggression) > 0.80f && compat < 50f && rng.Chance(0.35f);
            if (friction)
            {
                _relationshipSystem.AdjustNpcPairBond(a.Id, b.Id, -6f);
                a.Emotion = EmotionalState.Angry;
                b.Emotion = EmotionalState.Stressed;
                string note = string.Format("{0} and {1} argued at {2}.", a.FullName, b.FullName, _world.GetLocation(a.CurrentLocation).DisplayName);
                RecordAutonomousLog(note);
                _memorySystem.RecordNpcToNpcMemory(a.Id, b.FullName, MemoryEventType.Conflict, note, simMins, dateLabel, -0.6f, 0.55f, -6f);
                _memorySystem.RecordNpcToNpcMemory(b.Id, a.FullName, MemoryEventType.Conflict, note, simMins, dateLabel, -0.6f, 0.55f, -6f);
                return note;
            }

            // Reconciliation if bond was strained and kindness is moderate
            if (bond < 38f && (a.Personality.Kindness + b.Personality.Kindness) > 1.15f && rng.Chance(0.45f))
            {
                _relationshipSystem.AdjustNpcPairBond(a.Id, b.Id, 10f);
                a.Emotion = EmotionalState.Content;
                b.Emotion = EmotionalState.Content;
                string note = string.Format("{0} apologized to {1} and they reconciled.", a.FullName, b.FullName);
                RecordAutonomousLog(note);
                _memorySystem.RecordNpcToNpcMemory(a.Id, b.FullName, MemoryEventType.Reconciled, note, simMins, dateLabel, 0.5f, 0.6f, 10f);
                _memorySystem.RecordNpcToNpcMemory(b.Id, a.FullName, MemoryEventType.Reconciled, note, simMins, dateLabel, 0.5f, 0.6f, 10f);
                return note;
            }

            // Positive friendship & trust/loyalty building
            float delta = 2.8f + compat * 0.04f;
            _relationshipSystem.AdjustNpcPairBond(a.Id, b.Id, delta);
            a.Loyalty = Clamp0100(a.Loyalty + 0.6f);
            b.Loyalty = Clamp0100(b.Loyalty + 0.6f);
            a.Emotion = a.Personality.Warmth > 0.6f ? EmotionalState.Happy : EmotionalState.Content;
            b.Emotion = b.Personality.Warmth > 0.6f ? EmotionalState.Happy : EmotionalState.Content;

            float newBond = _relationshipSystem.GetNpcPairBond(a.Id, b.Id);

            // Adult NPC-to-NPC romance, marriage & family formation (strictly 18+ non-family)
            bool bothAdults = a.AgeYears >= 18 && b.AgeYears >= 18;
            bool notFamily = !(a.IsFamily && b.IsFamily) && a.ParentNpcId != b.Id && b.ParentNpcId != a.Id;
            if (bothAdults && notFamily && newBond >= 74f && compat >= 52f)
            {
                if (string.IsNullOrEmpty(a.PartnerNpcId) && string.IsNullOrEmpty(b.PartnerNpcId))
                {
                    a.PartnerNpcId = b.Id;
                    b.PartnerNpcId = a.Id;
                    string note = string.Format("{0} and {1} began a romantic relationship!", a.FullName, b.FullName);
                    RecordAutonomousLog(note);
                    _memorySystem.RecordNpcToNpcMemory(a.Id, b.FullName, MemoryEventType.LifeEvent, note, simMins, dateLabel, 0.85f, 0.85f, 12f);
                    _memorySystem.RecordNpcToNpcMemory(b.Id, a.FullName, MemoryEventType.LifeEvent, note, simMins, dateLabel, 0.85f, 0.85f, 12f);
                    return note;
                }
                else if (a.PartnerNpcId == b.Id && !a.IsMarried && !b.IsMarried && a.AgeYears >= 21 && b.AgeYears >= 21 && newBond >= 84f && rng.Chance(0.25f))
                {
                    a.IsMarried = true;
                    b.IsMarried = true;
                    a.SocialReputation = Clamp0100(a.SocialReputation + 5f);
                    b.SocialReputation = Clamp0100(b.SocialReputation + 5f);
                    string note = string.Format("{0} and {1} got married in Navjeevan City!", a.FullName, b.FullName);
                    RecordAutonomousLog(note);
                    _memorySystem.RecordNpcToNpcMemory(a.Id, b.FullName, MemoryEventType.LifeEvent, note, simMins, dateLabel, 0.95f, 0.95f, 15f);
                    _memorySystem.RecordNpcToNpcMemory(b.Id, a.FullName, MemoryEventType.LifeEvent, note, simMins, dateLabel, 0.95f, 0.95f, 15f);
                    return note;
                }
            }

            string chatNote = string.Format("{0} and {1} caught up at {2}.", a.FullName, b.FullName, _world.GetLocation(a.CurrentLocation).DisplayName);
            RecordAutonomousLog(chatNote);
            if (newBond >= 70f && rng.Chance(0.2f))
            {
                _memorySystem.RecordNpcToNpcMemory(a.Id, b.FullName, MemoryEventType.FriendlyChat, chatNote, simMins, dateLabel, 0.35f, 0.35f, 3f);
            }
            return chatNote;
        }

        private void RecordAutonomousLog(string note)
        {
            _autonomousActivityLog.Insert(0, note);
            if (_autonomousActivityLog.Count > 30) _autonomousActivityLog.RemoveAt(_autonomousActivityLog.Count - 1);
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
            string weatherLabel = "",
            float playerReputation = 50f)
        {
            NPCProfile npc = GetById(npcId);
            if (npc == null)
            {
                return new InteractionOutcome { NpcReply = "No one is nearby.", DialogueSource = "None" };
            }

            float hygienePenalty = playerNeeds != null ? playerNeeds.GetSocialImpressionModifier() : 0f;
            // Reputation shapes how warmly or guardedly NPCs respond
            float repMod = (playerReputation - 50f) * 0.04f; // -2.0 .. +2.0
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
                    trustD = 7f + npc.Personality.Warmth * 3f + repMod;
                    affD = 5f + repMod * 0.5f;
                    respD = 6f + repMod;
                    npc.Loyalty = Clamp0100(npc.Loyalty + 2f);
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
                    affD = 5.5f * humorFactor + hygienePenalty * 5f + repMod * 0.4f;
                    trustD = 2.5f * humorFactor;
                    respD = 1.5f;
                    npc.Emotion = EmotionalState.Happy;
                    break;

                case PlayerInteractionAction.GiveGift:
                    trustD = 5f;
                    affD = 9f;
                    respD = 4f;
                    npc.Loyalty = Clamp0100(npc.Loyalty + 1.5f);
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
                    npc.Loyalty = Clamp0100(npc.Loyalty + 5f);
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
                    npc.Loyalty = Clamp0100(npc.Loyalty - 6f);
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
                    npc.Loyalty = Clamp0100(npc.Loyalty - 8f);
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
                    trustD = ((2.5f + npc.Personality.Warmth * 2f) * introFactor) + hygienePenalty * 4f + repMod;
                    affD = ((3.0f + npc.Personality.Warmth * 2f) * introFactor) + hygienePenalty * 4f + repMod * 0.6f;
                    respD = 2f + hygienePenalty * 3f + repMod;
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

        private static float Clamp0100(float v)
        {
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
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
                d["hunger"] = n.Hunger;
                d["energy"] = n.Energy;
                d["stress"] = n.Stress;
                d["social"] = n.SocialNeed;
                d["goalProg"] = n.CurrentGoalProgress;
                d["chatDay"] = n.LastAutonomousChatDay;
                d["lifeDay"] = n.LastAutonomousLifeTickDay;
                d["eduLvl"] = (int)n.EducationLevel;
                d["grade"] = n.SchoolGrade;
                d["skill"] = n.SkillScore;
                d["careerTitle"] = n.CareerTitle ?? string.Empty;
                d["careerLvl"] = n.CareerLevel;
                d["employed"] = n.IsEmployed;
                d["salary"] = n.MonthlySalaryINR;
                d["rep"] = n.SocialReputation;
                d["loyalty"] = n.Loyalty;
                d["partner"] = n.PartnerNpcId ?? string.Empty;
                d["married"] = n.IsMarried;
                d["parent"] = n.ParentNpcId ?? string.Empty;
                var kids = new List<object>();
                if (n.ChildrenNpcIds != null)
                {
                    for (int c = 0; c < n.ChildrenNpcIds.Count; c++) kids.Add(n.ChildrenNpcIds[c]);
                }
                d["children"] = kids;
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
                npc.Hunger = JsonCodec.GetFloat(d, "hunger", npc.Hunger);
                npc.Energy = JsonCodec.GetFloat(d, "energy", 85f);
                npc.Stress = JsonCodec.GetFloat(d, "stress", 18f);
                npc.SocialNeed = JsonCodec.GetFloat(d, "social", npc.SocialNeed);
                npc.CurrentGoalProgress = JsonCodec.GetFloat(d, "goalProg", 25f);
                npc.LastAutonomousChatDay = JsonCodec.GetInt(d, "chatDay", -1);
                npc.LastAutonomousLifeTickDay = JsonCodec.GetInt(d, "lifeDay", -1);
                npc.EducationLevel = (NPCEducationLevel)JsonCodec.GetInt(d, "eduLvl", (int)npc.EducationLevel);
                npc.SchoolGrade = JsonCodec.GetInt(d, "grade", npc.SchoolGrade);
                npc.SkillScore = JsonCodec.GetFloat(d, "skill", npc.SkillScore);
                npc.CareerTitle = JsonCodec.GetString(d, "careerTitle", npc.CareerTitle);
                npc.CareerLevel = JsonCodec.GetInt(d, "careerLvl", npc.CareerLevel);
                npc.IsEmployed = JsonCodec.GetBool(d, "employed", npc.IsEmployed);
                npc.MonthlySalaryINR = JsonCodec.GetFloat(d, "salary", npc.MonthlySalaryINR);
                npc.SocialReputation = JsonCodec.GetFloat(d, "rep", npc.SocialReputation);
                npc.Loyalty = JsonCodec.GetFloat(d, "loyalty", npc.Loyalty);
                npc.PartnerNpcId = JsonCodec.GetString(d, "partner", npc.PartnerNpcId);
                npc.IsMarried = JsonCodec.GetBool(d, "married", npc.IsMarried);
                npc.ParentNpcId = JsonCodec.GetString(d, "parent", npc.ParentNpcId);

                var kidsRaw = JsonCodec.GetList(d, "children");
                if (kidsRaw != null)
                {
                    if (npc.ChildrenNpcIds == null) npc.ChildrenNpcIds = new List<string>();
                    npc.ChildrenNpcIds.Clear();
                    for (int k = 0; k < kidsRaw.Count; k++)
                    {
                        if (kidsRaw[k] != null) npc.ChildrenNpcIds.Add(kidsRaw[k].ToString());
                    }
                }
            }
        }
    }
}
