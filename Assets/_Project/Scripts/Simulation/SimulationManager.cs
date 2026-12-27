using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Consequences;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.Events;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.NPC.Dialogue;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.Tasks;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation
{
    public sealed class SimulationManager
    {
        public SimulationConfig Config { get; private set; }
        public DeterministicRng Rng { get; private set; }
        public TimeSystem Time { get; private set; }
        public LifeCycleSystem LifeCycle { get; private set; }
        public CharacterStatsSystem Stats { get; private set; }
        public NeedsSystem Needs { get; private set; }
        public HealthSystem Health { get; private set; }
        public WorldSystem World { get; private set; }
        public InventorySystem Inventory { get; private set; }
        public EconomySystem Economy { get; private set; }
        public EducationSystem Education { get; private set; }
        public CareerSystem Career { get; private set; }
        public NPCMemorySystem NpcMemories { get; private set; }
        public RelationshipSystem Relationships { get; private set; }
        public NPCSystem NPCs { get; private set; }
        public EventSystem Events { get; private set; }
        public ConsequenceEngine Consequences { get; private set; }
        public LifeTaskSystem Tasks { get; private set; }
        public OptionalExternalAIDialogueProvider DialogueRouter { get; private set; }

        public List<string> Journal { get; private set; }
        public List<string> DecisionHistory { get; private set; }
        public List<string> SmartphoneMessages { get; private set; }
        public bool IsPlayerSleeping { get; set; }
        public bool IsPlayerRunning { get; set; }

        private float _accumulator;
        private int _lastProcessedHour = -1;
        private int _lastProcessedDay = -1;
        private bool _explicitSleepLock = false;

        public event Action<string> OnJournalEntryAdded;

        public SimulationManager(
            string playerName,
            GenderOption gender,
            int seed,
            StartingLifeMode startMode,
            SimulationConfig config = null)
        {
            Config = config ?? SimulationConfig.CreateDefault();
            Rng = new DeterministicRng(seed);

            int startYear = startMode == StartingLifeMode.MvpAgeTen
                ? Config.StartCalendarYear + 10
                : Config.StartCalendarYear;
            Time = new TimeSystem(Config, new GameDateTime(startYear, 4, 1, 7, 30));

            LifeCycle = new LifeCycleSystem(startMode, Rng);
            Stats = new CharacterStatsSystem(playerName, gender, seed, Rng);
            Needs = new NeedsSystem();
            Health = new HealthSystem();
            World = new WorldSystem();
            Inventory = new InventorySystem();
            Economy = new EconomySystem(startMode == StartingLifeMode.MvpAgeTen ? 250f : 0f);
            Education = new EducationSystem(LifeCycle.AgeYears);
            Career = new CareerSystem();
            NpcMemories = new NPCMemorySystem();
            Relationships = new RelationshipSystem();
            DialogueRouter = new OptionalExternalAIDialogueProvider();
            NPCs = new NPCSystem(World, NpcMemories, Relationships, Rng, DialogueRouter);
            Events = new EventSystem();
            Consequences = new ConsequenceEngine();
            Tasks = new LifeTaskSystem();

            Journal = new List<string>();
            DecisionHistory = new List<string>();
            SmartphoneMessages = new List<string>();

            WireInternalCallbacks();
            Tasks.EnsureTasksForStage(LifeCycle.CurrentStage, LifeCycle.AgeYears, Career.CurrentCareer != CareerPath.None);
            AddJournal(startMode == StartingLifeMode.MvpAgeTen
                ? "New life begins at age 10 in Navjeevan City!"
                : "A new human life has been conceived in Navjeevan City.");
            AddPhoneMessage("Meera (Maa)", "Welcome to a brand new morning in Navjeevan Enclave!");
        }

        private void WireInternalCallbacks()
        {
            Time.OnHourChanged += HandleHourChanged;
            Time.OnDayChanged += HandleDayChanged;
            Time.OnYearChanged += HandleYearChanged;

            LifeCycle.OnBirthday += delegate(int newAge)
            {
                AddJournal(string.Format("Happy Birthday! You are now {0} years old.", newAge));
                AddPhoneMessage("Family", string.Format("Happy {0}th Birthday, {1}!", newAge, Stats.FullName));
                Education.OnAcademicYearPassed(newAge);
                NPCs.OnNewYearPassed();
                Stats.AddLegacyPoints(5);

                if (newAge >= 6 && newAge <= 18)
                {
                    float gift = 150f + newAge * 25f;
                    Economy.EarnMoney(gift, "Birthday blessing from family");
                }
            };

            LifeCycle.OnStageChanged += delegate(LifeStage prev, LifeStage next)
            {
                AddJournal("Life Stage Transition: " + LifeCycleSystem.GetStageDisplayName(next));
                AddPhoneMessage("Life Update", "Entered " + LifeCycleSystem.GetStageDisplayName(next));
                if (next == LifeStage.SchoolAge)
                {
                    Education.EnsureEnrolledForAge(LifeCycle.AgeYears);
                }
                Tasks.EnsureTasksForStage(next, LifeCycle.AgeYears, Career.CurrentCareer != CareerPath.None);
            };

            LifeCycle.OnMilestoneAchieved += delegate(string milestone)
            {
                AddJournal("Milestone Unlocked: " + milestone);
                Stats.AddLegacyPoints(10);
            };

            LifeCycle.OnDeath += delegate(string cause)
            {
                AddJournal("End of Life: " + cause);
                Time.SetSpeed(SimulationSpeed.Paused);
            };

            Health.OnIllnessContracted += delegate(IllnessType ill)
            {
                AddJournal("Health Alert: Contracted " + ill);
                AddPhoneMessage("Dr. Vikram", "Take rest or visit Navjeevan General Hospital for " + ill + ".");
            };

            Health.OnIllnessRecovered += delegate(IllnessType ill)
            {
                AddJournal("Recovered from " + ill + ".");
            };
        }

        public void StepRealTime(float realDeltaSeconds)
        {
            if (!LifeCycle.IsAlive || Time.IsPaused || LifeCycle.IsPrenatal) return;
            _accumulator += realDeltaSeconds;
            while (_accumulator >= Config.FixedTickRealSeconds)
            {
                _accumulator -= Config.FixedTickRealSeconds;
                int simMinutes = Time.AdvanceFixedRealStep(Config.FixedTickRealSeconds);
                if (simMinutes > 0)
                {
                    StepSimulationMinutes(simMinutes);
                }
            }
        }

        public void AdvanceSimMinutes(int simMinutes)
        {
            if (!LifeCycle.IsAlive || simMinutes <= 0) return;
            int chunk = 15;
            int remaining = simMinutes;
            while (remaining > 0)
            {
                int step = remaining > chunk ? chunk : remaining;
                Time.AdvanceBySimMinutes(step);
                StepSimulationMinutes(step);
                remaining -= step;
            }
        }

        private void StepSimulationMinutes(int simMinutes)
        {
            if (!LifeCycle.IsAlive || LifeCycle.IsPrenatal) return;

            Needs.TickNeeds(simMinutes, IsPlayerSleeping, IsPlayerRunning, Config, LifeCycle.AgeYears);
            Health.TickHealth(simMinutes, Needs, LifeCycle.AgeYears, Rng);
            NPCs.TickNPCs(simMinutes, Time.Current.Hour, Time.TotalSimDays, World.PlayerPosition, Config, Rng);

            if (Health.PhysicalHealth <= 0f)
            {
                LifeCycle.TriggerDeath("Critical physical health failure.");
            }
        }

        private void HandleHourChanged(GameDateTime now)
        {
            if (_lastProcessedHour == now.Hour) return;
            _lastProcessedHour = now.Hour;

            if (!_explicitSleepLock && IsPlayerSleeping && Needs.Sleep >= 96f && now.Hour >= 6 && now.Hour <= 10)
            {
                IsPlayerSleeping = false;
                AddJournal("Woke up refreshed at " + now.FormatClock() + ".");
            }

            if (!IsPlayerSleeping && now.Hour >= 8 && now.Hour <= 21)
            {
                Events.TryTriggerRandomEvent(
                    LifeCycle.AgeYears,
                    World.PlayerCurrentZone,
                    Health.PhysicalHealth,
                    Time.TotalSimDays,
                    Rng,
                    now.GetSeason(),
                    World.CurrentWeather,
                    DecisionHistory
                );
            }
        }

        private void HandleDayChanged(GameDateTime now)
        {
            if (_lastProcessedDay == Time.TotalSimDays) return;
            _lastProcessedDay = Time.TotalSimDays;

            LifeCycle.AdvanceOneDay(Config.DaysPerMonth, Config.MonthsPerYear, Health.PhysicalHealth, Rng);
            NpcMemories.DecayDailyMemories();
            World.UpdateDailyWeather(now.GetSeason(), Rng);

            // Evaluate delayed & conditional long-term consequences
            List<string> consLogs = Consequences.TickDaily(
                Time.TotalSimDays,
                now.FormatDate(),
                DecisionHistory,
                Stats,
                Needs,
                Economy,
                NPCs,
                NpcMemories,
                Relationships,
                Rng
            );
            for (int i = 0; i < consLogs.Count; i++)
            {
                AddJournal("Consequence: " + consLogs[i]);
                AddPhoneMessage("Navjeevan News", consLogs[i]);
            }

            if (now.GetDayOfWeek(Config.DaysPerMonth, Config.MonthsPerYear) == GameDayOfWeek.Sunday &&
                LifeCycle.AgeYears >= 6 && LifeCycle.AgeYears <= 18)
            {
                float pocket = Economy.AdjustForInflation(50f + LifeCycle.AgeYears * 5f);
                Economy.EarnMoney(pocket, "Weekly Pocket Money");
            }

            if (now.Day == 1)
            {
                int childrenCount = CountChildren();
                Economy.ProcessMonthlyFinances(LifeCycle.AgeYears, childrenCount);
            }
        }

        private void HandleYearChanged(int newYear)
        {
            Economy.ApplyAnnualInflation(Config.AnnualInflationRate);
            AddJournal(string.Format("Year {0} begins in Navjeevan City.", newYear));
        }

        private int CountChildren()
        {
            int count = 0;
            var all = Relationships.GetAll();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Type == RelationshipType.Child) count++;
            }
            return count;
        }

        public void ApplyPrenatalChoice(PrenatalPhaseInfo phase, PrenatalChoice choice)
        {
            if (choice == null) return;
            Health.ModifyHealth(choice.HealthDelta);
            Stats.ModifyIntelligence(choice.IntelligenceDelta);
            Stats.ModifyEmotionalResilience(choice.EmotionalDelta);
            LifeCycle.ApplyMaternalDelta(choice.MaternalHealthDelta, choice.MaternalHealthDelta * 0.5f, choice.MaternalStressDelta);
            if (!string.IsNullOrEmpty(choice.DecisionTag))
            {
                Consequences.RecordDecisionTag(choice.DecisionTag, Time.TotalSimDays, DecisionHistory, Rng);
            }
            AddJournal(string.Format("{0}: {1}", phase.Title, choice.OutcomeSummary));
        }

        /// <summary>
        /// Stage-specific interactive gameplay across Infancy, Early Childhood, Teen, Adult, and Senior stages.
        /// </summary>
        public string PerformStageActivity(StageActivityKind kind)
        {
            string msg;
            switch (kind)
            {
                case StageActivityKind.BabyFeed:
                    Needs.ApplyDeltas(hunger: 45f, thirst: 40f, mental: 8f, stress: -8f);
                    Health.ModifyHealth(2f);
                    LifeCycle.RecordEarlyDevelopment(3f, 2f, 5f);
                    AdvanceSimMinutes(30);
                    msg = "Fed warm milk & baby food. Baby feels content!";
                    break;

                case StageActivityKind.BabyNap:
                    Needs.ApplyDeltas(energy: 50f, sleep: 55f, stress: -10f);
                    AdvanceSimMinutes(120);
                    msg = "Slept peacefully in the cradle.";
                    break;

                case StageActivityKind.BabySootheAndBond:
                    Needs.ApplyDeltas(social: 25f, mental: 14f, stress: -12f);
                    Stats.ModifyEmotionalResilience(1.5f);
                    LifeCycle.RecordEarlyDevelopment(2f, 4f, 10f);
                    Relationships.ApplyInteractionDelta("npc_mother", 3f, 4f, 2f, 3f, null, LifeCycle.AgeYears, 37);
                    AdvanceSimMinutes(25);
                    msg = "Parents soothed and sang lullabies. Attachment bond strengthened!";
                    break;

                case StageActivityKind.BabyTummyTimeMilestone:
                    Needs.ApplyDeltas(energy: -10f, fitness: 8f, mental: 6f);
                    Stats.ModifyStrength(1.5f);
                    LifeCycle.RecordEarlyDevelopment(14f, 5f, 4f);
                    AdvanceSimMinutes(40);
                    msg = "Practiced tummy time and crawling! Motor skills growing.";
                    break;

                case StageActivityKind.ToddlerWalkAndExplore:
                    Needs.ApplyDeltas(energy: -10f, fitness: 10f, mental: 8f);
                    Stats.ModifyStrength(1.5f);
                    LifeCycle.RecordEarlyDevelopment(12f, 4f, 3f);
                    AdvanceSimMinutes(45);
                    msg = "Explored the house on steady feet!";
                    break;

                case StageActivityKind.ToddlerLearnWords:
                    Needs.ApplyDeltas(energy: -6f, social: 10f, mental: 8f);
                    Stats.ModifyIntelligence(2f);
                    Stats.ModifyCharisma(1.5f);
                    LifeCycle.RecordEarlyDevelopment(2f, 16f, 6f);
                    AdvanceSimMinutes(40);
                    msg = "Learned new words and rhymes with Maa!";
                    break;

                case StageActivityKind.ToddlerPlayWithToys:
                    Needs.ApplyDeltas(energy: -8f, mental: 14f, stress: -8f);
                    Stats.ModifyCreativity(2f);
                    LifeCycle.RecordEarlyDevelopment(6f, 5f, 6f);
                    AdvanceSimMinutes(45);
                    msg = "Built colourful castles and shared toys.";
                    break;

                case StageActivityKind.ToddlerStorytime:
                    Needs.ApplyDeltas(social: 15f, mental: 10f, stress: -10f);
                    Stats.ModifyEmotionalResilience(1.5f);
                    Stats.ModifyIntelligence(1.5f);
                    LifeCycle.RecordEarlyDevelopment(0f, 10f, 10f);
                    AdvanceSimMinutes(35);
                    msg = "Listened to bedtime stories from family.";
                    break;

                case StageActivityKind.PracticeHobby:
                    Needs.ApplyDeltas(energy: -10f, mental: 15f, stress: -12f, fitness: 4f);
                    Stats.ModifyCreativity(2.2f);
                    Education.TrainSkill("Communication", 1.0f);
                    AdvanceSimMinutes(60);
                    msg = "Practiced hobby (" + Stats.PrimaryHobby + "). Stress relieved!";
                    break;

                case StageActivityKind.FitnessExercise:
                    Needs.ApplyDeltas(energy: -16f, hunger: -8f, thirst: -12f, hygiene: -10f, fitness: 14f, stress: -14f, mental: 10f);
                    Stats.ModifyStrength(2f);
                    Health.ModifyHealth(3f);
                    AdvanceSimMinutes(45);
                    msg = "Completed a brisk workout in Gulmohar Park! Fitness boosted.";
                    break;

                case StageActivityKind.HealthCheckupScreening:
                    msg = VisitHospitalForTreatment();
                    Needs.ApplyDeltas(stress: -6f);
                    break;

                case StageActivityKind.MentorFamilyOrGrandkids:
                    Needs.ApplyDeltas(social: 18f, mental: 15f, stress: -10f);
                    Stats.AddLegacyPoints(8);
                    Stats.ModifyReputation(2f);
                    AdvanceSimMinutes(60);
                    msg = "Shared wisdom and warm stories with family. Legacy +8.";
                    break;

                case StageActivityKind.ReflectOnLegacy:
                    Needs.ApplyDeltas(mental: 14f, stress: -12f);
                    Stats.AddLegacyPoints(6);
                    AdvanceSimMinutes(30);
                    msg = string.Format("Reflected on your journey ({0} milestones, Legacy Score {1}).",
                        LifeCycle.AchievedMilestones.Count, Stats.LegacyPoints);
                    break;

                default:
                    msg = "Spent meaningful time in Navjeevan City.";
                    break;
            }

            AddJournal(msg);
            return msg;
        }

        public string AdvanceEarlyStageMonths(int months)
        {
            if (!LifeCycle.IsAlive || LifeCycle.IsPrenatal) return "Cannot advance months right now.";
            LifeStage prev = LifeCycle.CurrentStage;
            LifeCycle.AdvanceAgeByMonths(months, Config.DaysPerMonth, Config.MonthsPerYear, Health.PhysicalHealth, Rng);
            Needs.ApplyDeltas(hunger: 15f, thirst: 15f, energy: 15f, sleep: 15f, stress: -10f);
            if (LifeCycle.CurrentStage != prev)
            {
                return string.Format("Grew to Age {0} ({1})!", LifeCycle.AgeYears, LifeCycleSystem.GetStageDisplayName(LifeCycle.CurrentStage));
            }
            return string.Format("Age is now {0} yrs {1} mos.", LifeCycle.AgeYears, LifeCycle.AgeMonths);
        }

        public bool TryGetMarriedTo(string npcId, out string message)
        {
            NPCProfile npc = NPCs.GetById(npcId);
            if (npc == null)
            {
                message = "Citizen not found.";
                return false;
            }
            if (!Relationships.TryMarry(npcId, LifeCycle.AgeYears, npc.AgeYears, Time.Current.FormatDate(), out message))
            {
                return false;
            }
            LifeCycle.RecordMilestone("Married " + npc.FullName);
            Stats.AddLegacyPoints(25);
            AddJournal("Married " + npc.FullName + "!");
            AddPhoneMessage(npc.FullName, "Best day of my life. Welcome to our shared future!");
            return true;
        }

        public bool TryHaveChild(string childName, out string message)
        {
            if (!LifeCycle.CanMarryOrParent)
            {
                message = "Must be at least 21 years old to start a family.";
                return false;
            }
            RelationshipRecord spouse = Relationships.GetSpouse();
            if (spouse == null)
            {
                message = "Must be married before raising a child together.";
                return false;
            }
            NPCProfile child = NPCs.RegisterChildNpc(childName);
            LifeCycle.RecordMilestone("Welcomed Child: " + child.FullName);
            Stats.AddLegacyPoints(30);
            Needs.ApplyDeltas(mental: 20f, stress: 8f, social: 20f);
            message = "Welcome to the family, " + child.FullName + "!";
            AddJournal(message);
            return true;
        }

        public bool BuyItem(string itemId)
        {
            ItemDefinition def = Inventory.GetDefinition(itemId);
            if (def == null) return false;
            float price = Economy.AdjustForInflation(def.BasePriceINR);
            if (!Economy.SpendMoney(price, "Bought " + def.Name)) return false;
            Inventory.AddItem(itemId, 1);
            AddJournal(string.Format("Purchased {0} for Rs.{1:0}.", def.Name, price));
            return true;
        }

        public bool UseInventoryItem(string itemId)
        {
            ItemDefinition def = Inventory.GetDefinition(itemId);
            if (def == null || !Inventory.ConsumeItem(itemId, 1)) return false;
            Needs.ApplyDeltas(
                hunger: def.HungerRestore,
                thirst: def.ThirstRestore,
                energy: def.EnergyRestore,
                hygiene: def.HygieneRestore,
                mental: def.MoodRestore,
                stress: def.MoodRestore > 0f ? -def.MoodRestore * 0.4f : 0f
            );
            if (def.HealthRestore > 0f) Health.ModifyHealth(def.HealthRestore);
            AddJournal("Used " + def.Name + ".");
            return true;
        }

        public bool BuyVehicle(VehicleType vehicle, out string message)
        {
            if (vehicle == VehicleType.None)
            {
                message = "Invalid vehicle.";
                return false;
            }
            if ((int)World.EquippedVehicle >= (int)vehicle)
            {
                message = "You already own a " + World.EquippedVehicle + ".";
                return false;
            }
            float basePrice = vehicle == VehicleType.Bicycle ? 2800f : 38000f;
            float price = Economy.AdjustForInflation(basePrice);
            if (!Economy.SpendMoney(price, "Bought " + vehicle))
            {
                message = string.Format("Need Rs. {0:0} to buy {1}.", price, vehicle);
                return false;
            }
            World.UnlockAndEquipVehicle(vehicle);
            World.ToggleVehicleActive();
            message = string.Format("Purchased {0} for Rs. {1:0}! Press [V] or Map to ride.", vehicle, price);
            AddJournal(message);
            return true;
        }

        public string SleepForHours(int hours)
        {
            _explicitSleepLock = true;
            IsPlayerSleeping = true;
            AdvanceSimMinutes(hours * 60);
            IsPlayerSleeping = false;
            _explicitSleepLock = false;
            return string.Format("Slept for {0} hours. Energy: {1:0}%, Stress: {2:0}%", hours, Needs.Energy, Needs.Stress);
        }

        public string WashUpAtHome()
        {
            Needs.ApplyDeltas(hygiene: 55f, energy: 4f, mental: 5f, stress: -5f);
            AdvanceSimMinutes(20);
            AddJournal("Took a refreshing shower.");
            return "Hygiene restored.";
        }

        public string VisitHospitalForTreatment()
        {
            float fee = Economy.AdjustForInflation(150f);
            bool paid = LifeCycle.AgeYears < 18 || Economy.SpendMoney(fee, "Navjeevan Hospital checkup");
            if (!paid)
            {
                Health.TreatAtHospital(true);
                AdvanceSimMinutes(60);
                AddJournal("Received charity ward treatment at Navjeevan Hospital.");
                return "Treated via free civic clinic ward.";
            }
            Health.TreatAtHospital(true);
            AdvanceSimMinutes(60);
            AddJournal(LifeCycle.AgeYears < 18
                ? "Parents covered your checkup with Dr. Vikram Malhotra."
                : "Visited Dr. Vikram Malhotra at Navjeevan General Hospital.");
            return "Full medical treatment completed!";
        }

        public string ResolveActiveEventChoice(int choiceIndex)
        {
            string outcome = Events.ResolveActiveEvent(
                choiceIndex,
                Stats,
                Needs,
                Health,
                Economy,
                NPCs,
                NpcMemories,
                Relationships,
                Time.TotalSimMinutes,
                Time.Current.FormatDate(),
                DecisionHistory,
                Consequences,
                Time.TotalSimDays,
                Rng
            );
            if (!string.IsNullOrEmpty(outcome))
            {
                AddJournal("Event Outcome: " + outcome);
            }
            return outcome;
        }

        public void AddJournal(string entry)
        {
            if (string.IsNullOrEmpty(entry)) return;
            string line = string.Format("[{0} {1}] {2}", Time.Current.FormatDate(), Time.Current.FormatClock(), entry);
            Journal.Insert(0, line);
            if (Journal.Count > 80) Journal.RemoveAt(Journal.Count - 1);
            if (OnJournalEntryAdded != null) OnJournalEntryAdded(line);
        }

        public void AddPhoneMessage(string sender, string body)
        {
            if (string.IsNullOrEmpty(body)) return;
            string line = string.Format("[{0}] {1}: {2}", Time.Current.FormatClock(), sender, body);
            SmartphoneMessages.Insert(0, line);
            if (SmartphoneMessages.Count > 30) SmartphoneMessages.RemoveAt(SmartphoneMessages.Count - 1);
        }

        public Dictionary<string, object> ExportSaveDictionary(int version)
        {
            var root = new Dictionary<string, object>();
            root["version"] = version;
            root["savedAtUtc"] = DateTime.UtcNow.ToString("o");
            root["rngState"] = (long)Rng.State;
            root["lastHour"] = _lastProcessedHour;
            root["lastDay"] = _lastProcessedDay;
            root["time"] = Time.ToDict();
            root["life"] = LifeCycle.ToDict();
            root["stats"] = Stats.ToDict();
            root["needs"] = Needs.ToDict();
            root["health"] = Health.ToDict();
            root["world"] = World.ToDict();
            root["inventory"] = Inventory.ToList();
            root["economy"] = Economy.ToDict();
            root["education"] = Education.ToDict();
            root["career"] = Career.ToDict();
            root["npcs"] = NPCs.ToList();
            root["npcMemories"] = NpcMemories.ToList();
            root["relationships"] = Relationships.ToList();
            root["npcPairBonds"] = Relationships.ExportPairBondsDict();
            root["events"] = Events.ToDict();
            root["consequences"] = Consequences.ToDict();
            root["tasks"] = Tasks.ToList();

            var journalList = new List<object>();
            for (int i = 0; i < Journal.Count; i++) journalList.Add(Journal[i]);
            root["journal"] = journalList;

            var decList = new List<object>();
            for (int i = 0; i < DecisionHistory.Count; i++) decList.Add(DecisionHistory[i]);
            root["decisions"] = decList;

            var msgList = new List<object>();
            for (int i = 0; i < SmartphoneMessages.Count; i++) msgList.Add(SmartphoneMessages[i]);
            root["messages"] = msgList;

            return root;
        }

        public void ReportTaskAction(TaskActionKind kind, int amount = 1)
        {
            if (Tasks == null) return;
            var done = Tasks.ReportAction(kind, amount);
            for (int i = 0; i < done.Count; i++)
            {
                LifeTaskEntry t = done[i];
                if (t.RewardCashINR > 0f) Economy.EarnMoney(t.RewardCashINR, "Task: " + t.Title);
                if (t.RewardReputation != 0f) Stats.ModifyReputation(t.RewardReputation);
                if (!string.IsNullOrEmpty(t.ConsequenceTag) && !DecisionHistory.Contains(t.ConsequenceTag))
                {
                    DecisionHistory.Add(t.ConsequenceTag);
                }
                AddJournal("Task Completed: " + t.Title);
                AddPhoneMessage("Life Goal", string.Format("Completed: {0}!", t.Title));
            }
        }

        public void ImportSaveDictionary(Dictionary<string, object> root)
        {
            if (root == null) return;
            Rng = new DeterministicRng((uint)JsonCodec.GetLong(root, "rngState", 2463534242L));
            _lastProcessedHour = JsonCodec.GetInt(root, "lastHour", -1);
            _lastProcessedDay = JsonCodec.GetInt(root, "lastDay", -1);
            _explicitSleepLock = false;
            IsPlayerSleeping = false;
            IsPlayerRunning = false;

            Time.LoadFromDict(JsonCodec.GetDict(root, "time"));
            LifeCycle.LoadFromDict(JsonCodec.GetDict(root, "life"));
            Stats.LoadFromDict(JsonCodec.GetDict(root, "stats"));
            Needs.LoadFromDict(JsonCodec.GetDict(root, "needs"));
            Health.LoadFromDict(JsonCodec.GetDict(root, "health"));
            World.LoadFromDict(JsonCodec.GetDict(root, "world"));
            Inventory.LoadFromList(JsonCodec.GetList(root, "inventory"));
            Economy.LoadFromDict(JsonCodec.GetDict(root, "economy"));
            Education.LoadFromDict(JsonCodec.GetDict(root, "education"));
            Career.LoadFromDict(JsonCodec.GetDict(root, "career"));
            NPCs.LoadFromList(JsonCodec.GetList(root, "npcs"));
            NpcMemories.LoadFromList(JsonCodec.GetList(root, "npcMemories"));
            Relationships.LoadFromList(JsonCodec.GetList(root, "relationships"));
            Relationships.LoadPairBondsDict(JsonCodec.GetDict(root, "npcPairBonds"));
            Events.LoadFromDict(JsonCodec.GetDict(root, "events"));
            Consequences.LoadFromDict(JsonCodec.GetDict(root, "consequences"));
            Tasks.LoadFromList(JsonCodec.GetList(root, "tasks"));
            Tasks.EnsureTasksForStage(LifeCycle.CurrentStage, LifeCycle.AgeYears, Career.CurrentCareer != CareerPath.None);

            Journal.Clear();
            var jList = JsonCodec.GetList(root, "journal");
            if (jList != null)
            {
                for (int i = 0; i < jList.Count; i++)
                {
                    if (jList[i] != null) Journal.Add(jList[i].ToString());
                }
            }

            DecisionHistory.Clear();
            var dList = JsonCodec.GetList(root, "decisions");
            if (dList != null)
            {
                for (int i = 0; i < dList.Count; i++)
                {
                    if (dList[i] != null) DecisionHistory.Add(dList[i].ToString());
                }
            }

            SmartphoneMessages.Clear();
            var mList = JsonCodec.GetList(root, "messages");
            if (mList != null)
            {
                for (int i = 0; i < mList.Count; i++)
                {
                    if (mList[i] != null) SmartphoneMessages.Add(mList[i].ToString());
                }
            }
        }
    }
}
