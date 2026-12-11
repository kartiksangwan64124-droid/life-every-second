using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using LifeEverySecond.Simulation;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;
using LifeEverySecond.Simulation.Events;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Simulation.Progression;
using LifeEverySecond.Simulation.Save;
using LifeEverySecond.Simulation.Time;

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
        public void LifeCycle_ProgressesFromConceptionToSchoolAndAdulthood()
        {
            var sim = new SimulationManager("Aarav", GenderOption.Male, 42, StartingLifeMode.FromConception);
            Assert.AreEqual(LifeStage.Conception, sim.LifeCycle.CurrentStage);
            Assert.IsTrue(sim.LifeCycle.IsPrenatal);

            var phases = PrenatalTimelineData.CreateTimeline();
            sim.ApplyPrenatalChoice(phases[0], phases[0].Choices[0]);
            sim.LifeCycle.AdvancePrenatalStage(LifeStage.EmbryonicDevelopment);
            sim.LifeCycle.AdvancePrenatalStage(LifeStage.FetalDevelopment);
            sim.LifeCycle.AdvancePrenatalStage(LifeStage.Birth);
            sim.LifeCycle.CompletePrenatalToSchoolAge(10);

            Assert.AreEqual(LifeStage.SchoolAge, sim.LifeCycle.CurrentStage);
            Assert.AreEqual(10, sim.LifeCycle.AgeYears);
            Assert.IsTrue(sim.LifeCycle.CanWalkWorld);
            Assert.IsTrue(sim.LifeCycle.CanAttendSchool);
            Assert.IsFalse(sim.LifeCycle.CanRomanceAdult);
        }

        [Test]
        public void NeedsAndHealth_DecaySleepAndHospitalWork()
        {
            var sim = new SimulationManager("Diya", GenderOption.Female, 99, StartingLifeMode.MvpAgeTen);
            float startHunger = sim.Needs.Hunger;
            float startEnergy = sim.Needs.Energy;

            sim.AdvanceSimMinutes(240); // 4 hours awake
            Assert.Less(sim.Needs.Hunger, startHunger);
            Assert.Less(sim.Needs.Energy, startEnergy);

            sim.SleepForHours(6);
            Assert.Greater(sim.Needs.Sleep, 80f);

            sim.Health.ContractIllness(IllnessType.ViralFever, 1200);
            Assert.Less(sim.Health.MovementSpeedMultiplier, 1.0f);
            sim.VisitHospitalForTreatment();
            Assert.AreEqual(IllnessType.None, sim.Health.CurrentIllness);
        }

        [Test]
        public void NPCMemoryAndRelationships_RememberActionsAndEnforceAgeSafety()
        {
            var sim = new SimulationManager("Aarav", GenderOption.Male, 777, StartingLifeMode.MvpAgeTen);
            Assert.GreaterOrEqual(sim.NPCs.AllNPCs.Count, 10);

            // Trivial importance (< 0.25) must NOT be permanently saved
            bool trivialSaved = sim.NpcMemories.RecordMemory("npc_kabir", MemoryEventType.FriendlyChat, "Walked past", 100, "01/04/2026", "Player", 0.05f, 0.10f, 0f);
            Assert.IsFalse(trivialSaved);

            // Helping Kabir records memory and boosts trust/affection
            var before = sim.Relationships.Get("npc_kabir").Trust;
            var outcome = sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.HelpTask, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes, sim.Time.Current.FormatDate());
            Assert.IsTrue(outcome.MemoryRecorded);
            Assert.Greater(sim.Relationships.Get("npc_kabir").Trust, before);

            // Child (age 10) cannot pursue adult romance
            string msg;
            Assert.IsFalse(sim.Relationships.TryDevelopAdultRomance("npc_riya", sim.LifeCycle.AgeYears, 10, out msg));

            // Insulting damages trust and records negative memory
            float trustAfterHelp = sim.Relationships.Get("npc_kabir").Trust;
            sim.NPCs.InteractWithPlayer("npc_kabir", PlayerInteractionAction.Insult, sim.LifeCycle.AgeYears, sim.Needs, sim.Time.TotalSimMinutes + 10, sim.Time.Current.FormatDate());
            Assert.Less(sim.Relationships.Get("npc_kabir").Trust, trustAfterHelp);
        }

        [Test]
        public void EventsCatalog_ContainsAtLeastTenEventsAndAppliesConsequences()
        {
            var sim = new SimulationManager("Aarav", GenderOption.Male, 1234, StartingLifeMode.MvpAgeTen);
            Assert.GreaterOrEqual(sim.Events.CatalogCount, 10);

            Assert.IsTrue(sim.Events.ForceTriggerById("evt_lost_wallet", sim.Time.TotalSimDays));
            float repBefore = sim.Stats.Reputation;
            string result = sim.ResolveActiveEventChoice(0); // Return wallet honestly
            Assert.IsNotEmpty(result);
            Assert.Greater(sim.Stats.Reputation, repBefore);
            Assert.IsNull(sim.Events.ActiveEvent);
        }

        [Test]
        public void SaveAndLoad_PreservesFullSimulationState()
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

                var sim2 = new SimulationManager("Temp", GenderOption.Female, 1, StartingLifeMode.FromConception);
                Assert.IsTrue(saveSys.Load(sim2, "slot_1", out err), err);

                Assert.AreEqual("KabirTest", sim2.Stats.FullName);
                Assert.AreEqual(10, sim2.LifeCycle.AgeYears);
                Assert.AreEqual(sim1.Economy.CashINR, sim2.Economy.CashINR, 0.1f);
                Assert.Greater(sim2.NpcMemories.RecallMemories("npc_kabir", 5).Count, 0);
                Assert.AreEqual(sim1.Relationships.Get("npc_kabir").Affection, sim2.Relationships.Get("npc_kabir").Affection, 0.1f);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
