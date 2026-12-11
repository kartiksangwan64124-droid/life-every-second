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
                Description = "Two family histories converge. Baseline genetics and family environment begin forming your story.",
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
                        EmotionalDelta = 8f
                    },
                    new PrenatalChoice
                    {
                        Id = "busy_home",
                        Label = "Fast-paced, ambitious household",
                        OutcomeSummary = "Early mental stimulation and resilience.",
                        HealthDelta = 1f,
                        IntelligenceDelta = 6f,
                        EmotionalDelta = 2f
                    }
                }
            });

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.EmbryonicDevelopment,
                Title = "Embryonic Development (Weeks 3–8)",
                Description = "Vital organs, heartbeat, and neural tube take shape. Maternal nutrition and rest are crucial.",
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
                        EmotionalDelta = 3f
                    },
                    new PrenatalChoice
                    {
                        Id = "overwork_stress",
                        Label = "Tight finances & skipped checkups",
                        OutcomeSummary = "Born resilient under pressure, slightly lower starting stamina.",
                        HealthDelta = -4f,
                        IntelligenceDelta = 1f,
                        EmotionalDelta = -2f
                    }
                }
            });

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.FetalDevelopment,
                Title = "Fetal Development (Weeks 9–38)",
                Description = "Senses awaken—hearing voices, music, and rhythms of Navjeevan City outside.",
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
                        EmotionalDelta = 6f
                    },
                    new PrenatalChoice
                    {
                        Id = "quiet_rest",
                        Label = "Deep rest and peaceful walks in the park",
                        OutcomeSummary = "Calm temperament and strong baseline health.",
                        HealthDelta = 7f,
                        IntelligenceDelta = 2f,
                        EmotionalDelta = 5f
                    }
                }
            });

            list.Add(new PrenatalPhaseInfo
            {
                Stage = LifeStage.Birth,
                Title = "Birth at Navjeevan General Hospital",
                Description = "You take your first breath. Your parents hold you for the very first time.",
                DurationWeeks = 1,
                Choices = new List<PrenatalChoice>
                {
                    new PrenatalChoice
                    {
                        Id = "welcome_celebration",
                        Label = "Warm family welcome",
                        OutcomeSummary = "You enter the world surrounded by family love.",
                        HealthDelta = 3f,
                        IntelligenceDelta = 2f,
                        EmotionalDelta = 8f
                    }
                }
            });

            return list;
        }
    }
}
