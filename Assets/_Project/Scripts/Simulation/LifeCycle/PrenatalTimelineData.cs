using System.Collections.Generic;

namespace LifeEverySecond.Simulation.LifeCycle
{
    public sealed class PrenatalChoice
    {
        public string Id;
        public string Label;
        public string OutcomeSummary;
        public float HealthDelta;
        public float IntelligenceDelta;
        public float EmotionalDelta;
        public float MaternalHealthDelta;
        public float MaternalStressDelta;
        public string DecisionTag;
    }

    public sealed class PrenatalPhaseInfo
    {
        public LifeStage Stage;
        public string Title;
        public string Description;
        public int DurationWeeks;
        public List<PrenatalChoice> Choices;
    }

    public static class PrenatalTimelineData
    {
        public static List<PrenatalPhaseInfo> CreateTimeline()
        {
            var list = new List<PrenatalPhaseInfo>();

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.Conception,
                Title = "Conception — A New Spark in Navjeevan City",
                Description = "Two family histories converge at Sharma Residence. Baseline genetics and home warmth begin shaping your story.",
                DurationWeeks = 2,
                Choices = new List<PrenatalChoice>
                {
                    new PrenatalChoice
                    {
                        Id = "calm_home",
                        Label = "Supportive, calm household",
                        OutcomeSummary = "Steady emotional foundation and balanced vitality.",
                        HealthDelta = 4f,
                        IntelligenceDelta = 2f,
                        EmotionalDelta = 8f,
                        MaternalHealthDelta = 6f,
                        MaternalStressDelta = -8f,
                        DecisionTag = "CalmEarlyHome"
                    },
                    new PrenatalChoice
                    {
                        Id = "busy_home",
                        Label = "Fast-paced, ambitious household",
                        OutcomeSummary = "Early mental stimulation and resilience.",
                        HealthDelta = 1f,
                        IntelligenceDelta = 6f,
                        EmotionalDelta = 2f,
                        MaternalHealthDelta = 0f,
                        MaternalStressDelta = 6f,
                        DecisionTag = "AmbitiousEarlyHome"
                    }
                }
            });

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.EmbryonicDevelopment,
                Title = "Embryonic Development (Weeks 3–8)",
                Description = "Vital organs, heartbeat, and neural tube take shape. Maternal nutrition, hydration, and regular checkups with Dr. Vikram are crucial.",
                DurationWeeks = 6,
                Choices = new List<PrenatalChoice>
                {
                    new PrenatalChoice
                    {
                        Id = "balanced_diet",
                        Label = "Folate-rich home meals & regular checkups",
                        OutcomeSummary = "Strong neural and physical foundation.",
                        HealthDelta = 8f,
                        IntelligenceDelta = 5f,
                        EmotionalDelta = 3f,
                        MaternalHealthDelta = 10f,
                        MaternalStressDelta = -6f,
                        DecisionTag = "HealthyPrenatalCare"
                    },
                    new PrenatalChoice
                    {
                        Id = "overwork_stress",
                        Label = "Tight finances & skipped checkups",
                        OutcomeSummary = "Born resilient under pressure, slightly lower starting stamina.",
                        HealthDelta = -4f,
                        IntelligenceDelta = 1f,
                        EmotionalDelta = -2f,
                        MaternalHealthDelta = -8f,
                        MaternalStressDelta = 12f,
                        DecisionTag = "StrainedPrenatalCare"
                    }
                }
            });

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.FetalDevelopment,
                Title = "Fetal Development (Weeks 9–38)",
                Description = "Senses awaken—hearing parents' voices, evening stories, and rhythms of Navjeevan City outside.",
                DurationWeeks = 30,
                Choices = new List<PrenatalChoice>
                {
                    new PrenatalChoice
                    {
                        Id = "stories_music",
                        Label = "Evening stories & classical music",
                        OutcomeSummary = "Heightened curiosity and social warmth.",
                        HealthDelta = 3f,
                        IntelligenceDelta = 7f,
                        EmotionalDelta = 6f,
                        MaternalHealthDelta = 4f,
                        MaternalStressDelta = -8f,
                        DecisionTag = "MusicalNurture"
                    },
                    new PrenatalChoice
                    {
                        Id = "quiet_rest",
                        Label = "Deep rest and peaceful walks in Gulmohar Park",
                        OutcomeSummary = "Calm temperament and strong baseline health.",
                        HealthDelta = 7f,
                        IntelligenceDelta = 2f,
                        EmotionalDelta = 5f,
                        MaternalHealthDelta = 8f,
                        MaternalStressDelta = -10f,
                        DecisionTag = "PeacefulPrenatalRest"
                    }
                }
            });

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.Birth,
                Title = "Birth at Navjeevan General Hospital",
                Description = "You take your first breath under Dr. Vikram Malhotra's care. Your parents hold you for the very first time.",
                DurationWeeks = 1,
                Choices = new List<PrenatalChoice>
                {
                    new PrenatalChoice
                    {
                        Id = "welcome_celebration",
                        Label = "Warm family welcome & skin-to-skin bonding",
                        OutcomeSummary = "You enter Infancy surrounded by family love.",
                        HealthDelta = 4f,
                        IntelligenceDelta = 2f,
                        EmotionalDelta = 8f,
                        MaternalHealthDelta = 5f,
                        MaternalStressDelta = -10f,
                        DecisionTag = "WarmWelcomeBirth"
                    },
                    new PrenatalChoice
                    {
                        Id = "quiet_recovery",
                        Label = "Quiet hospital rest & careful pediatric monitoring",
                        OutcomeSummary = "Safe, calm transition into your first days of life.",
                        HealthDelta = 7f,
                        IntelligenceDelta = 1f,
                        EmotionalDelta = 4f,
                        MaternalHealthDelta = 10f,
                        MaternalStressDelta = -12f,
                        DecisionTag = "CarefulHospitalBirth"
                    }
                }
            });

            return list;
        }
    }
}
