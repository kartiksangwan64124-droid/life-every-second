using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.Events;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;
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

        public List<string> Journal { get; private set; }
        public List<string> DecisionHistory { get; private set; }
        public bool IsPlayerSleeping { get; set; }
        public bool IsPlayerRunning { get; set; }

        private float _accumulator;
        private int _lastProcessedHour = -1;
        private int _lastProcessedDay = -1;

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
            NPCs = new NPCSystem(World, NpcMemories, Relationships, Rng);
            Events = new EventSystem();

            Journal = new List<string>();
            DecisionHistory = new List<string>();

            WireInternalCallbacks();
            AddJournal(startMode == StartingLifeMode.MvpAgeTen
                ? "New life begins at age 10 in Navjeevan City!"
                : "A new human life has been conceived in Navjeevan City.");
        }

        private void WireInternalCallbacks()
        {
            Time.OnHourChanged += HandleHourChanged;
            Time.OnDayChanged += HandleDayChanged;
            Time.OnYearChanged += HandleYearChanged;

            LifeCycle.OnBirthday += delegate(int newAge)
            {
                AddJournal(string.Format("Happy Birthday! You are now {0} years old.", newAge));
                Education.OnAcademicYearPassed(newAge);
                NPCs.OnNewYearPassed();

                // Pocket money increases slightly with age while dependent
                if (newAge >= 6 && newAge <= 18)
                {
                    float gift = 150f + newAge * 25f;
                    Economy.EarnMoney(gift, "Birthday blessing from family");
                }
            };

            LifeCycle.OnStageChanged += delegate(LifeStage prev, LifeStage next)
            {
                AddJournal("Life Stage Transition: " + LifeCycleSystem.GetStageDisplayName(next));
            };

            LifeCycle.OnDeath += delegate(string cause)
            {
                AddJournal("End of Life: " + cause);
                Time.SetSpeed(SimulationSpeed.Paused);
            };

            Health.OnIllnessContracted += delegate(IllnessType ill)
            {
                AddJournal("Health Alert: Contracted " + ill);
            };

            Health.OnIllnessRecovered += delegate(IllnessType ill)
            {
                AddJournal("Recovered from " + ill + ".");
            };
        }

        /// <summary>
        /// Real-time Unity Update feed — accumulates real deltaTime into fixed simulation steps.
        /// </summary>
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

        /// <summary>
        /// Direct deterministic simulation step (used both internally and by automated tests).
        /// </summary>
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

            Needs.TickNeeds(simMinutes, IsPlayerSleeping, IsPlayerRunning);
            Health.TickHealth(simMinutes, Needs, LifeCycle.AgeYears, Rng);
            NPCs.TickNPCs(simMinutes, Time.Current.Hour, Time.TotalSimDays, World.PlayerPosition, Config, Rng);

            if (Health.PhysicalHealth <= 0f)
            {
                LifeCycle.TriggerDeath("Critical physical health failure.");
            }
        }

        private bool _explicitSleepLock = false;

        private void HandleHourChanged(GameDateTime now)
        {
            if (_lastProcessedHour == now.Hour) return;
            _lastProcessedHour = now.Hour;

            if (!_explicitSleepLock && IsPlayerSleeping && Needs.Sleep >= 96f && now.Hour >= 6 && now.Hour <= 10)
            {
                IsPlayerSleeping = false;
                AddJournal("Woke up refreshed at " + now.FormatClock() + ".");
            }

            // Trigger occasional contextual events during waking hours
            if (!IsPlayerSleeping && now.Hour >= 8 && now.Hour <= 21)
            {
                Events.TryTriggerRandomEvent(
                    LifeCycle.AgeYears,
                    World.PlayerCurrentZone,
                    Health.PhysicalHealth,
                    Time.TotalSimDays,
                    Rng
                );
            }
        }

        private void HandleDayChanged(GameDateTime now)
        {
            if (_lastProcessedDay == Time.TotalSimDays) return;
            _lastProcessedDay = Time.TotalSimDays;

            LifeCycle.AdvanceOneDay(Config.DaysPerMonth, Config.MonthsPerYear, Health.PhysicalHealth);
            NpcMemories.DecayDailyMemories();

            // Weekly pocket money on Sundays for school/teenage life
            if (now.GetDayOfWeek(Config.DaysPerMonth, Config.MonthsPerYear) == GameDayOfWeek.Sunday &&
                LifeCycle.AgeYears >= 6 && LifeCycle.AgeYears <= 18)
            {
                float pocket = Economy.AdjustForInflation(50f + LifeCycle.AgeYears * 5f);
                Economy.EarnMoney(pocket, "Weekly Pocket Money");
            }

            // Monthly bills & interest on day 1 of every month
            if (now.Day == 1)
            {
                Economy.ProcessMonthlyFinances(LifeCycle.AgeYears);
            }
        }

        private void HandleYearChanged(int newYear)
        {
            Economy.ApplyAnnualInflation(Config.AnnualInflationRate);
            AddJournal(string.Format("Year {0} begins in Navjeevan City.", newYear));
        }

        public void ApplyPrenatalChoice(PrenatalPhaseInfo phase, PrenatalChoice choice)
        {
            if (choice != null)
            {
                Health.ModifyHealth(choice.HealthDelta);
                Stats.ModifyIntelligence(choice.IntelligenceDelta);
                Stats.ModifyEmotionalResilience(choice.EmotionalDelta);
                AddJournal(string.Format("{0}: {1}", phase.Title, choice.OutcomeSummary));
            }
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
                mental: def.MoodRestore
            );
            if (def.HealthRestore > 0f) Health.ModifyHealth(def.HealthRestore);
            AddJournal("Used " + def.Name + ".");
            return true;
        }

        public string SleepForHours(int hours)
        {
            _explicitSleepLock = true;
            IsPlayerSleeping = true;
            AdvanceSimMinutes(hours * 60);
            IsPlayerSleeping = false;
            _explicitSleepLock = false;
            return string.Format("Slept for {0} hours. Energy: {1:0}%", hours, Needs.Energy);
        }

        public string WashUpAtHome()
        {
            Needs.ApplyDeltas(hygiene: 55f, energy: 4f, mental: 5f);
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
                DecisionHistory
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
            if (Journal.Count > 60) Journal.RemoveAt(Journal.Count - 1);
            if (OnJournalEntryAdded != null) OnJournalEntryAdded(line);
        }

        public Dictionary<string, object> ExportSaveDictionary(int version)
        {
            var root = new Dictionary<string, object>();
            root["version"] = version;
            root["savedAtUtc"] = DateTime.UtcNow.ToString("o");
            root["rngState"] = (long)Rng.State;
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
            root["events"] = Events.ToDict();

            var journalList = new List<object>();
            for (int i = 0; i < Journal.Count; i++) journalList.Add(Journal[i]);
            root["journal"] = journalList;

            var decList = new List<object>();
            for (int i = 0; i < DecisionHistory.Count; i++) decList.Add(DecisionHistory[i]);
            root["decisions"] = decList;

            return root;
        }

        public void ImportSaveDictionary(Dictionary<string, object> root)
        {
            if (root == null) return;
            Rng = new DeterministicRng((uint)JsonCodec.GetLong(root, "rngState", 2463534242L));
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
            Events.LoadFromDict(JsonCodec.GetDict(root, "events"));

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
        }
    }
}
