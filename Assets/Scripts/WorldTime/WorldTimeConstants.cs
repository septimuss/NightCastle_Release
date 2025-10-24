using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTime
{
    public static class WorldTimeConstants
    {
        public const int MinutesInDay = 1440;
        public const int MorningHour = 6;
        public const int DaybreakHour = 7;
        public const int NoonHour = 12;
        public const int AfternoonHour = 17;
        public const int EveningHour = 18;
        public const int NightHour = 21;
        public const int MidnightHour = 0;
        public const float MorningWeight = 0.5f;
        public const float DaybreakWeight = 0.3f;
        public const float NoonWeight = 0.1f;
        public const float AfternoonWeight = 0.3f;
        public const float EveningWeight = 0.5f;
        public const float NightWeight = 0.7f;
        public const float MidnightWeight = 0.9f;
    }
    public enum ETimeZone
    {
        morning,
        daybreak,
        noon,
        afternoon,
        evening,
        night,
        midnight,
        revive,
        sunrise,
        sunset,
    }
}
