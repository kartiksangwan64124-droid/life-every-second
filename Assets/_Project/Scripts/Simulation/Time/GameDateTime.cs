using System;

namespace LifeEverySecond.Simulation.Time
{
    public enum Season
    {
        Winter = 0,
        Spring = 1,
        Summer = 2,
        Monsoon = 3,
        Autumn = 4
    }

    public enum GameDayOfWeek
    {
        Monday = 0,
        Tuesday = 1,
        Wednesday = 2,
        Thursday = 3,
        Friday = 4,
        Saturday = 5,
        Sunday = 6
    }

    [Serializable]
    public struct GameDateTime
    {
        public int Year;
        public int Month;  // 1..12
        public int Day;    // 1..30
        public int Hour;   // 0..23
        public int Minute; // 0..59

        public GameDateTime(int year, int month, int day, int hour, int minute)
        {
            Year = year;
            Month = month;
            Day = day;
            Hour = hour;
            Minute = minute;
        }

        public long ToTotalMinutes(int daysPerMonth = 30, int monthsPerYear = 12)
        {
            long totalDays = (long)(Year - 1) * monthsPerYear * daysPerMonth
                           + (long)(Month - 1) * daysPerMonth
                           + (Day - 1);
            return totalDays * 1440L + Hour * 60L + Minute;
        }

        public GameDayOfWeek GetDayOfWeek(int daysPerMonth = 30, int monthsPerYear = 12)
        {
            long totalDays = (long)(Year - 1) * monthsPerYear * daysPerMonth
                           + (long)(Month - 1) * daysPerMonth
                           + (Day - 1);
            int idx = (int)(totalDays % 7);
            if (idx < 0) idx += 7;
            return (GameDayOfWeek)idx;
        }

        public Season GetSeason()
        {
            if (Month == 12 || Month == 1 || Month == 2) return Season.Winter;
            if (Month == 3 || Month == 4) return Season.Spring;
            if (Month == 5 || Month == 6) return Season.Summer;
            if (Month >= 7 && Month <= 9) return Season.Monsoon;
            return Season.Autumn;
        }

        public bool IsWeekend(int daysPerMonth = 30, int monthsPerYear = 12)
        {
            GameDayOfWeek dow = GetDayOfWeek(daysPerMonth, monthsPerYear);
            return dow == GameDayOfWeek.Sunday;
        }

        public float NormalizedTimeOfDay
        {
            get { return (Hour * 60f + Minute) / 1440f; }
        }

        public string FormatClock()
        {
            string ampm = Hour >= 12 ? "PM" : "AM";
            int dispHour = Hour % 12;
            if (dispHour == 0) dispHour = 12;
            return string.Format("{0:00}:{1:00} {2}", dispHour, Minute, ampm);
        }

        public string FormatDate()
        {
            return string.Format("{0:00}/{1:00}/{2}", Day, Month, Year);
        }

        public override string ToString()
        {
            return string.Format("{0} {1} ({2})", FormatDate(), FormatClock(), GetSeason());
        }
    }
}
