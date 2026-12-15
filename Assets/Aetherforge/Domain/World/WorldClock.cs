using System;
using System.Globalization;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.World
{
    public enum DayPeriod { Night, Dawn, Day, Dusk }

    /// <summary>
    /// The one time of the world. The sky, the lanterns, the residents, the greetings, fishing and the HUD all read it;
    /// none keeps a clock of its own.
    /// </summary>
    public sealed class WorldClock
    {
        public const int StartHour = 8;
        private const float MinutesPerDay = 24f * 60f;

        private float _minute = StartHour * 60f;

        /// <param name="minutesPerRealSecond">Game minutes passing in one real second.</param>
        public WorldClock(float minutesPerRealSecond = 0.6f) => Rate = minutesPerRealSecond;

        public float Rate { get; set; }
        public bool Paused { get; set; }

        /// <summary>
        /// When set, the world shows the player's own local time: night in Bethel when it is night at home.
        /// The rate is then ignored. Left empty, the day runs at <see cref="Rate"/> (tests and captures).
        /// </summary>
        public Func<DateTime> RealTime { get; set; }
        public int Day { get; set; } = 1;

        public float MinuteOfDay
        {
            get => _minute;
            set => _minute = float.IsNaN(value) || float.IsInfinity(value) ? StartHour * 60f : ((value % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
        }

        public int Hour => (int)(_minute / 60f);
        public int Minute => (int)(_minute % 60f);
        public float HourOfDay => _minute / 60f;
        public string Time => Hour.ToString("00", CultureInfo.InvariantCulture) + ":" + Minute.ToString("00", CultureInfo.InvariantCulture);

        /// <summary>Degrees above the horizon: 70 at noon, -70 at midnight.</summary>
        public float SunElevation => 70f * (float)Math.Sin(2.0 * Math.PI * (HourOfDay - 6.0) / 24.0);
        /// <summary>Degrees around the vertical, east at dawn, west at dusk.</summary>
        public float SunAzimuth => 90f + 180f * (HourOfDay - 6f) / 12f;

        public DayPeriod Period
        {
            get
            {
                float h = HourOfDay;
                if (h < 5f || h >= 20.5f) return DayPeriod.Night;
                if (h < 8f) return DayPeriod.Dawn;
                if (h < 18f) return DayPeriod.Day;
                return DayPeriod.Dusk;
            }
        }

        public event Action<int> HourChanged;

        public void Advance(float realSeconds)
        {
            if (Paused || !(realSeconds > 0f)) return;
            int hour = Hour;
            if (RealTime != null)
            {
                float now = LocalMinute();
                if (now < _minute - 12f * 60f) Day++;
                _minute = now;
                if (Hour != hour) HourChanged?.Invoke(Hour);
                return;
            }
            float next = _minute + realSeconds * Rate;
            while (next >= MinutesPerDay)
            {
                next -= MinutesPerDay;
                Day++;
            }
            _minute = next;
            if (Hour != hour) HourChanged?.Invoke(Hour);
        }

        public void WriteTo(SaveData data)
        {
            data.Day = Day;
            data.MinuteOfDay = _minute;
        }

        public void ReadFrom(SaveData data)
        {
            Day = data.Day >= 1 ? data.Day : 1;
            MinuteOfDay = data.MinuteOfDay;
            if (data.Day < 1) MinuteOfDay = StartHour * 60f;
            if (RealTime != null) _minute = LocalMinute();
        }

        private float LocalMinute()
        {
            DateTime now = RealTime();
            return now.Hour * 60f + now.Minute + now.Second / 60f;
        }
    }
}
