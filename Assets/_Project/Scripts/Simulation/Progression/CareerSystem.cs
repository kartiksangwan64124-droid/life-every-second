using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Character;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Progression
{
    public enum CareerPath
    {
        None = 0,
        Shopkeeper = 1,
        Freelancer = 2,
        Teacher = 3,
        Engineer = 4,
        Doctor = 5,
        PoliceOfficer = 6,
        GovernmentEmployee = 7,
        BusinessOwner = 8
    }

    public sealed class CareerSystem
    {
        public CareerPath CurrentCareer { get; private set; }
        public int CareerLevel { get; private set; } // 1..5
        public float MonthlySalaryINR { get; private set; }
        public float WorkPerformance { get; private set; }
        public int ShiftsCompleted { get; private set; }
        public bool IsRetired { get; private set; }
        public string LastCareerEventNote { get; private set; }

        public CareerSystem()
        {
            CurrentCareer = CareerPath.None;
            CareerLevel = 0;
            MonthlySalaryINR = 0f;
            WorkPerformance = 50f;
            ShiftsCompleted = 0;
            IsRetired = false;
            LastCareerEventNote = string.Empty;
        }

        public bool CanApplyForCareer(CareerPath path, int ageYears, EducationSystem edu, float reputation, out string reason)
        {
            if (IsRetired)
            {
                reason = "You have already retired from full-time employment.";
                return false;
            }
            if (ageYears < 18)
            {
                reason = "Must be at least 18 years old to enter full-time career.";
                return false;
            }

            switch (path)
            {
                case CareerPath.Doctor:
                    if (edu.CompletedDegree != CollegeDegree.MBBS && edu.GetSkill("Medicine") < 60f)
                    {
                        reason = "Requires MBBS degree or Medicine skill >= 60.";
                        return false;
                    }
                    break;
                case CareerPath.Engineer:
                    if (edu.CompletedDegree != CollegeDegree.BTech && edu.GetSkill("Coding") < 50f)
                    {
                        reason = "Requires B.Tech degree or Coding skill >= 50.";
                        return false;
                    }
                    break;
                case CareerPath.Teacher:
                    if (!edu.GraduatedHighSchool || edu.GetSkill("Communication") < 45f)
                    {
                        reason = "Requires High School graduation and Communication >= 45.";
                        return false;
                    }
                    break;
                case CareerPath.PoliceOfficer:
                    if (!edu.GraduatedHighSchool || reputation < 45f)
                    {
                        reason = "Requires High School graduation and Reputation >= 45.";
                        return false;
                    }
                    break;
                case CareerPath.GovernmentEmployee:
                    if (!edu.GraduatedHighSchool || edu.ExamAverage < 55f)
                    {
                        reason = "Requires High School graduation and Exam Average >= 55.";
                        return false;
                    }
                    break;
            }

            reason = "Eligible.";
            return true;
        }

        public bool TakeJob(CareerPath path, int ageYears, EducationSystem edu, float reputation, EconomySystem eco, out string message)
        {
            if (!CanApplyForCareer(path, ageYears, edu, reputation, out message))
            {
                return false;
            }

            CurrentCareer = path;
            CareerLevel = 1;
            MonthlySalaryINR = eco.AdjustForInflation(GetBaseSalaryINR(path));
            WorkPerformance = 60f;
            LastCareerEventNote = "Started as " + path;
            message = string.Format("Hired as {0} at Rs.{1:0}/month!", path, MonthlySalaryINR);
            return true;
        }

        public bool InterviewAndApply(
            CareerPath path,
            int ageYears,
            EducationSystem edu,
            CharacterStatsSystem stats,
            EconomySystem eco,
            float consequenceModifier,
            DeterministicRng rng,
            out string message)
        {
            if (!CanApplyForCareer(path, ageYears, edu, stats.Reputation, out message))
            {
                return false;
            }

            float comm = edu.GetSkill("Communication");
            float score = 42f + comm * 0.35f + stats.Charisma * 0.25f + consequenceModifier + rng.RangeFloat(-10f, 12f);
            if (score < 48f)
            {
                message = string.Format("Interview for {0} was tough (Score {1:0}/100). Build Communication or Reputation and reapply!", path, score);
                return false;
            }

            CurrentCareer = path;
            CareerLevel = score >= 85f ? 2 : 1;
            MonthlySalaryINR = eco.AdjustForInflation(GetBaseSalaryINR(path)) * (CareerLevel == 2 ? 1.15f : 1.0f);
            WorkPerformance = 62f;
            LastCareerEventNote = "Passed interview as " + path;
            message = string.Format("Interview passed ({0:0}/100)! Hired as {1} Level {2} at Rs.{3:0}/month.",
                score, path, CareerLevel, MonthlySalaryINR);
            return true;
        }

        public float WorkShift(EconomySystem eco, EducationSystem edu)
        {
            return WorkShift(eco, edu, null, null);
        }

        public float WorkShift(EconomySystem eco, EducationSystem edu, NeedsSystem needs, HealthSystem health)
        {
            if (CurrentCareer == CareerPath.None || IsRetired) return 0f;

            float eff = 1.0f;
            if (needs != null) eff *= needs.GetProductivityMultiplier();
            if (health != null) eff *= health.WorkAttendanceEfficiency;

            ShiftsCompleted++;
            float perfGain = eff >= 0.85f ? 3.0f : (eff >= 0.65f ? 1.0f : -2.5f);
            WorkPerformance = Math.Max(15f, Math.Min(100f, WorkPerformance + perfGain));

            float dailyPay = (float)Math.Round((MonthlySalaryINR / 22f) * eff, 1);
            eco.EarnMoney(dailyPay, CurrentCareer + " shift");

            if (CurrentCareer == CareerPath.Engineer) edu.TrainSkill("Coding", 1.2f * eff);
            else if (CurrentCareer == CareerPath.Doctor) edu.TrainSkill("Medicine", 1.2f * eff);
            else if (CurrentCareer == CareerPath.BusinessOwner || CurrentCareer == CareerPath.Shopkeeper) edu.TrainSkill("Finance", 1.2f * eff);
            else edu.TrainSkill("Communication", 1.0f * eff);

            if (needs != null)
            {
                needs.ApplyDeltas(energy: -16f, hunger: -10f, thirst: -12f, stress: 11f, mental: -2f);
            }

            if (ShiftsCompleted % 15 == 0 && WorkPerformance >= 80f && CareerLevel < 5)
            {
                CareerLevel++;
                MonthlySalaryINR *= 1.22f;
                LastCareerEventNote = string.Format("Promoted to {0} Level {1}!", CurrentCareer, CareerLevel);
            }
            return dailyPay;
        }

        public bool QuitJob(out string message)
        {
            if (CurrentCareer == CareerPath.None)
            {
                message = "You do not currently hold a job.";
                return false;
            }
            LastCareerEventNote = "Resigned from " + CurrentCareer;
            CurrentCareer = CareerPath.None;
            CareerLevel = 0;
            MonthlySalaryINR = 0f;
            message = "Resigned from your position. Taking time to explore next steps.";
            return true;
        }

        public bool Retire(int ageYears, EconomySystem eco, out string message)
        {
            if (IsRetired)
            {
                message = "Already retired.";
                return false;
            }
            if (ageYears < 60)
            {
                message = "Standard retirement unlocks at age 60.";
                return false;
            }

            float pension = MonthlySalaryINR > 0f
                ? (float)Math.Round(MonthlySalaryINR * 0.45f, 0)
                : eco.AdjustForInflation(9000f);

            IsRetired = true;
            CurrentCareer = CareerPath.None;
            MonthlySalaryINR = 0f;
            eco.SetMonthlyPension(pension);
            LastCareerEventNote = string.Format("Retired at age {0} with Rs.{1:0}/mo pension", ageYears, pension);
            message = string.Format("Happy Retirement! Monthly pension set at Rs. {0:0}/month.", pension);
            return true;
        }

        public static float GetBaseSalaryINR(CareerPath path)
        {
            switch (path)
            {
                case CareerPath.Shopkeeper: return 18000f;
                case CareerPath.Freelancer: return 24000f;
                case CareerPath.Teacher: return 32000f;
                case CareerPath.PoliceOfficer: return 38000f;
                case CareerPath.GovernmentEmployee: return 42000f;
                case CareerPath.Engineer: return 55000f;
                case CareerPath.Doctor: return 75000f;
                case CareerPath.BusinessOwner: return 65000f;
                default: return 0f;
            }
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["career"] = (int)CurrentCareer;
            d["level"] = CareerLevel;
            d["salary"] = MonthlySalaryINR;
            d["perf"] = WorkPerformance;
            d["shifts"] = ShiftsCompleted;
            d["retired"] = IsRetired;
            d["note"] = LastCareerEventNote ?? string.Empty;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            CurrentCareer = (CareerPath)JsonCodec.GetInt(d, "career", 0);
            CareerLevel = JsonCodec.GetInt(d, "level", 0);
            MonthlySalaryINR = JsonCodec.GetFloat(d, "salary", 0f);
            WorkPerformance = JsonCodec.GetFloat(d, "perf", 50f);
            ShiftsCompleted = JsonCodec.GetInt(d, "shifts", 0);
            IsRetired = JsonCodec.GetBool(d, "retired", false);
            LastCareerEventNote = JsonCodec.GetString(d, "note", string.Empty);
        }
    }
}
