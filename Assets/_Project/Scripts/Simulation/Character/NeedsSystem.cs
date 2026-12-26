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
        public float Stress { get; private set; }
        public float Fitness { get; private set; }

        public NeedsSystem()
        {
            Hunger = 82f;
            Thirst = 85f;
            Energy = 88f;
            Sleep = 86f;
            Hygiene = 85f;
            MentalWellbeing = 78f;
            SocialConnection = 72f;
            Stress = 16f;
            Fitness = 65f;
        }

        public bool IsHungry { get { return Hunger < 30f; } }
        public bool IsThirsty { get { return Thirst < 30f; } }
        public bool IsExhausted { get { return Energy < 20f || Sleep < 20f; } }
        public bool HasPoorHygiene { get { return Hygiene < 30f; } }
        public bool IsSociallyIsolated { get { return SocialConnection < 25f; } }
        public bool IsHighStress { get { return Stress >= 75f; } }

        /// <summary>
        /// Poor hygiene and extreme stress reduce positive NPC impression during social encounters.
        /// </summary>
        public float GetSocialImpressionModifier()
        {
            float mod = 0f;
            if (Hygiene < 20f) mod -= 0.40f;
            else if (Hygiene < 35f) mod -= 0.15f;
            else if (Hygiene > 80f) mod += 0.10f;

            if (Stress > 80f) mod -= 0.15f;
            if (MentalWellbeing > 80f) mod += 0.08f;
            return mod;
        }

        /// <summary>
        /// Connects energy, sleep, mood, and stress to study/work effectiveness.
        /// </summary>
        public float GetProductivityMultiplier()
        {
            float mult = 1.0f;
            if (Energy < 25f) mult -= 0.28f;
            else if (Energy < 45f) mult -= 0.12f;
            else if (Energy > 80f) mult += 0.08f;

            if (Stress > 80f) mult -= 0.24f;
            else if (Stress > 60f) mult -= 0.10f;

            if (MentalWellbeing > 75f) mult += 0.08f;
            else if (MentalWellbeing < 25f) mult -= 0.15f;

            if (Hunger < 20f || Thirst < 20f) mult -= 0.12f;

            if (mult < 0.45f) return 0.45f;
            if (mult > 1.25f) return 1.25f;
            return mult;
        }

        /// <summary>
        /// Connects energy, fitness, and age mobility into physical traversal speed.
        /// </summary>
        public float GetMovementSpeedModifier(int ageYears)
        {
            float mod = 1.0f;
            if (Energy < 18f) mod *= 0.78f;
            else if (Energy < 35f) mod *= 0.90f;

            if (Fitness >= 75f) mod *= 1.10f;
            else if (Fitness < 25f) mod *= 0.88f;

            if (ageYears >= 66)
            {
                float ageDrop = (ageYears - 65) * 0.008f;
                if (ageDrop > 0.25f) ageDrop = 0.25f;
                mod *= (1.0f - ageDrop);
            }
            return mod;
        }

        public void TickNeeds(int simMinutes, bool isSleeping, bool isRunning, SimulationConfig cfg = null, int ageYears = 10)
        {
            if (simMinutes <= 0) return;
            float hours = simMinutes / 60f;
            float rateMult = cfg != null ? cfg.NeedDrainMultiplier : 1.0f;
            float stressMult = cfg != null ? cfg.StressGainMultiplier : 1.0f;

            // Gentle care scaling in early childhood/infancy so player isn't unfairly punished
            float ageNeedScale = ageYears <= 2 ? 0.45f : (ageYears <= 5 ? 0.70f : 1.0f);

            if (isSleeping)
            {
                Hunger = Clamp(Hunger - 2.0f * rateMult * ageNeedScale * hours);
                Thirst = Clamp(Thirst - 2.4f * rateMult * ageNeedScale * hours);
                Energy = Clamp(Energy + 13.5f * hours);
                Sleep = Clamp(Sleep + 14.5f * hours);
                Hygiene = Clamp(Hygiene - 0.7f * rateMult * hours);
                MentalWellbeing = Clamp(MentalWellbeing + 1.6f * hours);
                SocialConnection = Clamp(SocialConnection - 0.5f * hours);
                Stress = Clamp(Stress - 4.2f * hours);
            }
            else
            {
                float exertion = isRunning ? 1.50f : 1.0f;
                float fitnessStaminaFactor = Fitness >= 70f ? 0.86f : (Fitness < 30f ? 1.15f : 1.0f);

                Hunger = Clamp(Hunger - 3.6f * exertion * rateMult * ageNeedScale * hours);
                Thirst = Clamp(Thirst - 4.6f * exertion * rateMult * ageNeedScale * hours);
                Energy = Clamp(Energy - 3.4f * exertion * fitnessStaminaFactor * rateMult * hours);
                Sleep = Clamp(Sleep - 4.1f * rateMult * hours);
                Hygiene = Clamp(Hygiene - 2.0f * exertion * rateMult * hours);
                SocialConnection = Clamp(SocialConnection - 1.6f * hours);

                float stressDelta = -0.35f;
                if (IsHungry || IsThirsty) stressDelta += 1.4f;
                if (IsExhausted) stressDelta += 1.8f;
                if (IsSociallyIsolated) stressDelta += 1.1f;
                if (HasPoorHygiene) stressDelta += 0.6f;
                if (isRunning)
                {
                    Fitness = Clamp(Fitness + 0.9f * hours);
                    stressDelta -= 0.4f;
                }
                else
                {
                    float decayPerHour = (cfg != null ? cfg.FitnessDecayPerDay : 0.35f) / 24f;
                    Fitness = Clamp(Fitness - decayPerHour * hours);
                }

                Stress = Clamp(Stress + stressDelta * stressMult * hours);

                float mentalDelta = -0.25f;
                if (IsSociallyIsolated) mentalDelta -= 1.6f;
                if (IsHungry || IsExhausted) mentalDelta -= 1.2f;
                if (HasPoorHygiene) mentalDelta -= 0.6f;
                if (IsHighStress) mentalDelta -= 1.5f;
                if (Fitness > 70f) mentalDelta += 0.4f;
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
            float social = 0f,
            float stress = 0f,
            float fitness = 0f)
        {
            Hunger = Clamp(Hunger + hunger);
            Thirst = Clamp(Thirst + thirst);
            Energy = Clamp(Energy + energy);
            Sleep = Clamp(Sleep + sleep);
            Hygiene = Clamp(Hygiene + hygiene);
            MentalWellbeing = Clamp(MentalWellbeing + mental);
            SocialConnection = Clamp(SocialConnection + social);
            Stress = Clamp(Stress + stress);
            Fitness = Clamp(Fitness + fitness);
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
            d["stress"] = Stress;
            d["fitness"] = Fitness;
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
            Stress = JsonCodec.GetFloat(d, "stress", 16f);
            Fitness = JsonCodec.GetFloat(d, "fitness", 65f);
        }
    }
}
