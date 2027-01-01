using System;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace DualSeasons
{
    public enum SeasonComboStatus
    {
        Disabled,
        DoubleWinter,
        DoubleSummer,
        Neutralized,
        Neutral
    }

    public static class ThermalCalculator
    {
        private static float cachedSReal;
        private static Season cachedRealSeason = Season.Spring;
        private static bool initialized;

        public static float CachedSReal
        {
            get
            {
                if (!initialized)
                {
                    Recache();
                }

                return cachedSReal;
            }
        }

        public static Season CachedRealSeason
        {
            get
            {
                if (!initialized)
                {
                    Recache();
                }

                return cachedRealSeason;
            }
        }

        public static void Recache()
        {
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            DateTime realDate = DualSeasonsClock.GetEffectiveRealDate(out _);

            if (settings != null && settings.OverrideRealMonth)
            {
                int month = settings.FixedRealMonth;
                if (month < 1) month = 1;
                if (month > 12) month = 12;
                realDate = new DateTime(realDate.Year, month, 15);
            }

            int daysInYear = DateTime.IsLeapYear(realDate.Year) ? 366 : 365;
            int dayOfYear = realDate.DayOfYear;

            // Peak summer solstice in Northern Hemisphere: June 21 (~day 172), or +28 days lag (~July 19, day 200)
            int peakDay = (settings != null && settings.UseThermalLag) ? 200 : 172;
            if (DateTime.IsLeapYear(realDate.Year))
            {
                peakDay += 1;
            }

            double phase = 2.0 * Math.PI * (dayOfYear - peakDay) / daysInYear;
            float sReal = (float)Math.Cos(phase);
            float slope = (float)(-Math.Sin(phase));

            if (settings != null && settings.RealHemisphere == RealHemisphereMode.South)
            {
                sReal = -sReal;
                slope = -slope;
            }

            if (sReal < -1f) sReal = -1f;
            if (sReal > 1f) sReal = 1f;

            cachedSReal = sReal;

            if (sReal >= 0.35f)
            {
                cachedRealSeason = Season.Summer;
            }
            else if (sReal <= -0.35f)
            {
                cachedRealSeason = Season.Winter;
            }
            else
            {
                cachedRealSeason = slope >= 0f ? Season.Spring : Season.Fall;
            }

            initialized = true;
        }

        // Fast, allocation-free, no DateTime calls. Safe for GenTemperature postfix.
        public static float GetExtraOffsetForTile(PlanetTile tile)
        {
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            if (settings == null || !settings.EnableCombinedTemperature || !tile.Valid)
            {
                return 0f;
            }

            if (!initialized)
            {
                Recache();
            }

            if (settings.ThermalMode == ThermalCalculationMode.ProportionalToBiome)
            {
                float biomeAmplitude = GenTemperature.SeasonalShiftAmplitudeAt(tile);
                return settings.IntensityMultiplier * cachedSReal * biomeAmplitude;
            }

            return settings.IntensityMultiplier * cachedSReal * settings.FixedMaxDegrees;
        }

        public static SeasonComboStatus GetSeasonComboStatus(Map map, out Season gameSeason)
        {
            gameSeason = map != null ? GenLocalDate.Season(map) : Season.Undefined;
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            if (settings == null || !settings.EnableCombinedTemperature)
            {
                return SeasonComboStatus.Disabled;
            }

            Season realSeason = CachedRealSeason;
            bool gameWinter = gameSeason == Season.Winter || gameSeason == Season.PermanentWinter;
            bool gameSummer = gameSeason == Season.Summer || gameSeason == Season.PermanentSummer;
            bool realWinter = realSeason == Season.Winter;
            bool realSummer = realSeason == Season.Summer;

            if (gameWinter && realWinter)
            {
                return SeasonComboStatus.DoubleWinter;
            }

            if (gameSummer && realSummer)
            {
                return SeasonComboStatus.DoubleSummer;
            }

            if ((gameWinter && realSummer) || (gameSummer && realWinter))
            {
                return SeasonComboStatus.Neutralized;
            }

            return SeasonComboStatus.Neutral;
        }

        public static string GetStatusLabelKey(SeasonComboStatus status)
        {
            switch (status)
            {
                case SeasonComboStatus.Disabled:
                    return "DualSeasons_ThermalStatus_Disabled";
                case SeasonComboStatus.DoubleWinter:
                    return "DualSeasons_ThermalStatus_DoubleWinter";
                case SeasonComboStatus.DoubleSummer:
                    return "DualSeasons_ThermalStatus_DoubleSummer";
                case SeasonComboStatus.Neutralized:
                    return "DualSeasons_ThermalStatus_Neutralized";
                default:
                    return "DualSeasons_ThermalStatus_Neutral";
            }
        }
    }
}
