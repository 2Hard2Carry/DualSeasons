using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public class GameComponent_DualSeasons : GameComponent
    {
        private const int PeriodicRefreshIntervalTicks = 180000; // 3 in-game days
        private const int DayCheckIntervalTicks = 250;
        private const int DeferredRetryIntervalTicks = 2500; // ~1 in-game hour

        private HashSet<string> celebratedKeys = new HashSet<string>();
        private int aprilFoolsResolveTick = -1;
        private Quest aprilFoolsDecoyQuest;
        private string pendingAprilFoolsComposition;
        private string pendingAprilFoolsColonyName;
        private int pendingAprilFoolsTotalCount;
        private Faction pendingAprilFoolsFaction;
        private int legacyAprilFoolsEnemyCount;
        private int legacyAprilFoolsPoints;
        private HashSet<string> deferredHolidayDefNames = new HashSet<string>();

        private int lastCheckedGameDay = -1;
        private int lastPeriodicRefreshTick = -1;
        private int nextDayCheckTick;
        private int nextDeferredRetryTick;

        public GameComponent_DualSeasons(Game game)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref celebratedKeys, "celebratedKeys", LookMode.Value);
            Scribe_Values.Look(ref aprilFoolsResolveTick, "aprilFoolsResolveTick", -1);
            Scribe_References.Look(ref aprilFoolsDecoyQuest, "aprilFoolsDecoyQuest");
            Scribe_Values.Look(ref pendingAprilFoolsComposition, "pendingAprilFoolsComposition");
            Scribe_Values.Look(ref pendingAprilFoolsColonyName, "pendingAprilFoolsColonyName");
            Scribe_Values.Look(ref pendingAprilFoolsTotalCount, "pendingAprilFoolsTotalCount", 0);
            Scribe_References.Look(ref pendingAprilFoolsFaction, "pendingAprilFoolsFaction");
            Scribe_Collections.Look(ref deferredHolidayDefNames, "deferredHolidayDefNames", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Values.Look(ref legacyAprilFoolsEnemyCount, "pendingAprilFoolsEnemyCount", 0);
                Scribe_Values.Look(ref legacyAprilFoolsPoints, "pendingAprilFoolsPoints", 0);
            }
            else if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (aprilFoolsResolveTick > 0 && string.IsNullOrEmpty(pendingAprilFoolsComposition))
                {
                    if (pendingAprilFoolsTotalCount <= 0 && legacyAprilFoolsEnemyCount > 0)
                    {
                        pendingAprilFoolsTotalCount = legacyAprilFoolsEnemyCount;
                    }

                    pendingAprilFoolsComposition = HolidayWorker_AprilFools.BuildLegacyFallbackComposition(
                        pendingAprilFoolsFaction,
                        pendingAprilFoolsTotalCount,
                        legacyAprilFoolsPoints,
                        out int migratedTotal);
                    if (migratedTotal > 0)
                    {
                        pendingAprilFoolsTotalCount = migratedTotal;
                    }
                }

                if (aprilFoolsResolveTick > 0 && string.IsNullOrEmpty(pendingAprilFoolsColonyName))
                {
                    pendingAprilFoolsColonyName = HolidayWorker_AprilFools.ResolveTargetColonyName(Find.AnyPlayerHomeMap);
                }

                legacyAprilFoolsEnemyCount = 0;
                legacyAprilFoolsPoints = 0;
            }

            if (celebratedKeys == null)
            {
                celebratedKeys = new HashSet<string>();
            }

            if (deferredHolidayDefNames == null)
            {
                deferredHolidayDefNames = new HashSet<string>();
            }
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            OnSessionEntered();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            OnSessionEntered();
        }

        private void OnSessionEntered()
        {
            // Trigger 1: refresh real local date on game start / load
            DualSeasonsClock.RefreshRealDateNow();
            ThermalCalculator.Recache();

            int now = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            lastPeriodicRefreshTick = now;
            nextDayCheckTick = now + DayCheckIntervalTicks;
            nextDeferredRetryTick = now + DeferredRetryIntervalTicks;

            Map map = Find.AnyPlayerHomeMap;
            lastCheckedGameDay = map != null ? GetRwDay1To60(map) : -1;
        }

        public override void GameComponentTick()
        {
            int ticks = Find.TickManager.TicksGame;

            // Persisted April Fools resolution (lightweight integer compare)
            if (aprilFoolsResolveTick > 0 && ticks >= aprilFoolsResolveTick)
            {
                Quest pendingQuest = aprilFoolsDecoyQuest;
                string resolvedComposition = pendingAprilFoolsComposition;
                string resolvedColonyName = pendingAprilFoolsColonyName;
                int resolvedTotalCount = pendingAprilFoolsTotalCount;
                Faction resolvedFaction = pendingAprilFoolsFaction;
                aprilFoolsResolveTick = -1;
                aprilFoolsDecoyQuest = null;
                pendingAprilFoolsComposition = null;
                pendingAprilFoolsColonyName = null;
                pendingAprilFoolsTotalCount = 0;
                pendingAprilFoolsFaction = null;
                HolidayWorker_AprilFools.EndDecoyQuestSilently(pendingQuest);
                HolidayWorker_AprilFools.SendResolutionLetter(
                    resolvedComposition,
                    resolvedColonyName,
                    resolvedTotalCount,
                    resolvedFaction);
            }

            if (ticks >= nextDayCheckTick)
            {
                nextDayCheckTick = ticks + DayCheckIntervalTicks;

                // Trigger 3: periodic refresh every 3 in-game days (180,000 ticks)
                if (lastPeriodicRefreshTick < 0 || ticks - lastPeriodicRefreshTick >= PeriodicRefreshIntervalTicks)
                {
                    DualSeasonsClock.RefreshRealDateNow();
                    ThermalCalculator.Recache();
                    lastPeriodicRefreshTick = ticks;
                }

                CheckDayTransitionAndHolidays();
            }

            if (deferredHolidayDefNames.Count > 0 && ticks >= nextDeferredRetryTick)
            {
                nextDeferredRetryTick = ticks + DeferredRetryIntervalTicks;
                RetryDeferredHolidays();
            }
        }

        private void CheckDayTransitionAndHolidays()
        {
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            if (settings == null || !settings.EnableHolidayEvents)
            {
                return;
            }

            Map map = Find.AnyPlayerHomeMap;
            if (map == null)
            {
                return;
            }

            int rwDay60 = GetRwDay1To60(map);
            if (rwDay60 == lastCheckedGameDay)
            {
                return;
            }

            lastCheckedGameDay = rwDay60;

            List<HolidayDef> allHolidays = DefDatabase<HolidayDef>.AllDefsListForReading;
            List<HolidayDef> gameDayMatches = null;
            for (int i = 0; i < allHolidays.Count; i++)
            {
                HolidayDef def = allHolidays[i];
                if (!settings.IsHolidayEnabled(def))
                {
                    continue;
                }

                if (MatchesGameDay(def, rwDay60, settings))
                {
                    if (gameDayMatches == null)
                    {
                        gameDayMatches = new List<HolidayDef>();
                    }

                    gameDayMatches.Add(def);
                }
            }

            if (gameDayMatches == null || gameDayMatches.Count == 0)
            {
                return;
            }

            // Trigger 2: refresh real local date right upon entering an active holiday's in-game day
            DualSeasonsClock.RefreshRealDateNow();
            ThermalCalculator.Recache();

            DateTime realDate = DualSeasonsClock.GetEffectiveRealDate(out _);
            for (int i = 0; i < gameDayMatches.Count; i++)
            {
                HolidayDef def = gameDayMatches[i];
                if (!TryMatchRealDateWindow(def, realDate, settings, out int matchedRealYear, out _))
                {
                    continue;
                }

                if (IsCelebrated(def, matchedRealYear) || IsDeferred(def))
                {
                    continue;
                }

                if (TryTriggerHoliday(def, map, isDebugTest: false))
                {
                    MarkCelebrated(def, matchedRealYear);
                }
            }
        }

        private void RetryDeferredHolidays()
        {
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            if (settings == null || !settings.EnableHolidayEvents)
            {
                return;
            }

            Map map = Find.AnyPlayerHomeMap;
            if (map == null)
            {
                return;
            }

            List<string> snapshot = new List<string>(deferredHolidayDefNames);
            DateTime realDate = DualSeasonsClock.GetEffectiveRealDate(out _);

            for (int i = 0; i < snapshot.Count; i++)
            {
                string defName = snapshot[i];
                HolidayDef def = DefDatabase<HolidayDef>.GetNamedSilentFail(defName);
                if (def == null || !settings.IsHolidayEnabled(def))
                {
                    deferredHolidayDefNames.Remove(defName);
                    continue;
                }

                bool mustWait = settings.HalloweenOnlyWhenNoThreats && def.defName == "Holiday_Halloween";
                if (mustWait && GenHostility.AnyHostileActiveThreatToPlayer(map, countDormantPawnsAsHostile: false, canBeFogged: false))
                {
                    continue;
                }

                deferredHolidayDefNames.Remove(defName);
                int keyYear = TryMatchRealDateWindow(def, realDate, settings, out int matchedYear, out _)
                    ? matchedYear
                    : realDate.Year;

                if (IsCelebrated(def, keyYear))
                {
                    continue;
                }

                if (TryTriggerHoliday(def, map, isDebugTest: false))
                {
                    MarkCelebrated(def, keyYear);
                }
            }
        }

        public bool TryTriggerHoliday(HolidayDef def, Map map, bool isDebugTest)
        {
            if (def == null || map == null)
            {
                return false;
            }

            HolidayWorker worker = def.Worker;
            if (worker == null)
            {
                Log.Warning("[DualSeasons] HolidayDef '" + def.defName + "' has no valid workerClass.");
                return false;
            }

            try
            {
                return worker.TryExecute(map, def, isDebugTest);
            }
            catch (Exception ex)
            {
                Log.Error("[DualSeasons] Error executing holiday '" + def.defName + "': " + ex);
                return false;
            }
        }

        public static int GetRwDay1To60(Map map)
        {
            int dayOfYear0 = GenLocalDate.DayOfYear(map); // 0..59
            // Map GenLocalDate quadrum + day directly (0-based -> 1..60)
            if (dayOfYear0 < 0) dayOfYear0 = 0;
            if (dayOfYear0 > 59) dayOfYear0 = dayOfYear0 % 60;
            return dayOfYear0 + 1;
        }

        public static int CircularDayDistance60(int dayA, int dayB)
        {
            int diff = Math.Abs(dayA - dayB);
            return Math.Min(diff, 60 - diff);
        }

        public static bool MatchesGameDay(HolidayDef def, int currentRwDay1To60, DualSeasonsSettings settings)
        {
            int dist = CircularDayDistance60(def.RwDayOfYear1To60, currentRwDay1To60);
            if (settings.MatchMode == HolidayMatchMode.Strict)
            {
                return dist == 0;
            }

            return dist <= settings.FlexibleGameDays;
        }

        // Handles year-boundary wrap (e.g., Dec 30-31 matching next year's Jan 1 New Year in Flexible mode)
        public static bool TryMatchRealDateWindow(
            HolidayDef def,
            DateTime realDate,
            DualSeasonsSettings settings,
            out int matchedYear,
            out bool outOfXmlRange)
        {
            matchedYear = realDate.Year;
            outOfXmlRange = false;

            DateTime today = realDate.Date;
            int maxDiff = settings.MatchMode == HolidayMatchMode.Strict ? 0 : settings.FlexibleRealDays;

            bool currentYearOk = def.TryGetRealDateForYear(today.Year, out DateTime currentTarget, out bool currentOutOfRange);
            if (currentOutOfRange)
            {
                outOfXmlRange = true;
            }

            if (settings.MatchMode == HolidayMatchMode.Strict)
            {
                if (currentYearOk && currentTarget.Date == today)
                {
                    matchedYear = today.Year;
                    return true;
                }

                return false;
            }

            int[] candidateYears = { today.Year, today.Year - 1, today.Year + 1 };
            for (int i = 0; i < candidateYears.Length; i++)
            {
                int y = candidateYears[i];
                if (def.TryGetRealDateForYear(y, out DateTime target, out _))
                {
                    if (Math.Abs((today - target.Date).Days) <= maxDiff)
                    {
                        matchedYear = y;
                        return true;
                    }
                }
            }

            return false;
        }

        public string BuildKey(HolidayDef def, int realYear)
        {
            return def.defName + "_" + realYear;
        }

        public bool IsCelebrated(HolidayDef def, int realYear)
        {
            return celebratedKeys.Contains(BuildKey(def, realYear));
        }

        public void MarkCelebrated(HolidayDef def, int realYear)
        {
            celebratedKeys.Add(BuildKey(def, realYear));
            deferredHolidayDefNames.Remove(def.defName);
        }

        public bool IsDeferred(HolidayDef def)
        {
            return deferredHolidayDefNames.Contains(def.defName);
        }

        public void MarkDeferred(HolidayDef def)
        {
            deferredHolidayDefNames.Add(def.defName);
        }

        public void ClearCelebratedKeys()
        {
            celebratedKeys.Clear();
            deferredHolidayDefNames.Clear();
            lastCheckedGameDay = -1;
        }

        public int ClearCelebratedKeysForYear(int realYear)
        {
            string suffix = "_" + realYear;
            int removed = celebratedKeys.RemoveWhere(k => k != null && k.EndsWith(suffix, StringComparison.Ordinal));
            deferredHolidayDefNames.Clear();
            lastCheckedGameDay = -1;
            return removed;
        }

        public void ScheduleAprilFoolsResolution(
            int resolveTick,
            Quest decoyQuest = null,
            string composition = null,
            string colonyName = null,
            int totalCount = 0,
            Faction chosenFaction = null)
        {
            if (aprilFoolsDecoyQuest != null && aprilFoolsDecoyQuest != decoyQuest)
            {
                HolidayWorker_AprilFools.EndDecoyQuestSilently(aprilFoolsDecoyQuest);
            }

            aprilFoolsResolveTick = resolveTick;
            aprilFoolsDecoyQuest = decoyQuest;
            pendingAprilFoolsComposition = composition;
            pendingAprilFoolsColonyName = colonyName;
            pendingAprilFoolsTotalCount = totalCount;
            pendingAprilFoolsFaction = chosenFaction;
            legacyAprilFoolsEnemyCount = 0;
            legacyAprilFoolsPoints = 0;
        }

        public void EndActiveAprilFoolsDecoyQuest()
        {
            if (aprilFoolsDecoyQuest != null)
            {
                Quest oldQuest = aprilFoolsDecoyQuest;
                aprilFoolsDecoyQuest = null;
                HolidayWorker_AprilFools.EndDecoyQuestSilently(oldQuest);
            }

            aprilFoolsResolveTick = -1;
            pendingAprilFoolsComposition = null;
            pendingAprilFoolsColonyName = null;
            pendingAprilFoolsTotalCount = 0;
            pendingAprilFoolsFaction = null;
            legacyAprilFoolsEnemyCount = 0;
            legacyAprilFoolsPoints = 0;
        }
    }
}
