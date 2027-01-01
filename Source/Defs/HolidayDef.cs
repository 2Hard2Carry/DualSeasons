using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public enum RealDateType
    {
        Fixed,
        MovableXml,
        Thanksgiving
    }

    public class HolidayDef : Def
    {
        public Quadrum gameQuadrum = Quadrum.Aprimay;
        public int gameDay = 1; // 1..15
        public RealDateType realDateType = RealDateType.Fixed;
        public int realMonth = 1;
        public int realDay = 1;
        public string movableDatesDefName;
        public bool useComputusFallback;
        public bool defaultEnabled = true;
        public Type workerClass;
        public string summaryKey;
        public int sortOrder;
        public string iconPath;
        public Color accentColor = Color.white;
        public string shortLabel;

        [Unsaved(false)]
        private HolidayWorker workerInt;

        [Unsaved(false)]
        private MovableHolidayDatesDef movableDatesDefInt;

        [Unsaved(false)]
        private bool movableDatesLookedUp;

        [Unsaved(false)]
        private Texture2D iconInt;

        [Unsaved(false)]
        private bool iconLookedUp;

        public int RwDayOfYear1To60 => GetQuadrumIndex(gameQuadrum) * 15 + ClampDay(gameDay);

        public Texture2D Icon
        {
            get
            {
                if (!iconLookedUp)
                {
                    iconLookedUp = true;
                    if (!string.IsNullOrEmpty(iconPath))
                    {
                        iconInt = ContentFinder<Texture2D>.Get(iconPath, reportFailure: false);
                    }
                }

                return iconInt;
            }
        }

        public HolidayWorker Worker
        {
            get
            {
                if (workerInt == null && workerClass != null)
                {
                    workerInt = (HolidayWorker)Activator.CreateInstance(workerClass);
                }

                return workerInt;
            }
        }

        public static int GetQuadrumIndex(Quadrum q)
        {
            switch (q)
            {
                case Quadrum.Aprimay:
                    return 0;
                case Quadrum.Jugust:
                    return 1;
                case Quadrum.Septober:
                    return 2;
                case Quadrum.Decembary:
                    return 3;
                default:
                    return 0;
            }
        }

        private static int ClampDay(int d)
        {
            if (d < 1) return 1;
            if (d > 15) return 15;
            return d;
        }

        public bool TryGetRealDateForYear(int year, out DateTime date, out bool outOfXmlRange)
        {
            outOfXmlRange = false;
            date = default(DateTime);

            switch (realDateType)
            {
                case RealDateType.Fixed:
                {
                    int maxDay = DateTime.DaysInMonth(year, realMonth);
                    int clampedDay = realDay > maxDay ? maxDay : (realDay < 1 ? 1 : realDay);
                    date = new DateTime(year, realMonth, clampedDay);
                    return true;
                }

                case RealDateType.MovableXml:
                {
                    MovableHolidayDatesDef table = GetMovableDatesDef();
                    if (table != null && table.TryGetDateForYear(year, out date))
                    {
                        return true;
                    }

                    if (useComputusFallback)
                    {
                        date = ComputeEasterSunday(year);
                        return true;
                    }

                    outOfXmlRange = true;
                    return false;
                }

                case RealDateType.Thanksgiving:
                    date = ComputeFourthThursdayOfNovember(year);
                    return true;

                default:
                    return false;
            }
        }

        public string GetRwDateLabel()
        {
            return "DualSeasons_RwDateFormat".Translate(ClampDay(gameDay), gameQuadrum.Label());
        }

        private MovableHolidayDatesDef GetMovableDatesDef()
        {
            if (!movableDatesLookedUp)
            {
                movableDatesLookedUp = true;
                if (!string.IsNullOrEmpty(movableDatesDefName))
                {
                    movableDatesDefInt = DefDatabase<MovableHolidayDatesDef>.GetNamedSilentFail(movableDatesDefName);
                }
            }

            return movableDatesDefInt;
        }

        public static DateTime ComputeFourthThursdayOfNovember(int year)
        {
            DateTime nov1 = new DateTime(year, 11, 1);
            int daysUntilThursday = ((int)DayOfWeek.Thursday - (int)nov1.DayOfWeek + 7) % 7;
            int fourthThursday = 1 + daysUntilThursday + 21;
            return new DateTime(year, 11, fourthThursday);
        }

        // Anonymous Gregorian Computus algorithm (Western Easter Sunday).
        public static DateTime ComputeEasterSunday(int year)
        {
            int a = year % 19;
            int b = year / 100;
            int c = year % 100;
            int d = b / 4;
            int e = b % 4;
            int f = (b + 8) / 25;
            int g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30;
            int i = c / 4;
            int k = c % 4;
            int l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31;
            int day = ((h + l - 7 * m + 114) % 31) + 1;
            return new DateTime(year, month, day);
        }
    }
}
