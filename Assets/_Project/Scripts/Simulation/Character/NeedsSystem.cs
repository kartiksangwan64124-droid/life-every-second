using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Character
{
    public sealed class NeedsSystem
    {
        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        public float Energy { get; private set; }
        public float Sleep { get; private set; }
        public float Hygiene { get; private set; }
        public float MentalWellbeing { get; private set; }
        public float SocialConnection { get; private set; }

        public NeedsSystem()
        {
            Hunger = 82f;
            Thirst = 85f;
            Energy = 88f;
            Sleep = 86f;
            Hygiene = 85f;
            MentalWellbeing = 78f;
            SocialConnection = 72f;
        }

        public bool IsHungry { get { return Hunger < 30f; } }
        public bool IsThirsty { get { return Thirst < 30f; } }
        public bool IsExhausted { get { return Energy < 20f || Sleep < 20f; } }
        public bool HasPoorHygiene { get { return Hygiene < 30f; } }
        public bool IsSociallyIsolated { get { return SocialConnection < 25f; } }

        /// <summary>
        /// Poor hygiene reduces positive NPC impression during social encounters.
        /// </summary>
        public float GetSocialImpressionModifier()
        {
            if (Hygiene < 20f) return -0.4f;
            if (Hygiene < 35f) return -0.15f;
            if (Hygiene > 80f) return 0.1f;
            return 0f;
        }

        public void TickNeeds(int simMinutes, bool isSleeping, bool isRunning)
        {
            if (simMinutes <= 0) return;
            float hours = simMinutes / 60f;

            if (isSleeping)
            {
                Hunger = Clamp(Hunger - 2.2f * hours);
                Thirst = Clamp(Thirst - 2.6f * hours);
                Energy = Clamp(Energy + 13.5f * hours);
                Sleep = Clamp(Sleep + 14.5f * hours);
                Hygiene = Clamp(Hygiene - 0.8f * hours);
                MentalWellbeing = Clamp(MentalWellbeing + 1.4f * hours);
                SocialConnection = Clamp(SocialConnection - 0.6f * hours);
            }
            else
            {
                float exertion = isRunning ? 1.55f : 1.0f;
                Hunger = Clamp(Hunger - 4.0f * exertion * hours);
                Thirst = Clamp(Thirst - 5.2f * exertion * hours);
                Energy = Clamp(Energy - 3.6f * exertion * hours);
                Sleep = Clamp(Sleep - 4.2f * hours);
                Hygiene = Clamp(Hygiene - 2.1f * exertion * hours);
                SocialConnection = Clamp(SocialConnection - 1.8f * hours);

                float mentalDelta = -0.35f;
                if (IsSociallyIsolated) mentalDelta -= 1.8f;
                if (IsHungry || IsExhausted) mentalDelta -= 1.4f;
                if (HasPoorHygiene) mentalDelta -= 0.7f;
                MentalWellbeing = Clamp(MentalWellbeing + mentalDelta * hours);
            }
        }

        public void ApplyDeltas(
            float hunger = 0f,
            float thirst = 0f,
            float energy = 0f,
            float sleep = 0f,
            float hygiene = 0f,
            float mental = 0f,
            float social = 0f)
        {
            Hunger = Clamp(Hunger + hunger);
            Thirst = Clamp(Thirst + thirst);
            Energy = Clamp(Energy + energy);
            Sleep = Clamp(Sleep + sleep);
            Hygiene = Clamp(Hygiene + hygiene);
            MentalWellbeing = Clamp(MentalWellbeing + mental);
            SocialConnection = Clamp(SocialConnection + social);
        }

        private static float Clamp(float v)
        {
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["hunger"] = Hunger;
            d["thirst"] = Thirst;
            d["energy"] = Energy;
            d["sleep"] = Sleep;
            d["hygiene"] = Hygiene;
            d["mental"] = MentalWellbeing;
            d["social"] = SocialConnection;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            Hunger = JsonCodec.GetFloat(d, "hunger", 80f);
            Thirst = JsonCodec.GetFloat(d, "thirst", 80f);
            Energy = JsonCodec.GetFloat(d, "energy", 85f);
            Sleep = JsonCodec.GetFloat(d, "sleep", 85f);
            Hygiene = JsonCodec.GetFloat(d, "hygiene", 85f);
            MentalWellbeing = JsonCodec.GetFloat(d, "mental", 75f);
            SocialConnection = JsonCodec.GetFloat(d, "social", 70f);
        }
    }
}
