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

            Console.WriteLine(string.Format("Results: {0} passed, {1} failed", _passed, _failed));
            Environment.Exit(_failed == 0 ? 0 : 1);
        }
    }
}
