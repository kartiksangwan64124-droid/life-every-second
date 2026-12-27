using System;
using System.IO;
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

namespace LifeEverySecond.StandaloneTests
{
    internal static class Program
    {
        private static int _passed = 0;
        private static int _failed = 0;

        private static void AssertTrue(bool cond, string label)
        {
            if (cond)
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.WriteLine("FAIL: " + label);
            }
        }

        private static void Main()
        {
            Console.WriteLine("=== LIFE: EVERY SECOND — Comprehensive Standalone Simulation Tests ===");

            // 1. Time & Seasons
            var cfg = SimulationConfig.CreateDefault();
            var time = new TimeSystem(cfg, new GameDateTime(2026, 6, 30, 23, 50));
            time.AdvanceBySimMinutes(20);
            AssertTrue(time.Current.Month == 7 && time.Current.Day == 1 && time.Current.GetSeason() == Season.Monsoon, "TimeSystem rollover to Monsoon");

            // 2. Full Prenatal -> Infancy (0-2) -> Early Childhood (3-5) -> School Age (6-12)
            var sim = new SimulationManager("Aarav Sharma", GenderOption.Male, 2026, StartingLifeMode.FromConception);
            AssertTrue(sim.LifeCycle.CurrentStage == LifeStage.Conception && sim.LifeCycle.IsPrenatal, "Starts at Conception");
            var timeline = PrenatalTimelineData.CreateTimeline();
            for (int i = 0; i < timeline.Count; i++)
            {
                sim.LifeCycle.AdvancePrenatalStage(timeline[i].Stage);
                sim.ApplyPrenatalChoice(timeline[i], timeline[i].Choices[0]);
            }
            sim.LifeCycle.BeginInfancyAfterBirth();
            AssertTrue(sim.LifeCycle.CurrentStage == LifeStage.Infancy && sim.LifeCycle.AgeYears == 0, "Birth enters Infancy (age 0), never skips childhood");
            AssertTrue(!sim.LifeCycle.CanWalkWorld, "Infant cannot walk open world yet");

            sim.PerformStageActivity(StageActivityKind.BabyFeed);
            sim.PerformStageActivity(StageActivityKind.BabySootheAndBond);
            sim.PerformStageActivity(StageActivityKind.BabyTummyTimeMilestone);
            AssertTrue(sim.LifeCycle.MotorDevelopment > 15f && sim.LifeCycle.SocialAttachment > 30f, "Baby activities advance development");

            sim.AdvanceEarlyStageMonths(36);
            AssertTrue(sim.LifeCycle.CurrentStage == LifeStage.EarlyChildhood && sim.LifeCycle.CanWalkWorld, "Advances to Early Childhood (age 3)");
            sim.PerformStageActivity(StageActivityKind.ToddlerLearnWords);
            AssertTrue(sim.LifeCycle.SpeechDevelopment > 15f, "Toddler learns words");

            sim.AdvanceEarlyStageMonths(36);
            AssertTrue(sim.LifeCycle.CurrentStage == LifeStage.SchoolAge && sim.LifeCycle.CanAttendSchool, "Advances naturally to School Age (age 6)");

            // 3. Needs (including Stress & Fitness) & Health
            float hungerBefore = sim.Needs.Hunger;
            sim.AdvanceSimMinutes(300);
            AssertTrue(sim.Needs.Hunger < hungerBefore, "Hunger decays over time");
            sim.PerformStageActivity(StageActivityKind.FitnessExercise);
            AssertTrue(sim.Needs.Fitness >= 60f, "Fitness exercise improves fitness");
            sim.SleepForHours(7);
            AssertTrue(sim.Needs.Sleep >= 85f, "Sleep restores energy & sleep need");
            sim.Health.ContractIllness(IllnessType.ViralFever, 1200);
            AssertTrue(sim.Health.MovementSpeedMultiplier < 1.0f && sim.Health.WorkAttendanceEfficiency < 1.0f, "Illness slows movement and work");
            sim.VisitHospitalForTreatment();
            AssertTrue(sim.Health.CurrentIllness == IllnessType.None, "Hospital cures illness");

            // 4. 12+ NPCs, Extended Personality, Short/Long-Term Memory, Relationships, Reconciliation, Dialogue Validation
            AssertTrue(sim.NPCs.AllNPCs.Count >= 12, "At least 12 Navjeevan City NPCs exist");
            AssertTrue(sim.NPCs.GetById("npc_kabir").Personality.Extraversion > 0.7f, "Extended personality traits populated");
            bool trivial = sim.NpcMemories.RecordMemory("npc_kabir", MemoryEventType.FriendlyChat, "Trivial blink", 10, "01/04/2026", "Player", 0.01f, 0.1f, 0f);
            AssertTrue(!trivial, "Importance threshold filters out trivial memories");

            float kabirTrustBefore = sim.Relationships.Get("npc_kabir").Trust;
            var chatRes = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate(), sim.Stats.FullName);
            AssertTrue(chatRes.MemoryRecorded && sim.Relationships.Get("npc_kabir").Trust > kabirTrustBefore, "Helping NPC creates memory & increases trust");
            AssertTrue(sim.NpcMemories.CountByTier("npc_kabir", MemoryTier.LongTerm) >= 1, "High-importance memory stored in LongTerm tier");

