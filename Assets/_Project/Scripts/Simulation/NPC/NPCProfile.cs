using System.Collections.Generic;
using LifeEverySecond.Simulation.LifeCycle;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.NPC
{
    public enum EmotionalState
    {
        Content = 0,
        Happy = 1,
        Stressed = 2,
        Sad = 3,
        Angry = 4,
        Excited = 5,
        Tired = 6
    }

    public enum NPCSimulationTier
    {
        Full = 0,
        Simplified = 1,
        Statistical = 2
    }

    public enum NPCEducationLevel
    {
        None = 0,
        School = 1,
        College = 2,
        Graduated = 3
    }

    public sealed class PersonalityProfile
    {
        // Legacy core axes (preserved for compatibility)
        public float Warmth;       // 0..1
        public float Ambition;     // 0..1
        public float Integrity;    // 0..1
        public float Humor;        // 0..1
        public float Patience;     // 0..1

        // Extended psychological dimensions
        public float Extraversion;         // 0 (introvert) .. 1 (extrovert)
        public float Confidence;           // 0..1
        public float Honesty;              // 0..1
        public float Kindness;             // 0..1
        public float Aggression;           // 0..1
        public float Curiosity;            // 0..1
        public float EmotionalSensitivity; // 0..1
        public float RiskTolerance;        // 0..1

        public string FinancialCondition;
        public string FamilyBackground;
        public string PersonalGoal;
        public List<string> Interests;
        public List<string> Likes;
        public List<string> Dislikes;
    }

    public sealed class ScheduleSlot
    {
        public int StartHour;
        public int EndHour;
        public NavjeevanLocationId Location;
        public string ActivityLabel;
    }

    public sealed class NPCProfile
    {
        public string Id;
        public string FullName;
        public int AgeYears;
        public string RoleLabel;
        public bool IsFamily;
        public NavjeevanLocationId HomeLocation;
        public NavjeevanLocationId PrimaryDayLocation;
        public PersonalityProfile Personality;
        public List<ScheduleSlot> DailySchedule;

        // Live autonomous state
        public EmotionalState Emotion;
        public NavjeevanLocationId CurrentLocation;
        public WorldPosition Position;
        public string CurrentActivity;
        public NPCSimulationTier Tier;
        public int LastAutonomousChatDay;
        public int LastAutonomousLifeTickDay;
        public float WalletINR;
        public float Hunger;              // 0..100
        public float Energy;              // 0..100
        public float Stress;              // 0..100
        public float SocialNeed;          // 0..100
        public float CurrentGoalProgress; // 0..100

        // Phase 2: Education, Career, Reputation & Family
        public NPCEducationLevel EducationLevel;
        public int SchoolGrade;           // 0..12
        public float SkillScore;          // 0..100
        public string CareerTitle;
        public int CareerLevel;           // 0..5
        public bool IsEmployed;
        public float MonthlySalaryINR;
        public float SocialReputation;    // 0..100
        public float Loyalty;             // 0..100
        public string PartnerNpcId;
        public bool IsMarried;
        public string ParentNpcId;
        public List<string> ChildrenNpcIds;
        public List<string> RecentConversationLines;

        public LifeStage GetLifeStage()
        {
            return LifeCycleSystem.ComputeStageForAge(AgeYears);
        }
    }
}
