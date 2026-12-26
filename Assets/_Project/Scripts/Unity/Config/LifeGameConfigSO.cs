using UnityEngine;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Unity.Config
{
    [CreateAssetMenu(fileName = "LifeGameConfig", menuName = "LIFE/Game Config")]
    public class LifeGameConfigSO : ScriptableObject
    {
        [Header("Simulation Clock")]
        public float fixedTickRealSeconds = 0.2f;
        public float simMinutesPerRealSecondAt1x = 1.0f;
        public int startCalendarYear = 2016;
        public float annualInflationRate = 0.05f;

        [Header("NPC Simulation Tiers")]
        public float fullSimulationRadiusMeters = 35f;
        public float simplifiedSimulationRadiusMeters = 90f;

        [Header("Needs & Health Balance")]
        public float needDrainMultiplier = 1.0f;
        public float stressGainMultiplier = 1.0f;
        public float fitnessDecayPerDay = 0.35f;

        [Header("Economy & Lifecycle Balance")]
        public float baseApartmentRentINR = 6500f;
        public float baseVillaPurchaseINR = 280000f;
        public float collegeTuitionPerYearINR = 14000f;
        public int retirementAgeYears = 62;

        public SimulationConfig ToSimulationConfig()
        {
            return new SimulationConfig
            {
                FixedTickRealSeconds = fixedTickRealSeconds,
                SimMinutesPerRealSecondAt1x = simMinutesPerRealSecondAt1x,
                StartCalendarYear = startCalendarYear,
                AnnualInflationRate = annualInflationRate,
                FullSimulationRadiusMeters = fullSimulationRadiusMeters,
                SimplifiedSimulationRadiusMeters = simplifiedSimulationRadiusMeters,
                NeedDrainMultiplier = needDrainMultiplier,
                StressGainMultiplier = stressGainMultiplier,
                FitnessDecayPerDay = fitnessDecayPerDay,
                BaseApartmentRentINR = baseApartmentRentINR,
                BaseVillaPurchaseINR = baseVillaPurchaseINR,
                CollegeTuitionPerYearINR = collegeTuitionPerYearINR,
                RetirementAgeYears = retirementAgeYears
            };
        }
    }
}