            string romanceMsg;
            AssertTrue(!sim.Relationships.TryDevelopAdultRomance("npc_riya", sim.LifeCycle.AgeYears, 10, out romanceMsg), "Age guardrail blocks adult romance at age 6");

            var recallOutcome = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.AskAboutMemories, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes + 5, sim.Time.Current.FormatDate(), sim.Stats.FullName);
            AssertTrue(!string.IsNullOrEmpty(recallOutcome.NpcReply) && recallOutcome.NpcReply.Contains("helped"), "NPC recalls stored memory in dialogue");

            sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.Insult, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes + 10, sim.Time.Current.FormatDate(), sim.Stats.FullName);
            float conflictAfterInsult = sim.Relationships.Get("npc_kabir").ConflictLevel;
            AssertTrue(conflictAfterInsult > 0f, "Insult raises relationship conflict level");
            sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.Reconcile, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes + 20, sim.Time.Current.FormatDate(), sim.Stats.FullName, sim.Stats.Charisma);
            AssertTrue(sim.Relationships.Get("npc_kabir").ConflictLevel < conflictAfterInsult, "Reconciliation reduces conflict");

            string sanitized;
            AssertTrue(!DialogueResponseValidator.TryValidate("set_cash(999999)", out sanitized), "Dialogue validator blocks state-mutation injection");
            var aiRouter = new OptionalExternalAIDialogueProvider(req => "set_health(0)");
            aiRouter.Enabled = true;
            var fallbackResp = aiRouter.GenerateReply(new DialogueRequest { Npc = sim.NPCs.GetById("npc_kabir"), Action = PlayerInteractionAction.FriendlyChat, PlayerAgeYears = 10, PlayerStage = LifeStage.SchoolAge, PlayerName = "Aarav" });
            AssertTrue(fallbackResp.SourceProvider == "RuleBased", "Invalid AI reply falls back cleanly to RuleBased");

            // 5. Education, Career, Interview, Housing, Marriage, Children, Retirement
            var eduSim = new SimulationManager("PriyaTest", GenderOption.Female, 444, StartingLifeMode.MvpAgeTen);
            eduSim.Education.AttendClass(eduSim.Stats.Intelligence, eduSim.Needs.GetProductivityMultiplier());
            eduSim.Education.DoHomework(eduSim.Stats.Discipline, eduSim.Needs.GetProductivityMultiplier());
            float exam = eduSim.Education.TakeExam(eduSim.Stats.Intelligence, eduSim.Rng, eduSim.Needs.GetProductivityMultiplier());
            AssertTrue(exam > 0f, "School exam produces valid grade");

            eduSim.Economy.EarnMoney(20000f, "Scholarship fund");
            AssertTrue(eduSim.Economy.DepositToBank(5000f) && eduSim.Economy.WithdrawFromBank(1000f), "Bank deposit and withdraw work");
            AssertTrue(eduSim.Economy.BankSavingsINR == 4000f, "Bank savings balance exact");

            for (int d = 0; d < 12 * 360; d++)
            {
                eduSim.Needs.ApplyDeltas(hunger: 55f, thirst: 65f, hygiene: 40f, social: 25f, stress: -20f);
                eduSim.AdvanceSimMinutes(8 * 60);
                eduSim.Needs.ApplyDeltas(hunger: 55f, thirst: 65f, hygiene: 40f, social: 25f, stress: -20f);
                eduSim.AdvanceSimMinutes(8 * 60);
                eduSim.SleepForHours(8);
                if (eduSim.Health.PhysicalHealth < 70f || eduSim.Health.CurrentIllness != IllnessType.None)
                    eduSim.VisitHospitalForTreatment();
                if (eduSim.Events.ActiveEvent != null)
                    eduSim.ResolveActiveEventChoice(0);
            }
            AssertTrue(eduSim.LifeCycle.IsAlive && eduSim.LifeCycle.AgeYears >= 22 && eduSim.LifeCycle.CanWorkJob, "Auto-aged cleanly to 22+ adulthood");

            string housingMsg;
            eduSim.Economy.EarnMoney(10000f, "Housing savings");
            AssertTrue(eduSim.Economy.SetHousingTier(HousingTier.AshokaApartmentRent, eduSim.LifeCycle.AgeYears, eduSim.Config, out housingMsg), "Adult can rent Ashoka Apartment");

            eduSim.Education.TrainSkill("Coding", 60f);
            string jobMsg;
            bool hired = eduSim.Career.TakeJob(CareerPath.Engineer, eduSim.LifeCycle.AgeYears, eduSim.Education, eduSim.Stats.Reputation, eduSim.Economy, out jobMsg);
            AssertTrue(hired && eduSim.Career.CurrentCareer == CareerPath.Engineer, "Adult unlocks Engineer career with skills");
            float cashBeforeShift = eduSim.Economy.CashINR;
            eduSim.Career.WorkShift(eduSim.Economy, eduSim.Education, eduSim.Needs, eduSim.Health);
            AssertTrue(eduSim.Economy.CashINR > cashBeforeShift, "Working shift pays INR salary");

            // Marriage & Child
            var partner = eduSim.NPCs.GetById("npc_rohan");
            eduSim.Relationships.ApplyInteractionDelta("npc_rohan", 60f, 60f, 40f, 50f, "Bonded", 22, partner.AgeYears);
            string rMsg, mMsg, cMsg;
            AssertTrue(eduSim.Relationships.TryDevelopAdultRomance("npc_rohan", eduSim.LifeCycle.AgeYears, partner.AgeYears, out rMsg), "Adult romance allowed 18+");
            AssertTrue(eduSim.TryGetMarriedTo("npc_rohan", out mMsg), "Adult marriage works when trust/affection high");
            AssertTrue(eduSim.TryHaveChild("Aarohi Test", out cMsg), "Married couple can welcome a child NPC");

            // Quit & Retirement
            string qMsg, retMsg;
            AssertTrue(eduSim.Career.QuitJob(out qMsg) && eduSim.Career.CurrentCareer == CareerPath.None, "Can quit job cleanly");
            eduSim.LifeCycle.CompletePrenatalToSchoolAge(62);
            AssertTrue(eduSim.Career.Retire(62, eduSim.Economy, out retMsg) && eduSim.Economy.MonthlyPensionINR > 0f, "Retirement activates monthly pension");

            // 6. Events (20+), Queue deduplication, Weather, Consequence Engine
            AssertTrue(sim.Events.CatalogCount >= 20, "Catalog has 20+ data-driven events");
            AssertTrue(sim.Events.QueueEventById("evt_lost_wallet"), "Event queue accepts valid event");
            AssertTrue(!sim.Events.QueueEventById("evt_lost_wallet"), "Event queue prevents duplicates");
            AssertTrue(sim.Events.ForceTriggerById("evt_lost_wallet", sim.Time.TotalSimDays), "Can force trigger event");
            float repBefore = sim.Stats.Reputation;
            sim.ResolveActiveEventChoice(0);
            AssertTrue(sim.Stats.Reputation > repBefore && sim.DecisionHistory.Contains("HonestCitizen"), "Event choice updates reputation and long-term tag");
            AssertTrue(sim.Consequences.PendingConsequences.Count > 0, "Long-term consequence scheduled from decision");
            AssertTrue(sim.Consequences.GetInterviewModifier(CareerPath.Engineer, sim.DecisionHistory, sim.Stats.Reputation) > 0f, "HonestCitizen boosts interview modifier");

            sim.World.UpdateDailyWeather(Season.Monsoon, sim.Rng);
            string vehMsg;
            sim.Economy.EarnMoney(5000f, "Vehicle fund");
            AssertTrue(sim.BuyVehicle(VehicleType.Bicycle, out vehMsg) && sim.World.GetVehicleSpeedMultiplier() > 1.2f, "Bicycle purchase boosts travel speed");

            // 7. Save/Load v2 Checksum + Corruption Fallback to .bak + Invalid Input Handling
            string saveDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondRunner_" + Guid.NewGuid().ToString("N"));
            try
            {
                var saveSys = new SaveSystem(new FileSaveStorage(saveDir));
                string err;
                AssertTrue(saveSys.Save(sim, "slot_alpha", out err), "Save v2 slot succeeds: " + err);
                sim.Economy.EarnMoney(250f, "Pre-backup change");
                AssertTrue(saveSys.Save(sim, "slot_alpha", out err), "Second save creates .bak");

                // Corrupt primary JSON and ensure automatic .bak recovery
                File.WriteAllText(Path.Combine(saveDir, "slot_alpha.json"), "{ CORRUPTED_DATA");
                var loaded = new SimulationManager("Blank", GenderOption.Male, 1, StartingLifeMode.FromConception);
                AssertTrue(saveSys.Load(loaded, "slot_alpha", out err), "Load recovers cleanly from .bak on corrupted primary");
                AssertTrue(loaded.Stats.FullName == "Aarav Sharma", "Recovered player name matches");
                AssertTrue(loaded.NpcMemories.RecallMemories("npc_kabir", 5).Count > 0, "Recovered NPC memories match");
                AssertTrue(saveSys.GetAllSlotsMetadata().Count == 1 && saveSys.GetAllSlotsMetadata()[0].UsedBackupRecovery, "Metadata flags backup recovery");

                // Missing slot error handling
                AssertTrue(!saveSys.Load(loaded, "nonexistent_slot", out err), "Missing save slot fails safely");
                // Invalid event choice index handled safely
                sim.Events.ForceTriggerById("evt_lost_wallet", sim.Time.TotalSimDays + 50);
                AssertTrue(!string.IsNullOrEmpty(sim.ResolveActiveEventChoice(999)), "Invalid event choice index safely clamps");
            }
            finally
            {
                if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true);
            }

            // 8. Phase 2: Advanced Autonomous NPC Intelligence
            var p2Sim = new SimulationManager("Aarav P2", GenderOption.Male, 2026, StartingLifeMode.MvpAgeTen);

            // 8a. Family relationships wired in initial roster
            var father = p2Sim.NPCs.GetById("npc_father");
            var mother = p2Sim.NPCs.GetById("npc_mother");
            var sister = p2Sim.NPCs.GetById("npc_sister");
            AssertTrue(father.IsMarried && mother.IsMarried && father.PartnerNpcId == "npc_mother" && mother.PartnerNpcId == "npc_father", "Initial married parents wired");
            AssertTrue(father.ChildrenNpcIds.Contains("npc_sister") && mother.ChildrenNpcIds.Contains("npc_sister") && sister.ParentNpcId == "npc_father", "Initial parent-child links wired");

            // 8b. Independent daily routine, education progression (School -> College -> Graduated)
            var kabir = p2Sim.NPCs.GetById("npc_kabir");
            AssertTrue(kabir.EducationLevel == NPCEducationLevel.School, "NPC Kabir starts in School");
            float kabirSkillStart = kabir.SkillScore;
            p2Sim.NPCs.RunNpcAutonomousDailyLife(kabir, 1, p2Sim.Rng);
            AssertTrue(kabir.SkillScore > kabirSkillStart, "Daily routine grows NPC school skill");

            kabir.AgeYears = 19;
            p2Sim.NPCs.RunNpcAutonomousDailyLife(kabir, 2, p2Sim.Rng);
            AssertTrue(kabir.EducationLevel == NPCEducationLevel.College, "NPC advances from School to College at 19");

            kabir.AgeYears = 23;
            p2Sim.NPCs.RunNpcAutonomousDailyLife(kabir, 3, p2Sim.Rng);
            AssertTrue(kabir.EducationLevel == NPCEducationLevel.Graduated, "NPC graduates from College at 23");
            AssertTrue(p2Sim.NpcMemories.RecallMemoriesInvolving("npc_kabir", "graduated", 3).Count > 0, "Graduation recorded in NPC memory");

            // 8c. Employment earnings, promotion & retirement
            var priya = p2Sim.NPCs.GetById("npc_priya");
            float priyaWalletStart = priya.WalletINR;
            int priyaLevelStart = priya.CareerLevel;
            priya.SkillScore = 95f;
            for (int day = 10; day < 410; day++)
            {
                p2Sim.NPCs.RunNpcAutonomousDailyLife(priya, day, p2Sim.Rng);
            }
            AssertTrue(priya.WalletINR > priyaWalletStart, "Employed NPC earns daily salary");
            AssertTrue(priya.CareerLevel > priyaLevelStart, "Skilled employed NPC earns promotion");

            var harish = p2Sim.NPCs.GetById("npc_harish");
            harish.AgeYears = 66;
            harish.IsEmployed = true;
            p2Sim.NPCs.RunNpcAutonomousDailyLife(harish, 500, p2Sim.Rng);
            AssertTrue(!harish.IsEmployed && harish.CareerTitle == "Retired Elder", "NPC retires gracefully at 65+");

            // 8d. NPC-to-NPC friendship, conflict, reconciliation & adult marriage
            var rohan = p2Sim.NPCs.GetById("npc_rohan");
            float bondBefore = p2Sim.Relationships.GetNpcPairBond("npc_priya", "npc_rohan");
            p2Sim.Relationships.SetNpcPairBond("npc_priya", "npc_rohan", 60f);
            p2Sim.NPCs.ExecuteNpcPairInteraction(priya, rohan, 100, p2Sim.Rng);
            AssertTrue(p2Sim.Relationships.GetNpcPairBond("npc_priya", "npc_rohan") > 60f, "NPC pair interaction builds friendship bond");

            // Force high bond for romance & marriage check (both 18+/21+, non-family)
            p2Sim.Relationships.SetNpcPairBond("npc_priya", "npc_rohan", 80f);
            p2Sim.NPCs.ExecuteNpcPairInteraction(priya, rohan, 101, p2Sim.Rng);
            AssertTrue(priya.PartnerNpcId == "npc_rohan" && rohan.PartnerNpcId == "npc_priya", "Adult non-family NPCs form romantic partnership");
            p2Sim.Relationships.SetNpcPairBond("npc_priya", "npc_rohan", 92f);
            bool npcMarried = false;
            for (int day = 102; day < 140 && !npcMarried; day++)
            {
                p2Sim.NPCs.ExecuteNpcPairInteraction(priya, rohan, day, p2Sim.Rng);
                npcMarried = priya.IsMarried && rohan.IsMarried;
            }
            AssertTrue(npcMarried, "Adult partnered NPCs marry autonomously when bond high");

            // Persistent NPC-to-NPC memory retrieval
            AssertTrue(p2Sim.NpcMemories.RecallMemoriesInvolving("npc_priya", "Rohan", 5).Count > 0, "NPC remembers interactions involving another NPC");

            // 8e. Player reputation modifies NPC interaction deltas
            var highRepSim = new SimulationManager("Hero", GenderOption.Male, 888, StartingLifeMode.MvpAgeTen);
            var lowRepSim = new SimulationManager("Rogue", GenderOption.Male, 888, StartingLifeMode.MvpAgeTen);
            var highRes = highRepSim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, 12, highRepSim.Needs, 100, "01/04/2026", "Hero", 50f, "", 95f);
            var lowRes = lowRepSim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, 12, lowRepSim.Needs, 100, "01/04/2026", "Rogue", 50f, "", 10f);
            AssertTrue(highRes.TrustDelta > lowRes.TrustDelta, "High player reputation yields stronger trust gains");

            // 8f. Save/Load v2 preserves Phase 2 NPC fields
            string p2Dir = Path.Combine(Path.GetTempPath(), "LifeEverySecondP2_" + Guid.NewGuid().ToString("N"));
            try
            {
                var p2Save = new SaveSystem(new FileSaveStorage(p2Dir));
                string err;
                AssertTrue(p2Save.Save(p2Sim, "phase2_slot", out err), "Phase 2 save succeeds: " + err);
                var p2Loaded = new SimulationManager("Blank", GenderOption.Male, 1, StartingLifeMode.FromConception);
                AssertTrue(p2Save.Load(p2Loaded, "phase2_slot", out err), "Phase 2 load succeeds: " + err);

                var lPriya = p2Loaded.NPCs.GetById("npc_priya");
                var lFather = p2Loaded.NPCs.GetById("npc_father");
                var lKabir = p2Loaded.NPCs.GetById("npc_kabir");
                AssertTrue(lKabir.EducationLevel == NPCEducationLevel.Graduated, "Save/Load preserves NPC EducationLevel");
                AssertTrue(lPriya.IsMarried && lPriya.PartnerNpcId == "npc_rohan", "Save/Load preserves NPC marriage & partner");
                AssertTrue(lPriya.CareerLevel == priya.CareerLevel && lPriya.MonthlySalaryINR == priya.MonthlySalaryINR, "Save/Load preserves NPC career level & salary");
                AssertTrue(lFather.ChildrenNpcIds.Contains("npc_sister"), "Save/Load preserves NPC parent-child links");
            }
            finally
            {
                if (Directory.Exists(p2Dir)) Directory.Delete(p2Dir, true);
            }

            // 9. Phase 3: Persistent Graphics, Display & Audio Settings
            string cfgDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondCfg_" + Guid.NewGuid().ToString("N"));
            try
            {
                string cfgPath = Path.Combine(cfgDir, "settings.json");
                var settings = new GameSettingsData
                {
                    QualityLevel = 99,
                    ResolutionWidth = 1920,
                    ResolutionHeight = 1080,
                    Fullscreen = false,
                    VSync = false,
                    ShadowQuality = 2,
                    AntiAliasing = 3, // invalid, should snap to 2
                    RenderScale = 0.85f,
                    MasterVolume = 1.5f, // should clamp to 1.0
                    MusicVolume = 0.35f,
                    SfxVolume = 0.70f,
                    AmbientVolume = -0.5f // should clamp to 0.0
                };
                string cfgErr;
                AssertTrue(GameSettingsData.SaveToFile(settings, cfgPath, out cfgErr), "Settings save succeeds: " + cfgErr);
                var loadedCfg = GameSettingsData.LoadFromFile(cfgPath);
                AssertTrue(loadedCfg.QualityLevel == 3, "Settings clamps QualityLevel to max 3");
                AssertTrue(loadedCfg.ResolutionWidth == 1920 && loadedCfg.ResolutionHeight == 1080 && !loadedCfg.Fullscreen && !loadedCfg.VSync, "Settings persists resolution, fullscreen, VSync");
                AssertTrue(loadedCfg.AntiAliasing == 2 && loadedCfg.RenderScale >= 0.84f && loadedCfg.RenderScale <= 0.86f, "Settings sanitizes AA and persists RenderScale");
                AssertTrue(loadedCfg.MasterVolume == 1.0f && loadedCfg.AmbientVolume == 0.0f && loadedCfg.MusicVolume > 0.34f, "Settings clamps and persists audio volumes");

                // Corrupted settings file falls back safely to defaults
                File.WriteAllText(cfgPath, "{ BROKEN_SETTINGS ");
                var fallbackCfg = GameSettingsData.LoadFromFile(cfgPath);
                AssertTrue(fallbackCfg.QualityLevel == 1 && fallbackCfg.ResolutionWidth == 1280, "Corrupted settings file safely restores defaults");
            }
            finally
            {
                if (Directory.Exists(cfgDir)) Directory.Delete(cfgDir, true);
            }

            // 10. Overhaul Phase A/B: Hospital Birth Infancy Tasks & Persistent LifeTaskSystem
            var taskSim = new SimulationManager("TaskHero", GenderOption.Female, 3030, StartingLifeMode.FromConception);
            var tl = PrenatalTimelineData.CreateTimeline();
            for (int i = 0; i < tl.Count; i++)
            {
                taskSim.LifeCycle.AdvancePrenatalStage(tl[i].Stage);
                taskSim.ApplyPrenatalChoice(tl[i], tl[i].Choices[0]);
            }
            taskSim.LifeCycle.BeginInfancyAfterBirth();
            AssertTrue(taskSim.LifeCycle.CurrentStage == LifeStage.Infancy && taskSim.Tasks.ActiveCount >= 1, "Hospital birth enters Infancy and generates active task");
            taskSim.ReportTaskAction(TaskActionKind.BabyCare, 2);
            AssertTrue(taskSim.DecisionHistory.Contains("HealthyInfancy"), "Completing BabyCare task awards HealthyInfancy tag");

            taskSim.LifeCycle.CompletePrenatalToSchoolAge(10);
            taskSim.Tasks.EnsureTasksForStage(LifeStage.SchoolAge, 10, false);
            float cashPreTask = taskSim.Economy.CashINR;
            float repPreTask = taskSim.Stats.Reputation;
            taskSim.ReportTaskAction(TaskActionKind.AttendClass, 2);
            AssertTrue(taskSim.Economy.CashINR > cashPreTask && taskSim.Stats.Reputation > repPreTask, "Completing school task awards INR and reputation");

            // Save/Load preserves completed & active tasks
            string tDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondTask_" + Guid.NewGuid().ToString("N"));
            try
            {
                var tSave = new SaveSystem(new FileSaveStorage(tDir));
                string tErr;
                AssertTrue(tSave.Save(taskSim, "task_slot", out tErr), "Task save succeeds: " + tErr);
                var tLoaded = new SimulationManager("Blank", GenderOption.Male, 1, StartingLifeMode.FromConception);
                AssertTrue(tSave.Load(tLoaded, "task_slot", out tErr), "Task load succeeds: " + tErr);
                AssertTrue(tLoaded.Tasks.Tasks.Count == taskSim.Tasks.Tasks.Count, "Save/Load preserves task list count");
            }
            finally
            {
                if (Directory.Exists(tDir)) Directory.Delete(tDir, true);
            }

            // 11. Phase C: Contextual Dialogue Choices & Proactive NPC Greetings
            var npcSim = new SimulationManager("Aarav C", GenderOption.Male, 4040, StartingLifeMode.MvpAgeTen);
            var kabirNpc = npcSim.NPCs.GetById("npc_kabir");
            kabirNpc.Stress = 70f;
            var choices = npcSim.NPCs.GetContextualDialogueChoices("npc_kabir", 10);
            bool hasSupportChoice = false;
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].Action == PlayerInteractionAction.SupportInCrisis) hasSupportChoice = true;
            }
            AssertTrue(hasSupportChoice, "Stressed NPC unlocks SupportInCrisis contextual dialogue choice");
            string motherGreeting = npcSim.NPCs.BuildProactiveGreeting("npc_mother", "Aarav");
            AssertTrue(motherGreeting.Contains("eaten properly"), "Family NPC gives warm family proactive greeting");
            npcSim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.Insult, 10, npcSim.Needs, 500, "01/04/2026", "Aarav");
            npcSim.Relationships.Get("npc_kabir").ConflictLevel = 40f;
            string conflictGreeting = npcSim.NPCs.BuildProactiveGreeting("npc_kabir", "Aarav");
            AssertTrue(conflictGreeting.Contains("last time"), "High-conflict NPC references conflict in greeting");
            var choicesConflict = npcSim.NPCs.GetContextualDialogueChoices("npc_kabir", 10);
            bool hasReconcile = false;
            for (int i = 0; i < choicesConflict.Count; i++)
            {
                if (choicesConflict[i].Action == PlayerInteractionAction.Reconcile) hasReconcile = true;
            }
            AssertTrue(hasReconcile, "High-conflict NPC unlocks Reconcile dialogue choice");

            Console.WriteLine(string.Format("Results: {0} passed, {1} failed", _passed, _failed));
            Environment.Exit(_failed == 0 ? 0 : 1);
        }
    }
}
