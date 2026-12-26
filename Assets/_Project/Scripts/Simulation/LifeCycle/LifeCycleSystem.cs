using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.LifeCycle
{
    public enum StageActivityKind
    {
        // Infancy (0-2)
        BabyFeed = 0,
        BabyNap = 1,
        BabySootheAndBond = 2,
        BabyTummyTimeMilestone = 3,

        // Early Childhood (3-5)
        ToddlerWalkAndExplore = 4,
        ToddlerLearnWords = 5,
        ToddlerPlayWithToys = 6,
        ToddlerStorytime = 7,

        // Childhood & Teen (6-17)
        PracticeHobby = 8,
        ChooseTeenStream = 9,
        JoinClubOrVolunteer = 10,

        // Adult & Middle/Old Age
        FitnessExercise = 11,
        HealthCheckupScreening = 12,
        MentorFamilyOrGrandkids = 13,
        ReflectOnLegacy = 14
    }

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

        // Maternal simulation (Prenatal stage)
        public float MaternalHealth { get; private set; }
        public float MaternalNutrition { get; private set; }
        public float MaternalStress { get; private set; }

        // Early development milestones (Infancy 0-2 & Early Childhood 3-5)
        public float MotorDevelopment { get; private set; }     // 0..100
        public float SpeechDevelopment { get; private set; }    // 0..100
        public float SocialAttachment { get; private set; }     // 0..100
        public List<string> AchievedMilestones { get; private set; }

        public event Action<LifeStage, LifeStage> OnStageChanged;
        public event Action<int> OnBirthday;
        public event Action<string> OnDeath;
        public event Action<string> OnMilestoneAchieved;

        public LifeCycleSystem(StartingLifeMode mode, DeterministicRng rng)
        {
            IsAlive = true;
            CauseOfDeath = string.Empty;
            NaturalLifespanYears = rng.Range(74, 96);
            MaternalHealth = 86f;
            MaternalNutrition = 82f;
            MaternalStress = 24f;
            AchievedMilestones = new List<string>();

            if (mode == StartingLifeMode.MvpAgeTen)
            {
                AgeYears = 10;
                AgeMonths = 0;
                AgeDays = 0;
                PrenatalWeek = 40;
                CurrentStage = LifeStage.SchoolAge;
                MotorDevelopment = 100f;
                SpeechDevelopment = 100f;
                SocialAttachment = 85f;
                AchievedMilestones.Add("First Steps");
                AchievedMilestones.Add("First Words");
                AchievedMilestones.Add("Started Primary School");
            }
            else
            {
                AgeYears = 0;
                AgeMonths = 0;
                AgeDays = 0;
                PrenatalWeek = 1;
                CurrentStage = LifeStage.Conception;
                MotorDevelopment = 5f;
                SpeechDevelopment = 0f;
                SocialAttachment = 25f;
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

        public bool IsInfancy
        {
            get { return IsAlive && CurrentStage == LifeStage.Infancy; }
        }

        public bool IsEarlyChildhood
        {
            get { return IsAlive && CurrentStage == LifeStage.EarlyChildhood; }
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

        public bool CanMarryOrParent
        {
            get { return IsAlive && AgeYears >= 21; }
        }

        public bool CanRetire
        {
            get { return IsAlive && AgeYears >= 60; }
        }

        public void ApplyMaternalDelta(float healthDelta, float nutritionDelta, float stressDelta)
        {
            MaternalHealth = Clamp0100(MaternalHealth + healthDelta);
            MaternalNutrition = Clamp0100(MaternalNutrition + nutritionDelta);
            MaternalStress = Clamp0100(MaternalStress + stressDelta);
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
                PrenatalWeek = 40;
                RecordMilestone("Born at Navjeevan General Hospital");
            }

            if (prev != CurrentStage && OnStageChanged != null)
            {
                OnStageChanged(prev, CurrentStage);
            }
        }

        /// <summary>
        /// Standard birth completion: transitions from Birth into Infancy (Age 0) so early childhood is playable.
        /// </summary>
        public void BeginInfancyAfterBirth()
        {
            if (!IsAlive) return;
            LifeStage prev = CurrentStage;
            AgeYears = 0;
            AgeMonths = 0;
            AgeDays = 1;
            PrenatalWeek = 40;
            CurrentStage = LifeStage.Infancy;
            RecordMilestone("Born at Navjeevan General Hospital");
            if (prev != CurrentStage && OnStageChanged != null)
            {
                OnStageChanged(prev, CurrentStage);
            }
        }

        /// <summary>
        /// Explicit fast-forward helper (retained for tests and optional quick-jump).
        /// </summary>
        public void CompletePrenatalToSchoolAge(int targetAgeYears)
        {
            LifeStage prev = CurrentStage;
            AgeYears = targetAgeYears < 0 ? 0 : targetAgeYears;
            AgeMonths = 0;
            AgeDays = 0;
            PrenatalWeek = 40;
            CurrentStage = ComputeStageForAge(AgeYears);
            if (AgeYears >= 3)
            {
                MotorDevelopment = Math.Max(MotorDevelopment, 65f);
                SpeechDevelopment = Math.Max(SpeechDevelopment, 60f);
            }
            if (AgeYears >= 6)
            {
                MotorDevelopment = 100f;
                SpeechDevelopment = 100f;
                RecordMilestone("Started Primary School");
            }
            if (prev != CurrentStage && OnStageChanged != null)
            {
                OnStageChanged(prev, CurrentStage);
            }
        }

        public void RecordEarlyDevelopment(float motorDelta, float speechDelta, float socialDelta)
        {
            MotorDevelopment = Clamp0100(MotorDevelopment + motorDelta);
            SpeechDevelopment = Clamp0100(SpeechDevelopment + speechDelta);
            SocialAttachment = Clamp0100(SocialAttachment + socialDelta);

            if (MotorDevelopment >= 45f && AgeYears <= 2) RecordMilestone("Crawling & Sitting Up");
            if (MotorDevelopment >= 75f && AgeYears >= 1) RecordMilestone("First Steps");
            if (SpeechDevelopment >= 40f && AgeYears >= 1) RecordMilestone("First Words");
            if (SpeechDevelopment >= 80f && AgeYears >= 3) RecordMilestone("Full Sentences & Curiosity");
        }

        public void RecordMilestone(string title)
        {
            if (string.IsNullOrEmpty(title)) return;
            for (int i = 0; i < AchievedMilestones.Count; i++)
            {
                if (AchievedMilestones[i] == title) return;
            }
            AchievedMilestones.Add(title);
            if (OnMilestoneAchieved != null) OnMilestoneAchieved(title);
        }

        /// <summary>
        /// Advances age cleanly by N months (useful for early-childhood milestone pacing without skipping stages).
        /// </summary>
        public void AdvanceAgeByMonths(int months, int daysPerMonth, int monthsPerYear, float physicalHealth, DeterministicRng rng = null)
        {
            if (!IsAlive || IsPrenatal || months <= 0) return;
            for (int m = 0; m < months; m++)
            {
                if (!IsAlive) break;
                AgeDays = 0;
                AgeMonths++;
                if (AgeMonths >= monthsPerYear)
                {
                    AgeMonths = 0;
                    HandleBirthdayInternal(physicalHealth, rng);
                }
            }
        }

        public void AdvanceOneDay(int daysPerMonth, int monthsPerYear, float physicalHealth, DeterministicRng rng = null)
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
                    HandleBirthdayInternal(physicalHealth, rng);
                }
            }
        }

        private void HandleBirthdayInternal(float physicalHealth, DeterministicRng rng)
        {
            AgeYears++;
            if (OnBirthday != null) OnBirthday(AgeYears);

            LifeStage next = ComputeStageForAge(AgeYears);
            if (next != CurrentStage)
            {
                LifeStage prev = CurrentStage;
                CurrentStage = next;
                if (next == LifeStage.EarlyChildhood) RecordMilestone("Entered Early Childhood");
                else if (next == LifeStage.SchoolAge) RecordMilestone("Started Primary School");
                else if (next == LifeStage.TeenageYears) RecordMilestone("Entered Teenage Years");
                else if (next == LifeStage.YoungAdulthood) RecordMilestone("Reached Legal Adulthood (18)");
                else if (next == LifeStage.AdultLife) RecordMilestone("Entered Prime Adulthood");
                else if (next == LifeStage.MiddleAge) RecordMilestone("Entered Middle Age");
                else if (next == LifeStage.OldAge) RecordMilestone("Entered Senior Years");

                if (OnStageChanged != null) OnStageChanged(prev, next);
            }

            if (AgeYears >= NaturalLifespanYears)
            {
                int yearsPast = AgeYears - NaturalLifespanYears;
                float naturalMortalityChance = Math.Min(1.0f, 0.25f + yearsPast * 0.22f + (physicalHealth < 50f ? 0.35f : 0f));
                bool died = physicalHealth < 45f || yearsPast >= 5 || (rng != null && rng.Chance(naturalMortalityChance));
                if (died)
                {
                    TriggerDeath("Peaceful completion of a full life at age " + AgeYears + ".");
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

        private static float Clamp0100(float v)
        {
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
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
            d["matHealth"] = MaternalHealth;
            d["matNutr"] = MaternalNutrition;
            d["matStress"] = MaternalStress;
            d["motorDev"] = MotorDevelopment;
            d["speechDev"] = SpeechDevelopment;
            d["socialAtt"] = SocialAttachment;
            var ms = new List<object>();
            for (int i = 0; i < AchievedMilestones.Count; i++) ms.Add(AchievedMilestones[i]);
            d["milestones"] = ms;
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
            MaternalHealth = JsonCodec.GetFloat(d, "matHealth", 86f);
            MaternalNutrition = JsonCodec.GetFloat(d, "matNutr", 82f);
            MaternalStress = JsonCodec.GetFloat(d, "matStress", 24f);
            MotorDevelopment = JsonCodec.GetFloat(d, "motorDev", AgeYears >= 6 ? 100f : 50f);
            SpeechDevelopment = JsonCodec.GetFloat(d, "speechDev", AgeYears >= 6 ? 100f : 45f);
            SocialAttachment = JsonCodec.GetFloat(d, "socialAtt", 65f);

            AchievedMilestones.Clear();
            var ms = JsonCodec.GetList(d, "milestones");
            if (ms != null)
            {
                for (int i = 0; i < ms.Count; i++)
                {
                    if (ms[i] != null) AchievedMilestones.Add(ms[i].ToString());
                }
            }
        }
    }
}
