using System;
using System.IO;
using LifeEverySecond.Simulation;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.Save;
using LifeEverySecond.Simulation.Time;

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
            Console.WriteLine("=== LIFE: EVERY SECOND — Standalone Simulation Verification ===");

            // 1. Time & Seasons
            var cfg = SimulationConfig.CreateDefault();
            var time = new TimeSystem(cfg, new GameDateTime(2026, 6, 30, 23, 50));
            time.AdvanceBySimMinutes(20);
            AssertTrue(time.Current.Month == 7 && time.Current.Day == 1 && time.Current.GetSeason() == Season.Monsoon, "TimeSystem rollover to Monsoon");

            // 2. LifeCycle 12 stages (Conception -> School -> Adult -> OldAge)
            var sim = new SimulationManager("Aarav Sharma", GenderOption.Male, 2026, StartingLifeMode.FromConception);
            AssertTrue(sim.LifeCycle.CurrentStage == LifeStage.Conception && sim.LifeCycle.IsPrenatal, "Starts at Conception");
            var timeline = PrenatalTimelineData.CreateTimeline();
            sim.ApplyPrenatalChoice(timeline[0], timeline[0].Choices[0]);
            sim.LifeCycle.AdvancePrenatalStage(LifeStage.EmbryonicDevelopment);
            sim.LifeCycle.AdvancePrenatalStage(LifeStage.FetalDevelopment);
            sim.LifeCycle.AdvancePrenatalStage(LifeStage.Birth);
            sim.LifeCycle.CompletePrenatalToSchoolAge(10);
            AssertTrue(sim.LifeCycle.CurrentStage == LifeStage.SchoolAge && sim.LifeCycle.CanWalkWorld, "Transitioned to playable SchoolAge 10");

            // 3. Needs & Health
            float hungerBefore = sim.Needs.Hunger;
            sim.AdvanceSimMinutes(300);
            AssertTrue(sim.Needs.Hunger < hungerBefore, "Hunger decays over time");
            sim.SleepForHours(7);
            AssertTrue(sim.Needs.Sleep >= 85f, "Sleep restores energy & sleep need");
            sim.Health.ContractIllness(IllnessType.ViralFever, 1200);
            AssertTrue(sim.Health.MovementSpeedMultiplier < 1.0f, "Illness slows movement");
            sim.VisitHospitalForTreatment();
            AssertTrue(sim.Health.CurrentIllness == IllnessType.None, "Hospital cures illness");

            // 4. 10+ NPCs, Schedules, Tiers, Memory & Relationships
            AssertTrue(sim.NPCs.AllNPCs.Count >= 12, "At least 12 Navjeevan City NPCs exist");
            sim.AdvanceSimMinutes(60);
            bool trivial = sim.NpcMemories.RecordMemory("npc_kabir", MemoryEventType.FriendlyChat, "Trivial blink", 10, "01/04/2026", "Player", 0.01f, 0.1f, 0f);
            AssertTrue(!trivial, "Importance threshold filters out trivial memories");

            float kabirTrustBefore = sim.Relationships.Get("npc_kabir").Trust;
            var chatRes = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate());
            AssertTrue(chatRes.MemoryRecorded && sim.Relationships.Get("npc_kabir").Trust > kabirTrustBefore, "Helping NPC creates memory & increases trust");

            string romanceMsg;
            AssertTrue(!sim.Relationships.TryDevelopAdultRomance("npc_riya", sim.LifeCycle.AgeYears, 10, out romanceMsg), "Age guardrail blocks adult romance at age 10");

            var recallOutcome = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.AskAboutMemories, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes + 5, sim.Time.Current.FormatDate());
            AssertTrue(!string.IsNullOrEmpty(recallOutcome.NpcReply) && recallOutcome.NpcReply.Contains("helped"), "NPC recalls stored memory in dialogue");

            // 5. Education & Career progression
            var eduSim = new SimulationManager("PriyaTest", GenderOption.Female, 444, StartingLifeMode.MvpAgeTen);
            eduSim.Education.AttendClass(eduSim.Stats.Intelligence);
            eduSim.Education.DoHomework(eduSim.Stats.Discipline);
            float exam = eduSim.Education.TakeExam(eduSim.Stats.Intelligence, eduSim.Rng);
            AssertTrue(exam > 0f, "School exam produces valid grade");
            // Simulate aging 8 years with realistic daily survival (morning + evening meals/water, sleep, healthcare)
            for (int d = 0; d < 8 * 360; d++)
            {
                eduSim.Needs.ApplyDeltas(hunger: 55f, thirst: 65f, hygiene: 40f, social: 25f);
                eduSim.AdvanceSimMinutes(8 * 60);
                eduSim.Needs.ApplyDeltas(hunger: 55f, thirst: 65f, hygiene: 40f, social: 25f);
                eduSim.AdvanceSimMinutes(8 * 60);
                eduSim.SleepForHours(8);
                if (eduSim.Health.PhysicalHealth < 70f || eduSim.Health.CurrentIllness != IllnessType.None)
                {
                    eduSim.VisitHospitalForTreatment();
                }
                if (eduSim.Events.ActiveEvent != null)
                {
                    eduSim.ResolveActiveEventChoice(0);
                }
            }
            if (!eduSim.LifeCycle.IsAlive || eduSim.LifeCycle.AgeYears < 18)
            {
                Console.WriteLine(string.Format("DEBUG eduSim: Alive={0}, Age={1}, Cause={2}, Health={3}, Day={4}",
                    eduSim.LifeCycle.IsAlive, eduSim.LifeCycle.AgeYears, eduSim.LifeCycle.CauseOfDeath, eduSim.Health.PhysicalHealth, eduSim.Time.TotalSimDays));
            }
            AssertTrue(eduSim.LifeCycle.IsAlive && eduSim.LifeCycle.AgeYears >= 18 && eduSim.LifeCycle.CanWorkJob, "Auto-aged cleanly to 18+ adulthood");
            eduSim.Education.TrainSkill("Coding", 60f);
            string jobMsg;
            bool hired = eduSim.Career.TakeJob(CareerPath.Engineer, eduSim.LifeCycle.AgeYears, eduSim.Education, eduSim.Stats.Reputation, eduSim.Economy, out jobMsg);
            AssertTrue(hired && eduSim.Career.CurrentCareer == CareerPath.Engineer, "Adult unlocks Engineer career with skills");
            float cashBeforeShift = eduSim.Economy.CashINR;
            eduSim.Career.WorkShift(eduSim.Economy, eduSim.Education);
            AssertTrue(eduSim.Economy.CashINR > cashBeforeShift, "Working shift pays INR salary");

            // 6. Random Events (10+) & Save/Load
            AssertTrue(sim.Events.CatalogCount >= 10, "Catalog has 10+ data-driven events");
            AssertTrue(sim.Events.ForceTriggerById("evt_lost_wallet", sim.Time.TotalSimDays), "Can trigger event");
            float repBefore = sim.Stats.Reputation;
            sim.ResolveActiveEventChoice(0);
            AssertTrue(sim.Stats.Reputation > repBefore && sim.DecisionHistory.Contains("HonestCitizen"), "Event choice updates reputation and long-term tag");

            string saveDir = Path.Combine(Path.GetTempPath(), "LifeEverySecondRunner_" + Guid.NewGuid().ToString("N"));
            try
            {
                var saveSys = new SaveSystem(new FileSaveStorage(saveDir));
                string err;
                AssertTrue(saveSys.Save(sim, "slot_alpha", out err), "Save slot succeeds: " + err);
                var loaded = new SimulationManager("Blank", GenderOption.Male, 1, StartingLifeMode.FromConception);
                AssertTrue(saveSys.Load(loaded, "slot_alpha", out err), "Load slot succeeds: " + err);
                AssertTrue(loaded.Stats.FullName == "Aarav Sharma", "Loaded player name matches");
                AssertTrue(loaded.NpcMemories.RecallMemories("npc_kabir", 5).Count > 0, "Loaded NPC memories match");
                AssertTrue(Math.Abs(loaded.Economy.CashINR - sim.Economy.CashINR) < 0.1f, "Loaded cash INR matches");
                AssertTrue(saveSys.GetAllSlotsMetadata().Count == 1, "Save metadata reader works");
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
