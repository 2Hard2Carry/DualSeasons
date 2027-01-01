using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public class MainTabWindow_Calendar : MainTabWindow
    {
        private enum ViewTab
        {
            Grid60,
            UpcomingList
        }

        private enum HolidayUiStatus
        {
            Upcoming,
            InWindow,
            Celebrated,
            Deferred,
            Disabled,
            OutOfXml
        }

        private static readonly Quadrum[] QuadrumOrder =
        {
            Quadrum.Aprimay,
            Quadrum.Jugust,
            Quadrum.Septober,
            Quadrum.Decembary
        };

        private ViewTab activeTab = ViewTab.Grid60;
        private HolidayDef selectedHoliday;
        private Vector2 listScrollPos;

        public override Vector2 RequestedTabSize => new Vector2(880f, 610f);

        public override void PreOpen()
        {
            base.PreOpen();
            ThermalCalculator.Recache();
            if (selectedHoliday == null)
            {
                List<HolidayDef> all = DualSeasonsSettings.GetSortedHolidays();
                if (all.Count > 0)
                {
                    selectedHoliday = all[0];
                }
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Map map = Find.CurrentMap ?? Find.AnyPlayerHomeMap;
            if (map == null)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(inRect, "DualSeasons_UI_NoActiveMap".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            DualSeasonsSettings settings = DualSeasonsMod.Settings ?? new DualSeasonsSettings();
            GameComponent_DualSeasons comp = Current.Game?.GetComponent<GameComponent_DualSeasons>();
            DateTime realDate = DualSeasonsClock.GetEffectiveRealDate(out bool isSimulated);
            int rwDay1To60 = GameComponent_DualSeasons.GetRwDay1To60(map);

            float y = inRect.y;

            // Header box
            Rect headerRect = new Rect(inRect.x, y, inRect.width, 98f);
            DrawHeader(headerRect, map, settings, realDate, isSimulated);
            y += headerRect.height + 8f;

            // Sub-tab buttons
            Rect tabBar = new Rect(inRect.x, y, inRect.width, 30f);
            float tabW = 190f;
            if (Widgets.ButtonText(new Rect(tabBar.x, tabBar.y, tabW, 28f), "DualSeasons_UI_TabCalendar".Translate()))
            {
                activeTab = ViewTab.Grid60;
            }

            if (activeTab == ViewTab.Grid60)
            {
                Widgets.DrawBoxSolid(new Rect(tabBar.x, tabBar.y + 26f, tabW, 2f), new Color(0.95f, 0.85f, 0.45f));
            }

            if (Widgets.ButtonText(new Rect(tabBar.x + tabW + 8f, tabBar.y, tabW, 28f), "DualSeasons_UI_TabList".Translate()))
            {
                activeTab = ViewTab.UpcomingList;
            }

            if (activeTab == ViewTab.UpcomingList)
            {
                Widgets.DrawBoxSolid(new Rect(tabBar.x + tabW + 8f, tabBar.y + 26f, tabW, 2f), new Color(0.95f, 0.85f, 0.45f));
            }

            y += 34f;

            // Main content + detail footer
            float detailHeight = 112f;
            Rect contentRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - detailHeight - 8f);
            List<HolidayDef> holidays = DualSeasonsSettings.GetSortedHolidays();

            if (activeTab == ViewTab.Grid60)
            {
                DrawGrid60(contentRect, holidays, rwDay1To60, realDate, settings, comp);
            }
            else
            {
                DrawUpcomingList(contentRect, holidays, rwDay1To60, realDate, settings, comp);
            }

            Rect detailRect = new Rect(inRect.x, inRect.yMax - detailHeight, inRect.width, detailHeight);
            DrawDetailFooter(detailRect, realDate, rwDay1To60, settings, comp);
        }

        private static void DrawHeader(Rect rect, Map map, DualSeasonsSettings settings, DateTime realDate, bool isSimulated)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width * 0.6f, 28f), "DualSeasons_UI_Title".Translate());
            Text.Font = GameFont.Small;

            SeasonComboStatus status = ThermalCalculator.GetSeasonComboStatus(map, out Season gameSeason);
            string badgeText = ThermalCalculator.GetStatusLabelKey(status).Translate();
            Color badgeColor = GetComboColor(status);

            Rect badgeRect = new Rect(inner.xMax - 230f, inner.y + 2f, 230f, 26f);
            Widgets.DrawBoxSolid(badgeRect, new Color(badgeColor.r * 0.35f, badgeColor.g * 0.35f, badgeColor.b * 0.35f, 0.9f));
            Widgets.DrawBox(badgeRect, 1);
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = badgeColor;
            Widgets.Label(badgeRect, badgeText);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            float colW = inner.width * 0.5f;
            float row1Y = inner.y + 32f;
            float row2Y = inner.y + 54f;

            string realDateText = realDate.ToString("yyyy-MM-dd");
            if (isSimulated)
            {
                realDateText += " " + "DualSeasons_UI_SimulatedTag".Translate();
            }
            if (settings.OverrideRealMonth)
            {
                realDateText += " " + "DualSeasons_UI_ManualMonthTag".Translate(settings.FixedRealMonth);
            }

            Widgets.Label(new Rect(inner.x, row1Y, colW, 22f), "DualSeasons_UI_RealDate".Translate(realDateText));

            Quadrum q = GenDate.Quadrum(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile).x);
            int dayOfQuad = GenLocalDate.DayOfQuadrum(map) + 1;
            string gameDateText = "DualSeasons_RwDateFormat".Translate(dayOfQuad, q.Label());
            Widgets.Label(new Rect(inner.x + colW, row1Y, colW, 22f), "DualSeasons_UI_GameDate".Translate(gameDateText));

            string realSeasonLabel = ThermalCalculator.CachedRealSeason.LabelCap();
            string gameSeasonLabel = gameSeason.LabelCap();
            Widgets.Label(new Rect(inner.x, row2Y, colW, 22f), "DualSeasons_UI_RealVsGameSeason".Translate(realSeasonLabel, gameSeasonLabel));

            float offset = ThermalCalculator.GetExtraOffsetForTile(map.Tile);
            string offsetFormatted = offset.ToStringTemperatureOffset("F1");
            Widgets.Label(new Rect(inner.x + colW, row2Y, colW, 22f), "DualSeasons_UI_ThermalOffset".Translate(offsetFormatted));
        }

        private void DrawGrid60(
            Rect rect,
            List<HolidayDef> holidays,
            int currentRwDay1To60,
            DateTime realDate,
            DualSeasonsSettings settings,
            GameComponent_DualSeasons comp)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);

            Dictionary<int, HolidayDef> byDay = new Dictionary<int, HolidayDef>();
            for (int i = 0; i < holidays.Count; i++)
            {
                HolidayDef h = holidays[i];
                if (!byDay.ContainsKey(h.RwDayOfYear1To60))
                {
                    byDay[h.RwDayOfYear1To60] = h;
                }
            }

            float labelW = 92f;
            float rowH = inner.height / 4f;
            float cellW = (inner.width - labelW) / 15f;

            for (int qi = 0; qi < QuadrumOrder.Length; qi++)
            {
                Quadrum q = QuadrumOrder[qi];
                float ry = inner.y + qi * rowH;

                Rect qRect = new Rect(inner.x, ry + 2f, labelW - 6f, rowH - 4f);
                Widgets.DrawBoxSolid(qRect, new Color(0.18f, 0.20f, 0.24f, 0.9f));
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(qRect, q.Label());
                Text.Anchor = TextAnchor.UpperLeft;

                for (int d = 1; d <= 15; d++)
                {
                    int rwDay = qi * 15 + d;
                    Rect cell = new Rect(inner.x + labelW + (d - 1) * cellW + 1f, ry + 2f, cellW - 2f, rowH - 4f);

                    bool isToday = rwDay == currentRwDay1To60;
                    HolidayDef holiday;
                    byDay.TryGetValue(rwDay, out holiday);

                    Color bg = new Color(0.12f, 0.13f, 0.16f, 0.85f);
                    HolidayUiStatus status = HolidayUiStatus.Upcoming;
                    DateTime? targetDate = null;
                    bool outOfXml = false;
                    if (holiday != null)
                    {
                        status = EvaluateStatus(holiday, rwDay, currentRwDay1To60, realDate, settings, comp, out targetDate, out outOfXml);
                        Color sc = GetStatusColor(status);
                        bg = new Color(sc.r * 0.35f, sc.g * 0.35f, sc.b * 0.35f, 0.95f);
                    }

                    Widgets.DrawBoxSolid(cell, bg);

                    if (isToday)
                    {
                        GUI.color = new Color(1f, 0.92f, 0.4f);
                        Widgets.DrawBox(cell, 2);
                        GUI.color = Color.white;
                    }
                    else if (holiday != null && holiday == selectedHoliday)
                    {
                        GUI.color = Color.white;
                        Widgets.DrawBox(cell, 2);
                    }
                    else
                    {
                        GUI.color = new Color(0.32f, 0.34f, 0.38f);
                        Widgets.DrawBox(cell, 1);
                        GUI.color = Color.white;
                    }

                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.UpperLeft;
                    Rect dayNumRect = new Rect(cell.x + 3f, cell.y + 2f, cell.width - 6f, 16f);
                    Widgets.Label(dayNumRect, isToday ? d + " ★" : d.ToString());

                    if (holiday != null)
                    {
                        Rect iconArea = new Rect(cell.x + 2f, cell.y + 18f, cell.width - 4f, cell.height - 20f);
                        float iconSize = Mathf.Min(32f, Mathf.Min(iconArea.width - 4f, iconArea.height - 4f));
                        DrawHolidayCellVisual(iconArea, iconSize, holiday, status);

                        TooltipHandler.TipRegion(cell, BuildHolidayTooltip(holiday, status, targetDate, outOfXml));

                        if (Widgets.ButtonInvisible(cell))
                        {
                            selectedHoliday = holiday;
                        }
                    }

                    Text.Font = GameFont.Small;
                }
            }
        }

        private void DrawUpcomingList(
            Rect rect,
            List<HolidayDef> holidays,
            int currentRwDay1To60,
            DateTime realDate,
            DualSeasonsSettings settings,
            GameComponent_DualSeasons comp)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(8f);

            // Column headers
            float colName = inner.width * 0.28f;
            float colRw = inner.width * 0.22f;
            float colReal = inner.width * 0.20f;
            float colStatus = inner.width * 0.30f;

            Rect header = new Rect(inner.x, inner.y, inner.width - 16f, 22f);
            GUI.color = new Color(0.85f, 0.85f, 0.9f);
            Widgets.Label(new Rect(header.x, header.y, colName, 22f), "DualSeasons_UI_ColHoliday".Translate());
            Widgets.Label(new Rect(header.x + colName, header.y, colRw, 22f), "DualSeasons_UI_ColGameDay".Translate());
            Widgets.Label(new Rect(header.x + colName + colRw, header.y, colReal, 22f), "DualSeasons_UI_ColRealDate".Translate());
            Widgets.Label(new Rect(header.x + colName + colRw + colReal, header.y, colStatus, 22f), "DualSeasons_UI_ColStatus".Translate());
            GUI.color = Color.white;

            Widgets.DrawLineHorizontal(inner.x, inner.y + 22f, inner.width - 16f);

            List<HolidayDef> sorted = holidays
                .OrderBy(h => DaysUntilRw(currentRwDay1To60, h.RwDayOfYear1To60))
                .ToList();

            float rowH = 30f;
            Rect outRect = new Rect(inner.x, inner.y + 26f, inner.width, inner.height - 26f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, sorted.Count * rowH);
            Widgets.BeginScrollView(outRect, ref listScrollPos, viewRect);

            for (int i = 0; i < sorted.Count; i++)
            {
                HolidayDef h = sorted[i];
                Rect row = new Rect(0f, i * rowH, viewRect.width, rowH - 2f);
                if (h == selectedHoliday)
                {
                    Widgets.DrawBoxSolid(row, new Color(0.28f, 0.33f, 0.42f, 0.65f));
                }
                else if (i % 2 == 1)
                {
                    Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.04f));
                }

                HolidayUiStatus status = EvaluateStatus(h, h.RwDayOfYear1To60, currentRwDay1To60, realDate, settings, comp, out DateTime? targetDate, out bool outOfXml);
                string realDateStr = outOfXml
                    ? "DualSeasons_UI_OutOfXmlShort".Translate()
                    : (targetDate.HasValue ? targetDate.Value.ToString("yyyy-MM-dd") : "-");

                Rect iconRect = new Rect(row.x + 4f, row.y + (row.height - 20f) * 0.5f, 20f, 20f);
                DrawHolidayIcon(iconRect, h, status);

                Widgets.Label(new Rect(row.x + 28f, row.y + 4f, colName - 28f, 22f), h.LabelCap);
                Widgets.Label(new Rect(row.x + colName, row.y + 4f, colRw - 4f, 22f), h.GetRwDateLabel());
                Widgets.Label(new Rect(row.x + colName + colRw, row.y + 4f, colReal - 4f, 22f), realDateStr);

                GUI.color = GetStatusColor(status);
                Widgets.Label(new Rect(row.x + colName + colRw + colReal, row.y + 4f, colStatus - 4f, 22f), GetStatusText(status));
                GUI.color = Color.white;

                if (Widgets.ButtonInvisible(row))
                {
                    selectedHoliday = h;
                }
            }

            Widgets.EndScrollView();
        }

        private void DrawDetailFooter(
            Rect rect,
            DateTime realDate,
            int currentRwDay1To60,
            DualSeasonsSettings settings,
            GameComponent_DualSeasons comp)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);

            if (selectedHoliday == null)
            {
                Widgets.Label(inner, "DualSeasons_UI_DetailHint".Translate());
                return;
            }

            HolidayUiStatus status = EvaluateStatus(
                selectedHoliday,
                selectedHoliday.RwDayOfYear1To60,
                currentRwDay1To60,
                realDate,
                settings,
                comp,
                out DateTime? targetDate,
                out bool outOfXml);

            string realDateStr = outOfXml
                ? "DualSeasons_UI_Status_OutOfXml".Translate()
                : (targetDate.HasValue ? targetDate.Value.ToString("yyyy-MM-dd") : "-");

            float titleOffsetX = 0f;
            if (selectedHoliday.Icon != null)
            {
                Rect iconRect = new Rect(inner.x, inner.y + 2f, 22f, 22f);
                DrawHolidayIcon(iconRect, selectedHoliday, status);
                titleOffsetX = 28f;
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x + titleOffsetX, inner.y, inner.width * 0.55f - titleOffsetX, 26f), selectedHoliday.LabelCap);
            Text.Font = GameFont.Small;

            GUI.color = GetStatusColor(status);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(inner.x + inner.width * 0.55f, inner.y + 2f, inner.width * 0.45f, 22f), "DualSeasons_UI_DetailStatus".Translate(GetStatusText(status)));
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;

            string meta = "DualSeasons_UI_DetailRwDay".Translate(selectedHoliday.GetRwDateLabel())
                + "   |   "
                + "DualSeasons_UI_DetailRealDate".Translate(realDateStr);
            Widgets.Label(new Rect(inner.x, inner.y + 26f, inner.width, 20f), meta);

            string desc = !string.IsNullOrEmpty(selectedHoliday.summaryKey)
                ? selectedHoliday.summaryKey.Translate()
                : (selectedHoliday.description ?? string.Empty);
            Widgets.Label(new Rect(inner.x, inner.y + 48f, inner.width, inner.height - 48f), desc);
        }

        private static HolidayUiStatus EvaluateStatus(
            HolidayDef h,
            int rwDay,
            int currentRwDay1To60,
            DateTime realDate,
            DualSeasonsSettings settings,
            GameComponent_DualSeasons comp,
            out DateTime? targetDate,
            out bool outOfXml)
        {
            targetDate = null;
            outOfXml = false;

            if (h.TryGetRealDateForYear(realDate.Year, out DateTime dt, out bool xmlMiss))
            {
                targetDate = dt;
            }
            else if (xmlMiss)
            {
                outOfXml = true;
            }

            if (!settings.EnableHolidayEvents || !settings.IsHolidayEnabled(h))
            {
                return HolidayUiStatus.Disabled;
            }

            if (comp != null && comp.IsDeferred(h))
            {
                return HolidayUiStatus.Deferred;
            }

            if (outOfXml)
            {
                return HolidayUiStatus.OutOfXml;
            }

            bool realMatched = GameComponent_DualSeasons.TryMatchRealDateWindow(h, realDate, settings, out int matchedYear, out _);
            int checkYear = realMatched ? matchedYear : realDate.Year;

            if (comp != null && comp.IsCelebrated(h, checkYear))
            {
                return HolidayUiStatus.Celebrated;
            }

            if (realMatched && GameComponent_DualSeasons.MatchesGameDay(h, currentRwDay1To60, settings))
            {
                return HolidayUiStatus.InWindow;
            }

            return HolidayUiStatus.Upcoming;
        }

        private static int DaysUntilRw(int today1To60, int target1To60)
        {
            int diff = target1To60 - today1To60;
            if (diff < 0) diff += 60;
            return diff;
        }

        private static void DrawHolidayCellVisual(Rect area, float iconSize, HolidayDef holiday, HolidayUiStatus status)
        {
            Color prevColor = GUI.color;
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;

            try
            {
                Texture2D icon = holiday.Icon;
                GUI.color = GetHolidayIconTint(holiday, status);

                if (icon != null && iconSize > 0f)
                {
                    Rect iconRect = new Rect(
                        area.x + (area.width - iconSize) * 0.5f,
                        area.y + (area.height - iconSize) * 0.5f,
                        iconSize,
                        iconSize);
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                }
                else
                {
                    string fallback = !string.IsNullOrEmpty(holiday.shortLabel)
                        ? holiday.shortLabel
                        : GetFallbackLabel(holiday);
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(area, fallback);
                }
            }
            finally
            {
                GUI.color = prevColor;
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
            }
        }

        private static void DrawHolidayIcon(Rect rect, HolidayDef holiday, HolidayUiStatus status)
        {
            Texture2D icon = holiday.Icon;
            if (icon == null)
            {
                return;
            }

            Color prevColor = GUI.color;
            try
            {
                GUI.color = GetHolidayIconTint(holiday, status);
                GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private static Color GetHolidayIconTint(HolidayDef holiday, HolidayUiStatus status)
        {
            Color c = holiday.accentColor;
            switch (status)
            {
                case HolidayUiStatus.Disabled:
                {
                    float gray = (c.r + c.g + c.b) / 3f;
                    return new Color(
                        Mathf.Lerp(c.r, gray, 0.65f) * 0.70f,
                        Mathf.Lerp(c.g, gray, 0.65f) * 0.70f,
                        Mathf.Lerp(c.b, gray, 0.65f) * 0.70f,
                        c.a * 0.42f);
                }
                case HolidayUiStatus.Celebrated:
                    return new Color(c.r * 0.78f, c.g * 0.78f, c.b * 0.78f, c.a * 0.55f);
                default:
                    return c;
            }
        }

        private static string BuildHolidayTooltip(HolidayDef holiday, HolidayUiStatus status, DateTime? targetDate, bool outOfXml)
        {
            string realDateStr = outOfXml
                ? "DualSeasons_UI_Status_OutOfXml".Translate()
                : (targetDate.HasValue ? targetDate.Value.ToString("yyyy-MM-dd") : "-");

            return holiday.LabelCap
                + "\n" + "DualSeasons_UI_DetailRwDay".Translate(holiday.GetRwDateLabel())
                + "\n" + "DualSeasons_UI_DetailRealDate".Translate(realDateStr)
                + "\n" + "DualSeasons_UI_DetailStatus".Translate(GetStatusText(status));
        }

        private static string GetFallbackLabel(HolidayDef holiday)
        {
            string s = holiday.LabelCap;
            if (string.IsNullOrEmpty(s))
            {
                s = holiday.defName ?? "?";
            }

            return s.Length <= 3 ? s : s.Substring(0, 3).ToUpperInvariant();
        }

        private static string GetStatusText(HolidayUiStatus status)
        {
            switch (status)
            {
                case HolidayUiStatus.InWindow:
                    return "DualSeasons_UI_Status_InWindow".Translate();
                case HolidayUiStatus.Celebrated:
                    return "DualSeasons_UI_Status_Celebrated".Translate();
                case HolidayUiStatus.Deferred:
                    return "DualSeasons_UI_Status_Deferred".Translate();
                case HolidayUiStatus.Disabled:
                    return "DualSeasons_UI_Status_Disabled".Translate();
                case HolidayUiStatus.OutOfXml:
                    return "DualSeasons_UI_Status_OutOfXml".Translate();
                default:
                    return "DualSeasons_UI_Status_Upcoming".Translate();
            }
        }

        private static Color GetStatusColor(HolidayUiStatus status)
        {
            switch (status)
            {
                case HolidayUiStatus.InWindow:
                    return new Color(0.45f, 0.95f, 0.55f);
                case HolidayUiStatus.Celebrated:
                    return new Color(0.55f, 0.78f, 1.0f);
                case HolidayUiStatus.Deferred:
                    return new Color(1.0f, 0.65f, 0.35f);
                case HolidayUiStatus.Disabled:
                    return new Color(0.58f, 0.58f, 0.62f);
                case HolidayUiStatus.OutOfXml:
                    return new Color(0.95f, 0.45f, 0.45f);
                default:
                    return new Color(0.92f, 0.86f, 0.55f);
            }
        }

        private static Color GetComboColor(SeasonComboStatus status)
        {
            switch (status)
            {
                case SeasonComboStatus.DoubleWinter:
                    return new Color(0.55f, 0.82f, 1.0f);
                case SeasonComboStatus.DoubleSummer:
                    return new Color(1.0f, 0.68f, 0.35f);
                case SeasonComboStatus.Neutralized:
                    return new Color(0.65f, 0.95f, 0.72f);
                case SeasonComboStatus.Disabled:
                    return new Color(0.65f, 0.65f, 0.68f);
                default:
                    return new Color(0.92f, 0.92f, 0.92f);
            }
        }
    }
}
