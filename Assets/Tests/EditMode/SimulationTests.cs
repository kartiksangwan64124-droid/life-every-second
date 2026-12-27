using System;
using System.IO;
using NUnit.Framework;
using LifeEverySecond.Simulation;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.NPC.Dialogue;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.Save;
using LifeEverySecond.Simulation.Tasks;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Tests
{
    [TestFixture]
    public class SimulationTests
    {
        [Test]
        public void TimeSystem_AdvancesCalendarAndSeasonsCorrectly()
        {
            var cfg = SimulationConfig.CreateDefault();
            var time = new TimeSystem(cfg, new GameDateTime(2026, 1, 30, 23, 50));
            time.AdvanceBySimMinutes(20);
            Assert.AreEqual(2, time.Current.Month);
            Assert.AreEqual(1, time.Current.Day);
            Assert.AreEqual(0, time.Current.Hour);
            Assert.AreEqual(10, time.Current.Minute);
            Assert.AreEqual(Season.Winter, time.Current.GetSeason());
        }

        [Test]
        public void LifeCycle_FullProgressionFromConceptionThroughInfancyWithoutSkippingChildhood()
        {
            var sim = new SimulationManager("Aarav", GenderOption.Male, 42, StartingLifeMode.FromConception);
            Assert.AreEqual(LifeStage.Conception, sim.LifeCycle.CurrentStage);
            Assert.IsTrue(sim.LifeCycle.IsPrenatal);

            var phases = PrenatalTimelineData.CreateTimeline();
            for (int i = 0; i < phases.Count; i++)
            {
                sim.LifeCycle.AdvancePrenatalStage(phases[i].Stage);
                sim.ApplyPrenatalChoice(phases[i], phases[i].Choices[0]);
            }
            sim.LifeCycle.BeginInfancyAfterBirth();

            Assert.AreEqual(LifeStage.Infancy, sim.LifeCycle.CurrentStage);
            Assert.AreEqual(0, sim.LifeCycle.AgeYears);
            Assert.IsFalse(sim.LifeCycle.CanWalkWorld);

            sim.PerformStageActivity(StageActivityKind.BabyFeed);
            sim.PerformStageActivity(StageActivityKind.BabyTummyTimeMilestone);
            Assert.Greater(sim.LifeCycle.MotorDevelopment, 10f);

            sim.AdvanceEarlyStageMonths(36);
            Assert.AreEqual(LifeStage.EarlyChildhood, sim.LifeCycle.CurrentStage);
            Assert.IsTrue(sim.LifeCycle.CanWalkWorld);

            sim.PerformStageActivity(StageActivityKind.ToddlerLearnWords);
            sim.AdvanceEarlyStageMonths(36);
            Assert.AreEqual(LifeStage.SchoolAge, sim.LifeCycle.CurrentStage);
            Assert.IsTrue(sim.LifeCycle.CanAttendSchool);
            Assert.IsFalse(sim.LifeCycle.CanRomanceAdult);
        }

        [Test]
        public void NeedsAndHealth_DecayStressFitnessAndHospitalWork()
        {
            var sim = new SimulationManager("Diya", GenderOption.Female, 99, StartingLifeMode.MvpAgeTen);
            float startHunger = sim.Needs.Hunger;
            float startEnergy = sim.Needs.Energy;

            sim.AdvanceSimMinutes(240);
            Assert.Less(sim.Needs.Hunger, startHunger);
            Assert.Less(sim.Needs.Energy, startEnergy);

            sim.PerformStageActivity(StageActivityKind.FitnessExercise);
            Assert.Greater(sim.Needs.Fitness, 60f);

            sim.SleepForHours(6);
            Assert.Greater(sim.Needs.Sleep, 80f);

            sim.Health.ContractIllness(IllnessType.ViralFever, 1200);
            Assert.Less(sim.Health.MovementSpeedMultiplier, 1.0f);
            Assert.Less(sim.Health.WorkAttendanceEfficiency, 1.0f);
            sim.VisitHospitalForTreatment();
            Assert.AreEqual(IllnessType.None, sim.Health.CurrentIllness);
        }

        [Test]
        public void NPCMemoryRelationshipsAndDialogue_WorkWithGuardrails()
        {
            var sim = new SimulationManager("Aarav", GenderOption.Male, 777, StartingLifeMode.MvpAgeTen);
            Assert.GreaterOrEqual(sim.NPCs.AllNPCs.Count, 12);

            bool trivialSaved = sim.NpcMemories.RecordMemory("npc_kabir", MemoryEventType.FriendlyChat, "Walked past", 100, "01/04/2026", "Player", 0.05f, 0.10f, 0f);
            Assert.IsFalse(trivialSaved);

            var before = sim.Relationships.Get("npc_kabir").Trust;
            var outcome = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate());
            Assert.IsTrue(outcome.MemoryRecorded);
            Assert.Greater(sim.Relationships.Get("npc_kabir").Trust, before);
            Assert.GreaterOrEqual(sim.NpcMemories.CountByTier("npc_kabir", MemoryTier.LongTerm), 1);

            string msg;
            Assert.IsFalse(sim.Relationships.TryDevelopAdultRomance("npc_riya", sim.LifeCycle.AgeYears, 10, out msg));

            float trustAfterHelp = sim.Relationships.Get("npc_kabir").Trust;
            sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.Insult, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes + 10, sim.Time.Current.FormatDate());
            Assert.Less(sim.Relationships.Get("npc_kabir").Trust, trustAfterHelp);
            Assert.Greater(sim.Relationships.Get("npc_kabir").ConflictLevel, 0f);

            string recMsg;
            Assert.IsTrue(sim.Relationships.TryReconcile("npc_kabir", sim.Stats.Charisma, sim.Time.Current.FormatDate(), out recMsg));
        }

        [Test]
        public void OptionalExternalAIDialogue_ValidatesAndFallsBackSafely()
        {
            string badOut;
            Assert.IsFalse(DialogueResponseValidator.TryValidate("set_cash(999999)", out badOut));
            Assert.IsFalse(DialogueResponseValidator.TryValidate("{\"cmd\":\"hack\"}", out badOut));

            var router = new OptionalExternalAIDialogueProvider(req => "set_cash(99999)");
            router.Enabled = true;
            var npc = new SimulationManager("A", GenderOption.Male, 1, StartingLifeMode.MvpAgeTen).NPCs.GetById("npc_kabir");
            var resp = router.GenerateReply(new DialogueRequest
            {
                Npc = npc,
                Action = PlayerInteractionAction.FriendlyChat,
                PlayerAgeYears = 10,
                PlayerStage = LifeStage.SchoolAge,
                PlayerName = "Aarav"
            });
            Assert.AreEqual("RuleBased", resp.SourceProvider);
            Assert.IsNotEmpty(resp.ReplyText);
        }

        [Test]
        public void ConsequenceEngineAndEvents_ApplyDelayedAndImmediateEffects()
        {
            var sim = new SimulationManager("Aarav", GenderOption.Male, 1234, StartingLifeMode.MvpAgeTen);
            Assert.GreaterOrEqual(sim.Events.CatalogCount, 20);

            Assert.IsTrue(sim.Events.QueueEventById("evt_lost_wallet"));
            Assert.IsFalse(sim.Events.QueueEventById("evt_lost_wallet")); // Duplicate blocked
            Assert.IsTrue(sim.Events.ForceTriggerById("evt_lost_wallet", sim.Time.TotalSimDays));

            float repBefore = sim.Stats.Reputation;
            string result = sim.ResolveActiveEventChoice(0);
            Assert.IsNotEmpty(result);
            Assert.Greater(sim.Stats.Reputation, repBefore);
            Assert.IsTrue(sim.DecisionHistory.Contains("HonestCitizen"));
            Assert.Greater(sim.Consequences.GetInterviewModifier(CareerPath.Engineer, sim.DecisionHistory, sim.Stats.Reputation), 0f);
            Assert.Greater(sim.Consequences.PendingConsequences.Count, 0);
        }

        [Test]
        public void EconomyCareerHousingAndRetirement_WorkEndToEnd()
        {
            var sim = new SimulationManager("Priya", GenderOption.Female, 55, StartingLifeMode.MvpAgeTen);
            sim.Economy.EarnMoney(10000f, "Test grant");
            Assert.IsTrue(sim.Economy.DepositToBank(2000f));
            Assert.IsTrue(sim.Economy.WithdrawFromBank(500f));
            Assert.AreEqual(1500f, sim.Economy.BankSavingsINR, 0.1f);

            string msg;
            sim.LifeCycle.CompletePrenatalToSchoolAge(25);
            Assert.IsTrue(sim.Economy.SetHousingTier(HousingTier.AshokaApartmentRent, 25, sim.Config, out msg));
            Assert.AreEqual(HousingTier.AshokaApartmentRent, sim.Economy.CurrentHousing);

            sim.LifeCycle.CompletePrenatalToSchoolAge(62);
            Assert.IsTrue(sim.Career.Retire(62, sim.Economy, out msg));
            Assert.IsTrue(sim.Career.IsRetired);
            Assert.Greater(sim.Economy.MonthlyPensionINR, 0f);
        }

        [Test]
        public void SaveAndLoad_V2ChecksumAndBackupRecoveryWork()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new FileSaveStorage(tempDir);
                var saveSys = new SaveSystem(storage);

                var sim1 = new SimulationManager("KabirTest", GenderOption.Male, 555, StartingLifeMode.MvpAgeTen);
                sim1.Economy.EarnMoney(1200f, "Test Bonus");
                sim1.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.GiveGift, 10, sim1.Needs, 500, "01/04/2026");

                string err;
                Assert.IsTrue(saveSys.Save(sim1, "slot_1", out err), err);
                // Second save creates .bak
                sim1.Economy.EarnMoney(500f, "Second Bonus");
                Assert.IsTrue(saveSys.Save(sim1, "slot_1", out err), err);

                // Corrupt primary file; verify fallback to valid .bak
                File.WriteAllText(Path.Combine(tempDir, "slot_1.json"), "{ CORRUPT_JSON ");

                var sim2 = new SimulationManager("Temp", GenderOption.Female, 1, StartingLifeMode.FromConception);
                Assert.IsTrue(saveSys.Load(sim2, "slot_1", out err), err);
                Assert.AreEqual("KabirTest", sim2.Stats.FullName);
                Assert.Greater(sim2.NpcMemories.RecallMemories("npc_kabir", 5).Count, 0);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void Phase2_NPCAutonomousLifeEducationCareerMarriageAndSaveRoundTrip()
        {
            var sim = new SimulationManager("Aarav P2", GenderOption.Male, 2026, StartingLifeMode.MvpAgeTen);

            // Family links
            var father = sim.NPCs.GetById("npc_father");
            var mother = sim.NPCs.GetById("npc_mother");
            var sister = sim.NPCs.GetById("npc_sister");
            Assert.IsTrue(father.IsMarried && mother.IsMarried);
            Assert.IsTrue(father.ChildrenNpcIds.Contains("npc_sister"));
            Assert.AreEqual("npc_father", sister.ParentNpcId);

            // Education progression
            var kabir = sim.NPCs.GetById("npc_kabir");
            Assert.AreEqual(NPCEducationLevel.School, kabir.EducationLevel);
            kabir.AgeYears = 19;
            sim.NPCs.RunNpcAutonomousDailyLife(kabir, 2, sim.Rng);
            Assert.AreEqual(NPCEducationLevel.College, kabir.EducationLevel);
            kabir.AgeYears = 23;
            sim.NPCs.RunNpcAutonomousDailyLife(kabir, 3, sim.Rng);
            Assert.AreEqual(NPCEducationLevel.Graduated, kabir.EducationLevel);

            // Employment earnings & promotion
            var priya = sim.NPCs.GetById("npc_priya");
            float startWallet = priya.WalletINR;
            int startLevel = priya.CareerLevel;
            priya.SkillScore = 95f;
            for (int day = 10; day < 410; day++)
            {
                sim.NPCs.RunNpcAutonomousDailyLife(priya, day, sim.Rng);
            }
            Assert.Greater(priya.WalletINR, startWallet);
            Assert.Greater(priya.CareerLevel, startLevel);

            // Adult NPC-to-NPC romance, marriage & memory
            var rohan = sim.NPCs.GetById("npc_rohan");
            sim.Relationships.SetNpcPairBond("npc_priya", "npc_rohan", 80f);
            sim.NPCs.ExecuteNpcPairInteraction(priya, rohan, 101, sim.Rng);
            Assert.AreEqual("npc_rohan", priya.PartnerNpcId);
            sim.Relationships.SetNpcPairBond("npc_priya", "npc_rohan", 92f);
            bool married = false;
            for (int day = 102; day < 140 && !married; day++)
            {
                sim.NPCs.ExecuteNpcPairInteraction(priya, rohan, day, sim.Rng);
                married = priya.IsMarried && rohan.IsMarried;
            }
            Assert.IsTrue(married);
            Assert.Greater(sim.NpcMemories.RecallMemoriesInvolving("npc_priya", "Rohan", 5).Count, 0);

            // Reputation modifier
            var highRep = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, 12, sim.Needs, 100, "01/04/2026", "Hero", 50f, "", 95f);
            var lowRep = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, 12, sim.Needs, 105, "01/04/2026", "Rogue", 50f, "", 10f);
            Assert.Greater(highRep.TrustDelta, lowRep.TrustDelta);

            // Save/Load v2 persistence of Phase 2 NPC fields
            string tempDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondP2Edit_" + Guid.NewGuid().ToString("N"));
            try
            {
                var saveSys = new SaveSystem(new FileSaveStorage(tempDir));
                string err;
                Assert.IsTrue(saveSys.Save(sim, "p2_slot", out err), err);
                var loaded = new SimulationManager("Temp", GenderOption.Male, 1, StartingLifeMode.FromConception);
                Assert.IsTrue(saveSys.Load(loaded, "p2_slot", out err), err);
                Assert.AreEqual(NPCEducationLevel.Graduated, loaded.NPCs.GetById("npc_kabir").EducationLevel);
                Assert.IsTrue(loaded.NPCs.GetById("npc_priya").IsMarried);
                Assert.AreEqual(priya.CareerLevel, loaded.NPCs.GetById("npc_priya").CareerLevel);
                Assert.IsTrue(loaded.NPCs.GetById("npc_father").ChildrenNpcIds.Contains("npc_sister"));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void Phase3_GameSettingsData_ClampsPersistsAndRecoversFromCorruption()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondCfgEdit_" + Guid.NewGuid().ToString("N"));
            try
            {
                string path = Path.Combine(tempDir, "settings.json");
                var s = new GameSettingsData
                {
                    QualityLevel = 99,
                    ResolutionWidth = 1920,
                    ResolutionHeight = 1080,
                    Fullscreen = false,
                    VSync = false,
                    AntiAliasing = 3,
                    RenderScale = 0.8f,
                    MasterVolume = 1.4f,
                    AmbientVolume = -0.2f
                };
                string err;
                Assert.IsTrue(GameSettingsData.SaveToFile(s, path, out err), err);
                var loaded = GameSettingsData.LoadFromFile(path);
                Assert.AreEqual(3, loaded.QualityLevel);
                Assert.AreEqual(1920, loaded.ResolutionWidth);
                Assert.AreEqual(1080, loaded.ResolutionHeight);
                Assert.IsFalse(loaded.Fullscreen);
                Assert.IsFalse(loaded.VSync);
                Assert.AreEqual(2, loaded.AntiAliasing);
                Assert.AreEqual(1.0f, loaded.MasterVolume, 0.01f);
                Assert.AreEqual(0.0f, loaded.AmbientVolume, 0.01f);

                File.WriteAllText(path, "{ INVALID");
                var fallback = GameSettingsData.LoadFromFile(path);
                Assert.AreEqual(1, fallback.QualityLevel);
                Assert.AreEqual(1280, fallback.ResolutionWidth);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void Overhaul_LifeTaskSystem_GeneratesProgressesRewardsAndPersists()
        {
            var sim = new SimulationManager("TaskHero", GenderOption.Female, 3030, StartingLifeMode.FromConception);
            sim.LifeCycle.BeginInfancyAfterBirth();
            Assert.AreEqual(LifeStage.Infancy, sim.LifeCycle.CurrentStage);
            Assert.GreaterOrEqual(sim.Tasks.ActiveCount, 1);

            sim.ReportTaskAction(TaskActionKind.BabyCare, 2);
            Assert.IsTrue(sim.DecisionHistory.Contains("HealthyInfancy"));

            sim.LifeCycle.CompletePrenatalToSchoolAge(10);
            sim.Tasks.EnsureTasksForStage(LifeStage.SchoolAge, 10, false);
            float cashBefore = sim.Economy.CashINR;
            sim.ReportTaskAction(TaskActionKind.AttendClass, 2);
            Assert.Greater(sim.Economy.CashINR, cashBefore);

            string tempDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondTaskEdit_" + Guid.NewGuid().ToString("N"));
            try
            {
                var saveSys = new SaveSystem(new FileSaveStorage(tempDir));
                string err;
                Assert.IsTrue(saveSys.Save(sim, "task_slot", out err), err);
                var loaded = new SimulationManager("Temp", GenderOption.Male, 1, StartingLifeMode.FromConception);
                Assert.IsTrue(saveSys.Load(loaded, "task_slot", out err), err);
                Assert.AreEqual(sim.Tasks.Tasks.Count, loaded.Tasks.Tasks.Count);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
        [Test]
        public void PhaseC_NPCContextualChoicesAndProactiveGreetings_ReactToState()
        {
            var sim = new SimulationManager("Aarav C", GenderOption.Male, 4040, StartingLifeMode.MvpAgeTen);
            var kabir = sim.NPCs.GetById("npc_kabir");
            kabir.Stress = 70f;
            var choices = sim.NPCs.GetContextualDialogueChoices("npc_kabir", 10);
            Assert.IsTrue(choices.Exists(c => c.Action == PlayerInteractionAction.SupportInCrisis));

            string momGreeting = sim.NPCs.BuildProactiveGreeting("npc_mother", "Aarav");
            StringAssert.Contains("eaten properly", momGreeting);

            sim.Relationships.Get("npc_kabir").ConflictLevel = 40f;
            string conflictGreeting = sim.NPCs.BuildProactiveGreeting("npc_kabir", "Aarav");
            StringAssert.Contains("last time", conflictGreeting);
            var conflictChoices = sim.NPCs.GetContextualDialogueChoices("npc_kabir", 10);
            Assert.IsTrue(conflictChoices.Exists(c => c.Action == PlayerInteractionAction.Reconcile));
        }
    }
}
