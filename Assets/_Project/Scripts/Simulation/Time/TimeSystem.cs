using System;
using System.Collections.Generic;
using LifeEverySecond.Simulation.Core;

namespace LifeEverySecond.Simulation.Time
{
    public enum SimulationSpeed
    {
        Paused = 0,
        Normal1x = 1,
        Fast2x = 2,
        Faster5x = 5,
        Ultra10x = 10,
        FastForward60x = 60
    }

    public sealed class TimeSystem
    {
        private readonly SimulationConfig _config;
        private double _fractionalMinutes;

        public GameDateTime Current { get; private set; }
        public long TotalSimMinutes { get; private set; }
        public int TotalSimDays { get; private set; }
        public SimulationSpeed Speed { get; private set; }

        public event Action<GameDateTime> OnMinuteChanged;
        public event Action<GameDateTime> OnHourChanged;
        public event Action<GameDateTime> OnDayChanged;
        public event Action<Season> OnSeasonChanged;
        public event Action<int> OnYearChanged;

        public TimeSystem(SimulationConfig config, GameDateTime startDateTime)
        {
            _config = config;
            Current = startDateTime;
            TotalSimMinutes = startDateTime.ToTotalMinutes(_config.DaysPerMonth, _config.MonthsPerYear);
            TotalSimDays = (int)(TotalSimMinutes / 1440L);
            Speed = SimulationSpeed.Normal1x;
        }

        public void SetSpeed(SimulationSpeed speed)
        {
            Speed = speed;
        }

        public void TogglePause()
        {
            Speed = Speed == SimulationSpeed.Paused ? SimulationSpeed.Normal1x : SimulationSpeed.Paused;
        }

        public bool IsPaused
        {
            get { return Speed == SimulationSpeed.Paused; }
        }

        /// <summary>
        /// Advances time by a fixed real-time step (seconds). Returns simulated minutes elapsed this tick.
        /// </summary>
        public int AdvanceFixedRealStep(float fixedRealSeconds)
        {
            if (Speed == SimulationSpeed.Paused) return 0;

            double simMinutesDelta = fixedRealSeconds * _config.SimMinutesPerRealSecondAt1x * (int)Speed;
            return AdvanceBySimMinutes(simMinutesDelta);
        }

        /// <summary>
        /// Advances time directly by simulated minutes (used for sleeping, fast-forwarding, or tests).
        /// </summary>
        public int AdvanceBySimMinutes(double simMinutesDelta)
        {
            if (simMinutesDelta <= 0) return 0;
            _fractionalMinutes += simMinutesDelta;
            int wholeMinutes = (int)Math.Floor(_fractionalMinutes);
            if (wholeMinutes <= 0) return 0;
            _fractionalMinutes -= wholeMinutes;

            for (int i = 0; i < wholeMinutes; i++)
            {
                StepOneMinute();
            }
            return wholeMinutes;
        }

        private void StepOneMinute()
        {
            GameDateTime prev = Current;
            Season prevSeason = prev.GetSeason();

            int minute = prev.Minute + 1;
            int hour = prev.Hour;
            int day = prev.Day;
            int month = prev.Month;
            int year = prev.Year;

            bool hourChanged = false;
            bool dayChanged = false;
            bool yearChanged = false;

            if (minute >= 60)
            {
                minute = 0;
                hour++;
                hourChanged = true;
            }

            if (hour >= 24)
            {
                hour = 0;
                day++;
                dayChanged = true;
                TotalSimDays++;
            }

            if (day > _config.DaysPerMonth)
            {
                day = 1;
                month++;
            }

            if (month > _config.MonthsPerYear)
            {
                month = 1;
                year++;
                yearChanged = true;
            }

            Current = new GameDateTime(year, month, day, hour, minute);
            TotalSimMinutes++;

            if (OnMinuteChanged != null) OnMinuteChanged(Current);
            if (hourChanged && OnHourChanged != null) OnHourChanged(Current);
            if (dayChanged && OnDayChanged != null) OnDayChanged(Current);

            Season newSeason = Current.GetSeason();
            if (newSeason != prevSeason && OnSeasonChanged != null) OnSeasonChanged(newSeason);
            if (yearChanged && OnYearChanged != null) OnYearChanged(year);
        }

        public Dictionary<string, object> ToDict()
        {
            var d = new Dictionary<string, object>();
            d["year"] = Current.Year;
            d["month"] = Current.Month;
            d["day"] = Current.Day;
            d["hour"] = Current.Hour;
            d["minute"] = Current.Minute;
            d["totalSimMinutes"] = TotalSimMinutes;
            d["totalSimDays"] = TotalSimDays;
            d["speed"] = (int)Speed;
            return d;
        }

        public void LoadFromDict(Dictionary<string, object> d)
        {
            if (d == null) return;
            Current = new GameDateTime(
                JsonCodec.GetInt(d, "year", 2016),
                JsonCodec.GetInt(d, "month", 1),
                JsonCodec.GetInt(d, "day", 1),
                JsonCodec.GetInt(d, "hour", 7),
                JsonCodec.GetInt(d, "minute", 0)
            );
            TotalSimMinutes = JsonCodec.GetLong(d, "totalSimMinutes", Current.ToTotalMinutes());
            TotalSimDays = JsonCodec.GetInt(d, "totalSimDays", (int)(TotalSimMinutes / 1440L));
            Speed = (SimulationSpeed)JsonCodec.GetInt(d, "speed", (int)SimulationSpeed.Normal1x);
            _fractionalMinutes = 0;
        }
    }
}
