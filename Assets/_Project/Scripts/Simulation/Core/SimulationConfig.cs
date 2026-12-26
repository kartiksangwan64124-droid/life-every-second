using System;

namespace LifeEverySecond.Simulation.Core
{
    public enum StartingLifeMode
    {
        FromConception = 0,
        MvpAgeTen = 1
    }

    [Serializable]
    public sealed class SimulationConfig
    {
        /// <summary>Fixed real-time step for deterministic simulation ticks (5 ticks/sec).</summary>
        public float FixedTickRealSeconds = 0.2f;

        /// <summary>At 1x speed, each real second advances 1 simulated minute (0.2 sim mins per 0.2s tick).</summary>
        public float SimMinutesPerRealSecondAt1x = 1.0f;

        public int DaysPerMonth = 30;
        public int MonthsPerYear = 12;

        /// <summary>Default starting year in Navjeevan City.</summary>
        public int StartCalendarYear = 2016;

        /// <summary>Annual base inflation rate (e.g. 5% per game year).</summary>
        public float AnnualInflationRate = 0.05f;

        /// <summary>NPC simulation tier radii (in meters from player).</summary>
        public float FullSimulationRadiusMeters = 35f;
        public float SimplifiedSimulationRadiusMeters = 90f;

        /// <summary>Configurable physiological & psychological balance rates.</summary>
        public float NeedDrainMultiplier = 1.0f;
        public float StressGainMultiplier = 1.0f;
        public float FitnessDecayPerDay = 0.35f;

        /// <summary>Economy & lifecycle balance settings.</summary>
        public float BaseApartmentRentINR = 6500f;
        public float BaseVillaPurchaseINR = 280000f;
        public float CollegeTuitionPerYearINR = 14000f;
        public int RetirementAgeYears = 62;

        public static SimulationConfig CreateDefault()
        {
            return new SimulationConfig();
        }
    }
}
