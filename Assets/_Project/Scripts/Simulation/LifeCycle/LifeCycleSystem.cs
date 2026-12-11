using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.LifeCycle
{
    public sealed class LifeCycleSystem
    {
        public int AgeYears { get; private set; }
        public int AgeMonths { get; private set; }
        public int AgeDays { get; private set; }
        public int PrenatalWeek { get; private set; }
        public LifeStage CurrentStage { get; private set; }
        public int NaturalLifespanYears { get; private set; }
        public bool IsAlive { get; private set; }
        public string CauseOfDeath { get; private set; }

        public event Action<LifeStage, LifeStage> OnStageChanged;
        public event Action<int> OnBirthday;
        public event Action<string> OnDeath;

        public LifeCycleSystem(StartingLifeMode mode, DeterministicRng rng)
        {
            IsAlive = true;
            CauseOfDeath = string.Empty;
            NaturalLifespanYears = rng.Range(74, 96);

            if (mode == StartingLifeMode.MvpAgeTen)
            {
                AgeYears = 10;
                AgeMonths = 0;
                AgeDays = 0;
                PrenatalWeek = 40;
                CurrentStage = LifeStage.SchoolAge;
            }
            else
            {
                AgeYears = 0;
                AgeMonths = 0;
                AgeDays = 0;
                PrenatalWeek = 1;
                CurrentStage = LifeStage.Conception;
            }
        }

        public bool IsPrenatal
        {
            get
            {
                return CurrentStage == LifeStage.Conception
                    || CurrentStage == LifeStage.EmbryonicDevelopment
                    || CurrentStage == LifeStage.FetalDevelopment
                    || CurrentStage == LifeStage.Birth;
            }
        }

        public bool CanWalkWorld
        {
            get { return IsAlive && !IsPrenatal && AgeYears >= 3; }
        }

        public bool CanAttendSchool
        {
            get { return IsAlive && AgeYears >= 6 && AgeYears <= 17; }
        }

        public bool CanAttendCollege
        {
            get { return IsAlive && AgeYears >= 18 && AgeYears <= 25; }
        }

        public bool CanWorkJob
        {
            get { return IsAlive && AgeYears >= 18 && AgeYears < 75; }
        }

        public bool CanRomanceAdult
        {
            get { return IsAlive && AgeYears >= 18; }
        }

        public void AdvancePrenatalStage(LifeStage targetStage)
        {
            if (!IsAlive) return;
            LifeStage prev = CurrentStage;
            CurrentStage = targetStage;

            if (targetStage == LifeStage.EmbryonicDevelopment) PrenatalWeek = 4;
            else if (targetStage == LifeStage.FetalDevelopment) PrenatalWeek = 12;
            else if (targetStage == LifeStage.Birth) PrenatalWeek = 40;
            else if (targetStage == LifeStage.Infancy)
            {
                AgeYears = 0;
                AgeMonths = 0;
                AgeDays = 1;
            }

            if (prev != CurrentStage && OnStageChanged != null)
            {
                OnStageChanged(prev, CurrentStage);
            }
        }

        public void CompletePrenatalToSchoolAge(int targetAgeYears)
        {
            LifeStage prev = CurrentStage;
            AgeYears = targetAgeYears < 0 ? 0 : targetAgeYears;
            AgeMonths = 0;
            AgeDays = 0;
            PrenatalWeek = 40;
            CurrentStage = ComputeStageForAge(AgeYears);
            if (prev != CurrentStage && OnStageChanged != null)
            {
                OnStageChanged(prev, CurrentStage);
            }
        }

        public void AdvanceOneDay(int daysPerMonth, int monthsPerYear, float physicalHealth)
        {
            if (!IsAlive || IsPrenatal) return;

            AgeDays++;
            if (AgeDays >= daysPerMonth)
            {
                AgeDays = 0;
                AgeMonths++;
                if (AgeMonths >= monthsPerYear)
                {
                    AgeMonths = 0;
                    AgeYears++;
                    if (OnBirthday != null) OnBirthday(AgeYears);

                    LifeStage next = ComputeStageForAge(AgeYears);
                    if (next != CurrentStage)
                    {
                        LifeStage prev = CurrentStage;
                        CurrentStage = next;
                        if (OnStageChanged != null) OnStageChanged(prev, next);
                    }

                    if (AgeYears >= NaturalLifespanYears && physicalHealth < 35f)
                    {
                        TriggerDeath("Old age and natural health decline.");
                    }
                }
            }
        }

        public void TriggerDeath(string cause)
        {
            if (!IsAlive) return;
            IsAlive = false;
            CauseOfDeath = string.IsNullOrEmpty(cause) ? "Natural causes." : cause;
            LifeStage prev = CurrentStage;
            CurrentStage = LifeStage.Deceased;
            if (OnStageChanged != null) OnStageChanged(prev, CurrentStage);
            if (OnDeath != null) OnDeath(CauseOfDeath);
        }

        public static LifeStage ComputeStageForAge(int years)
        {
            if (years <= 2) return LifeStage.Infancy;
            if (years <= 5) return LifeStage.EarlyChildhood;
            if (years <= 12) return LifeStage.SchoolAge;
            if (years <= 17) return LifeStage.TeenageYears;
            if (years <= 25) return LifeStage.YoungAdulthood;
            if (years <= 45) return LifeStage.AdultLife;
            if (years <= 65) return LifeStage.MiddleAge;
            return LifeStage.OldAge;
        }

        public static string GetStageDisplayName(LifeStage stage)
        {
            switch (stage)
            {
                case LifeStage.Conception: return "Conception";
                case LifeStage.EmbryonicDevelopment: return "Embryonic (Weeks 3-8)";
                case LifeStage.FetalDevelopment: return "Fetal (Weeks 9-38)";
                case LifeStage.Birth: return "Birth";
                case LifeStage.Infancy: return "Infancy (0-2)";
                case LifeStage.EarlyChildhood: return "Early Childhood (3-5)";
                case LifeStage.SchoolAge: return "School Age (6-12)";
                case LifeStage.TeenageYears: return "Teenage Years (13-17)";
                case LifeStage.YoungAdulthood: return "Young Adulthood (18-25)";
                case LifeStage.AdultLife: return "Adult Life (26-45)";
                case LifeStage.MiddleAge: return "Middle Age (46-65)";
                case LifeStage.OldAge: return "Old Age (66+)";
                case LifeStage.Deceased: return "Deceased";
                default: return stage.ToString();
            }
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["ageYears"] = AgeYears;
            d["ageMonths"] = AgeMonths;
            d["ageDays"] = AgeDays;
            d["prenatalWeek"] = PrenatalWeek;
            d["stage"] = (int)CurrentStage;
            d["naturalLifespan"] = NaturalLifespanYears;
            d["isAlive"] = IsAlive;
            d["causeOfDeath"] = CauseOfDeath;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            AgeYears = JsonCodec.GetInt(d, "ageYears", 10);
            AgeMonths = JsonCodec.GetInt(d, "ageMonths", 0);
            AgeDays = JsonCodec.GetInt(d, "ageDays", 0);
            PrenatalWeek = JsonCodec.GetInt(d, "prenatalWeek", 40);
            CurrentStage = (LifeStage)JsonCodec.GetInt(d, "stage", (int)LifeStage.SchoolAge);
            NaturalLifespanYears = JsonCodec.GetInt(d, "naturalLifespan", 82);
            IsAlive = JsonCodec.GetBool(d, "isAlive", true);
            CauseOfDeath = JsonCodec.GetString(d, "causeOfDeath", string.Empty);
        }
    }
}
