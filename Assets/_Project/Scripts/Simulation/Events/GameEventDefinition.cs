using System.Collections.Generic;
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
        Celebration = 7
    }

    public sealed class EventChoiceOption
    {
        public string Id;
        public string Label;
        public float CashDelta;
        public float HealthDelta;
        public float EnergyDelta;
        public float MoodDelta;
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
        public float BaseProbability;
        public int CooldownDays;
        public List<EventChoiceOption> Choices;
    }
}
