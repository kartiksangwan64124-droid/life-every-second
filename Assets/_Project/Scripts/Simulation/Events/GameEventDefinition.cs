using System.Collections.Generic;
using LifeEverySecond.Simulation.Time;
using LifeEverySecond.Simulation.World;

namespace LifeEverySecond.Simulation.Events
{
    public enum EventCategory
    {
        Unexpected = 0,
        School = 1,
        Career = 2,
        Financial = 3,
        Family = 4,
        Friendship = 5,
        Health = 6,
        Celebration = 7,
        Lifecycle = 8,
        Weather = 9
    }

    public sealed class EventChoiceOption
    {
        public string Id;
        public string Label;
        public float CashDelta;
        public float HealthDelta;
        public float EnergyDelta;
        public float MoodDelta;
        public float StressDelta;
        public float FitnessDelta;
        public float IntelligenceDelta;
        public float CharismaDelta;
        public float DisciplineDelta;
        public float ReputationDelta;
        public string TargetNpcId;
        public float NpcTrustDelta;
        public float NpcAffectionDelta;
        public string OutcomeText;
        public string LongTermTag;
    }

    public sealed class GameEventDefinition
    {
        public string Id;
        public string Title;
        public string Description;
        public EventCategory Category;
        public int MinAge;
        public int MaxAge;
        public bool RestrictToLocation;
        public NavjeevanLocationId RequiredLocation;
        public float MaxHealthRequired; // <= 0 means ignored
        public string RequiredDecisionTag;
        public string BlockedByDecisionTag;
        public bool RestrictToSeason;
        public Season RequiredSeason;
        public bool RestrictToWeather;
        public WeatherType RequiredWeather;
        public float BaseProbability;
        public int CooldownDays;
        public int Priority;
        public List<EventChoiceOption> Choices;
    }
}
