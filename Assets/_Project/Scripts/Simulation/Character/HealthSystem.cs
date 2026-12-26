using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Character
{
    public enum IllnessType
    {
        None = 0,
        CommonCold = 1,
        ViralFever = 2,
        FoodPoisoning = 3,
        Exhaustion = 4,
        ChronicStress = 5
    }

    public sealed class HealthSystem
    {
        public float PhysicalHealth { get; private set; }
        public float Immunity { get; private set; }
        public IllnessType CurrentIllness { get; private set; }
        public int IllnessMinutesRemaining { get; private set; }

        public event Action<IllnessType> OnIllnessContracted;
        public event Action<IllnessType> OnIllnessRecovered;

        public HealthSystem()
        {
            PhysicalHealth = 92f;
            Immunity = 80f;
            CurrentIllness = IllnessType.None;
            IllnessMinutesRemaining = 0;
        }

        public float MovementSpeedMultiplier
        {
            get
            {
                if (CurrentIllness == IllnessType.ViralFever || CurrentIllness == IllnessType.FoodPoisoning)
                    return 0.65f;
                if (CurrentIllness == IllnessType.Exhaustion || CurrentIllness == IllnessType.CommonCold || CurrentIllness == IllnessType.ChronicStress)
                    return 0.82f;
                if (PhysicalHealth < 35f)
                    return 0.75f;
                return 1.0f;
            }
        }

        public float WorkAttendanceEfficiency
        {
            get
            {
                if (CurrentIllness == IllnessType.ViralFever || CurrentIllness == IllnessType.FoodPoisoning)
                    return 0.55f;
                if (CurrentIllness != IllnessType.None)
                    return 0.78f;
                if (PhysicalHealth < 40f)
                    return 0.72f;
                return 1.0f;
            }
        }

        public void TickHealth(int simMinutes, NeedsSystem needs, int ageYears, DeterministicRng rng)
        {
            if (simMinutes <= 0) return;
            float hours = simMinutes / 60f;

            // Fitness gradually bolsters immunity; old age gradually softens peak immunity
            float targetImmunity = 68f + needs.Fitness * 0.28f - (ageYears > 65 ? (ageYears - 65) * 0.45f : 0f);
            if (targetImmunity < 35f) targetImmunity = 35f;
            if (targetImmunity > 98f) targetImmunity = 98f;
            Immunity = Immunity + (targetImmunity - Immunity) * Math.Min(1f, 0.04f * hours);

            // Severe unmet needs or sustained burnout erode physical health
            float delta = 0f;
            if (needs.Hunger <= 5f) delta -= 3.5f * hours;
            if (needs.Thirst <= 5f) delta -= 4.5f * hours;
            if (needs.Sleep <= 5f) delta -= 1.8f * hours;
            if (needs.Stress >= 90f) delta -= 1.1f * hours;

            // Well-fed, clean, rested body recovers naturally
            if (needs.Hunger > 50f && needs.Thirst > 50f && needs.Energy > 45f && needs.Stress < 75f && CurrentIllness == IllnessType.None)
            {
                float ageFactor = ageYears > 65 ? 0.40f : 1.0f;
                delta += (1.1f + needs.Fitness * 0.005f) * ageFactor * hours;
            }

            if (CurrentIllness != IllnessType.None)
            {
                float illnessDrain = CurrentIllness == IllnessType.ViralFever ? 1.8f
                    : (CurrentIllness == IllnessType.ChronicStress ? 1.2f : 0.9f);
                delta -= illnessDrain * hours;
                IllnessMinutesRemaining -= simMinutes;
                if (IllnessMinutesRemaining <= 0)
                {
                    IllnessType cured = CurrentIllness;
                    CurrentIllness = IllnessType.None;
                    IllnessMinutesRemaining = 0;
                    if (OnIllnessRecovered != null) OnIllnessRecovered(cured);
                }
            }
            else
            {
                float riskPerHour = 0.0008f;
                if (needs.HasPoorHygiene) riskPerHour += 0.011f;
                if (needs.IsExhausted) riskPerHour += 0.009f;
                if (needs.Stress >= 85f) riskPerHour += 0.014f;
                if (needs.MentalWellbeing < 25f) riskPerHour += 0.007f;
                if (ageYears >= 66) riskPerHour += 0.004f;

                if (rng.Chance(riskPerHour * hours * (1.2f - Immunity / 120f)))
                {
                    IllnessType roll = needs.Stress >= 85f ? IllnessType.ChronicStress
                        : (needs.HasPoorHygiene ? IllnessType.FoodPoisoning
                        : (needs.IsExhausted ? IllnessType.Exhaustion : IllnessType.CommonCold));
                    ContractIllness(roll, rng.Range(12, 36) * 60);
                }
            }

            PhysicalHealth = Clamp(PhysicalHealth + delta);
        }

        public void ContractIllness(IllnessType illness, int durationMinutes)
        {
            if (illness == IllnessType.None) return;
            CurrentIllness = illness;
            IllnessMinutesRemaining = durationMinutes;
            if (OnIllnessContracted != null) OnIllnessContracted(illness);
        }

        public void ModifyHealth(float delta)
        {
            PhysicalHealth = Clamp(PhysicalHealth + delta);
        }

        public void TreatAtHospital(bool fullCure)
        {
            PhysicalHealth = Clamp(PhysicalHealth + (fullCure ? 32f : 16f));
            if (fullCure && CurrentIllness != IllnessType.None)
            {
                IllnessType cured = CurrentIllness;
                CurrentIllness = IllnessType.None;
                IllnessMinutesRemaining = 0;
                if (OnIllnessRecovered != null) OnIllnessRecovered(cured);
            }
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
            d["physicalHealth"] = PhysicalHealth;
            d["immunity"] = Immunity;
            d["illness"] = (int)CurrentIllness;
            d["illnessMinutesRemaining"] = IllnessMinutesRemaining;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            PhysicalHealth = JsonCodec.GetFloat(d, "physicalHealth", 90f);
            Immunity = JsonCodec.GetFloat(d, "immunity", 80f);
            CurrentIllness = (IllnessType)JsonCodec.GetInt(d, "illness", 0);
            IllnessMinutesRemaining = JsonCodec.GetInt(d, "illnessMinutesRemaining", 0);
        }
    }
}
