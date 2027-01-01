using System;
using System.Globalization;
using Verse;

namespace DualSeasons
{
    public static class DualSeasonsClock
    {
        private static DateTime cachedLocalDate = DateTime.Today;
        private static bool initialized;

        public static DateTime CachedLocalDate
        {
            get
            {
                if (!initialized)
                {
                    RefreshRealDateNow();
                }

                return cachedLocalDate;
            }
        }

        // Called only on the three approved triggers:
        // 1) StartedNewGame / LoadedGame
        // 2) Entering an in-game day matching an active holiday
        // 3) Periodic 3-game-day (180,000 ticks) refresh
        public static void RefreshRealDateNow()
        {
            cachedLocalDate = DateTime.Today;
            initialized = true;
        }

        public static DateTime GetEffectiveRealDate(out bool isSimulated)
        {
            isSimulated = false;
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            if (settings != null && !string.IsNullOrWhiteSpace(settings.DebugSimulatedDate))
            {
                if (TryParseIsoDate(settings.DebugSimulatedDate, out DateTime simulated))
                {
                    isSimulated = true;
                    return simulated;
                }
            }

            return CachedLocalDate;
        }

        public static bool TryParseIsoDate(string raw, out DateTime parsed)
        {
            parsed = default(DateTime);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            return DateTime.TryParseExact(
                raw.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsed);
        }
    }
}
