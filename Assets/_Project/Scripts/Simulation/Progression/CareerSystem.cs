using System.Collections.Generic;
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

        public CareerSystem()
        {
            CurrentCareer = CareerPath.None;
            CareerLevel = 0;
            MonthlySalaryINR = 0f;
            WorkPerformance = 50f;
            ShiftsCompleted = 0;
        }

        public bool CanApplyForCareer(CareerPath path, int ageYears, EducationSystem edu, float reputation, out string reason)
        {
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
            message = string.Format("Hired as {0} at Rs.{1:0}/month!", path, MonthlySalaryINR);
            return true;
        }

        public float WorkShift(EconomySystem eco, EducationSystem edu)
        {
            if (CurrentCareer == CareerPath.None) return 0f;
            ShiftsCompleted++;
            WorkPerformance = WorkPerformance < 95f ? WorkPerformance + 2.5f : 100f;

            float dailyPay = MonthlySalaryINR / 22f;
            eco.EarnMoney(dailyPay, CurrentCareer + " shift");

            if (CurrentCareer == CareerPath.Engineer) edu.TrainSkill("Coding", 1.2f);
            else if (CurrentCareer == CareerPath.Doctor) edu.TrainSkill("Medicine", 1.2f);
            else if (CurrentCareer == CareerPath.BusinessOwner || CurrentCareer == CareerPath.Shopkeeper) edu.TrainSkill("Finance", 1.2f);
            else edu.TrainSkill("Communication", 1.0f);

            if (ShiftsCompleted % 15 == 0 && WorkPerformance >= 80f && CareerLevel < 5)
            {
                CareerLevel++;
                MonthlySalaryINR *= 1.22f;
            }
            return dailyPay;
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
        }
    }
}
