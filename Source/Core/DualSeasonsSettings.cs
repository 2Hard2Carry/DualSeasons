using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public enum ThermalCalculationMode
    {
        ProportionalToBiome,
        FixedDegrees
    }

    public enum RealHemisphereMode
    {
        North,
        South
    }

    public enum HolidayMatchMode
    {
        Strict,
        Flexible
    }

    public enum HalloweenNoAnomalyBehavior
    {
        Treat,
        Trick
    }

    public class DualSeasonsSettings : ModSettings
    {
        // System 1: Combined temperature (master toggle + options)
        public bool EnableCombinedTemperature = true;
        public ThermalCalculationMode ThermalMode = ThermalCalculationMode.ProportionalToBiome;
        public float FixedMaxDegrees = 15f;
        public float IntensityMultiplier = 1.0f;
        public RealHemisphereMode RealHemisphere = RealHemisphereMode.North;
        public bool UseThermalLag = false;
        public bool OverrideRealMonth = false;
        public int FixedRealMonth = 1;

        // System 2: Synchronized holidays (master toggle + options)
        public bool EnableHolidayEvents = true;
        public HolidayMatchMode MatchMode = HolidayMatchMode.Strict;
        public int FlexibleRealDays = 2;
        public int FlexibleGameDays = 2;
        public bool FestiveMoodRespectsPsychicSensitivity = false;
        public Dictionary<string, bool> HolidayEnabledOverrides = new Dictionary<string, bool>();

        // Holiday-specific options
        public bool EasterSpawnHares = true;
        public bool HalloweenEerieWeather = true;
        public float HalloweenThreatMultiplier = 0.5f;
        public int HalloweenMaxEntities = 25;
        public bool HalloweenOnlyWhenNoThreats = false;
        public HalloweenNoAnomalyBehavior HalloweenNoAnomalyMode = HalloweenNoAnomalyBehavior.Treat;
        public int ThanksgivingMaxTurkeys = 15;
        public bool ThanksgivingManhunter = false;
        public float ChristmasMinPerColonist = 50f;
        public float ChristmasMaxPerColonist = 1500f;
        public float ChristmasMaxTotalBudget = 25000f;
        public bool ChristmasNaughtyCoal = true;

        // Interface
        public bool ShowCalendarButton = true;

        // Debug / Testing
        public string DebugSimulatedDate = string.Empty;

        [Unsaved(false)]
        private Vector2 scrollPos;

        [Unsaved(false)]
        private float cachedContentHeight = 1400f;

        [Unsaved(false)]
        private List<string> holidayKeysBuffer;

        [Unsaved(false)]
        private List<bool> holidayValuesBuffer;

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look(ref EnableCombinedTemperature, "enableCombinedTemperature", true);
            Scribe_Values.Look(ref ThermalMode, "thermalMode", ThermalCalculationMode.ProportionalToBiome);
            Scribe_Values.Look(ref FixedMaxDegrees, "fixedMaxDegrees", 15f);
            Scribe_Values.Look(ref IntensityMultiplier, "intensityMultiplier", 1.0f);
            Scribe_Values.Look(ref RealHemisphere, "realHemisphere", RealHemisphereMode.North);
            Scribe_Values.Look(ref UseThermalLag, "useThermalLag", false);
            Scribe_Values.Look(ref OverrideRealMonth, "overrideRealMonth", false);
            Scribe_Values.Look(ref FixedRealMonth, "fixedRealMonth", 1);

            Scribe_Values.Look(ref EnableHolidayEvents, "enableHolidayEvents", true);
            Scribe_Values.Look(ref MatchMode, "matchMode", HolidayMatchMode.Strict);
            Scribe_Values.Look(ref FlexibleRealDays, "flexibleRealDays", 2);
            Scribe_Values.Look(ref FlexibleGameDays, "flexibleGameDays", 2);
            Scribe_Values.Look(ref FestiveMoodRespectsPsychicSensitivity, "festiveMoodRespectsPsychicSensitivity", false);
            Scribe_Collections.Look(
                ref HolidayEnabledOverrides,
                "holidayEnabledOverrides",
                LookMode.Value,
                LookMode.Value,
                ref holidayKeysBuffer,
                ref holidayValuesBuffer);

            if (HolidayEnabledOverrides == null)
            {
                HolidayEnabledOverrides = new Dictionary<string, bool>();
            }

            Scribe_Values.Look(ref EasterSpawnHares, "easterSpawnHares", true);
            Scribe_Values.Look(ref HalloweenEerieWeather, "halloweenEerieWeather", true);
            Scribe_Values.Look(ref HalloweenThreatMultiplier, "halloweenThreatMultiplier", 0.5f);
            Scribe_Values.Look(ref HalloweenMaxEntities, "halloweenMaxEntities", 25);
            Scribe_Values.Look(ref HalloweenOnlyWhenNoThreats, "halloweenOnlyWhenNoThreats", false);
            Scribe_Values.Look(ref HalloweenNoAnomalyMode, "halloweenNoAnomalyMode", HalloweenNoAnomalyBehavior.Treat);
            Scribe_Values.Look(ref ThanksgivingMaxTurkeys, "thanksgivingMaxTurkeys", 15);
            Scribe_Values.Look(ref ThanksgivingManhunter, "thanksgivingManhunter", false);
            Scribe_Values.Look(ref ChristmasMinPerColonist, "christmasMinPerColonist", 50f);
            Scribe_Values.Look(ref ChristmasMaxPerColonist, "christmasMaxPerColonist", 1500f);
            Scribe_Values.Look(ref ChristmasMaxTotalBudget, "christmasMaxTotalBudget", 25000f);
            Scribe_Values.Look(ref ChristmasNaughtyCoal, "christmasNaughtyCoal", true);

            Scribe_Values.Look(ref ShowCalendarButton, "showCalendarButton", true);
            Scribe_Values.Look(ref DebugSimulatedDate, "debugSimulatedDate", string.Empty);

            // Clamp safely after load
            FixedMaxDegrees = Mathf.Clamp(FixedMaxDegrees, 5f, 25f);
            IntensityMultiplier = Mathf.Clamp(IntensityMultiplier, 0f, 2f);
            FixedRealMonth = Mathf.Clamp(FixedRealMonth, 1, 12);
            FlexibleRealDays = Mathf.Clamp(FlexibleRealDays, 1, 3);
            FlexibleGameDays = Mathf.Clamp(FlexibleGameDays, 1, 3);
            HalloweenThreatMultiplier = Mathf.Clamp(HalloweenThreatMultiplier, 0.25f, 1.0f);
            HalloweenMaxEntities = Mathf.Clamp(HalloweenMaxEntities, 5, 60);
            ThanksgivingMaxTurkeys = Mathf.Clamp(ThanksgivingMaxTurkeys, 4, 40);
            ChristmasMinPerColonist = Mathf.Clamp(ChristmasMinPerColonist, 10f, 250f);
            ChristmasMaxPerColonist = Mathf.Clamp(ChristmasMaxPerColonist, 200f, 5000f);
            ChristmasMaxTotalBudget = Mathf.Clamp(ChristmasMaxTotalBudget, 1000f, 50000f);
        }

        public bool IsHolidayEnabled(HolidayDef def)
        {
            if (def == null)
            {
                return false;
            }

            if (HolidayEnabledOverrides != null && HolidayEnabledOverrides.TryGetValue(def.defName, out bool value))
            {
                return value;
            }

            return def.defaultEnabled;
        }

        public void SetHolidayEnabled(HolidayDef def, bool enabled)
        {
            if (def == null)
            {
                return;
            }

            if (HolidayEnabledOverrides == null)
            {
                HolidayEnabledOverrides = new Dictionary<string, bool>();
            }

            HolidayEnabledOverrides[def.defName] = enabled;
        }

        public void DoWindowContents(Rect inRect)
        {
            Rect viewRect = new Rect(0f, 0f, inRect.width - 20f, Mathf.Max(inRect.height, cachedContentHeight));
            Widgets.BeginScrollView(inRect, ref scrollPos, viewRect);

            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);

            // ================= Section 1: Combined Temperature =================
            DrawSectionHeader(listing, "DualSeasons_Settings_ThermalHeader".Translate());
            bool prevTemp = EnableCombinedTemperature;
            listing.CheckboxLabeled(
                "DualSeasons_Settings_EnableThermal".Translate(),
                ref EnableCombinedTemperature,
                "DualSeasons_Settings_EnableThermalDesc".Translate());

            if (EnableCombinedTemperature)
            {
                listing.Gap(4f);
                if (listing.RadioButton(
                        "DualSeasons_Settings_ThermalProportional".Translate(),
                        ThermalMode == ThermalCalculationMode.ProportionalToBiome,
                        tabIn: 16f,
                        tooltip: "DualSeasons_Settings_ThermalProportionalDesc".Translate()))
                {
                    ThermalMode = ThermalCalculationMode.ProportionalToBiome;
                }

                if (listing.RadioButton(
                        "DualSeasons_Settings_ThermalFixed".Translate(),
                        ThermalMode == ThermalCalculationMode.FixedDegrees,
                        tabIn: 16f,
                        tooltip: "DualSeasons_Settings_ThermalFixedDesc".Translate()))
                {
                    ThermalMode = ThermalCalculationMode.FixedDegrees;
                }

                if (ThermalMode == ThermalCalculationMode.FixedDegrees)
                {
                    FixedMaxDegrees = Mathf.Round(listing.SliderLabeled(
                        "DualSeasons_Settings_FixedMaxDegrees".Translate(FixedMaxDegrees.ToString("F0")),
                        FixedMaxDegrees,
                        5f,
                        25f));
                }

                IntensityMultiplier = Mathf.Round(listing.SliderLabeled(
                    "DualSeasons_Settings_IntensityMultiplier".Translate(IntensityMultiplier.ToString("F2")),
                    IntensityMultiplier,
                    0f,
                    2f) * 20f) / 20f;

                listing.Gap(2f);
                listing.Label("DualSeasons_Settings_Hemisphere".Translate());
                if (listing.RadioButton(
                        "DualSeasons_Settings_HemisphereNorth".Translate(),
                        RealHemisphere == RealHemisphereMode.North,
                        tabIn: 16f))
                {
                    RealHemisphere = RealHemisphereMode.North;
                }

                if (listing.RadioButton(
                        "DualSeasons_Settings_HemisphereSouth".Translate(),
                        RealHemisphere == RealHemisphereMode.South,
                        tabIn: 16f))
                {
                    RealHemisphere = RealHemisphereMode.South;
                }

                listing.CheckboxLabeled(
                    "DualSeasons_Settings_ThermalLag".Translate(),
                    ref UseThermalLag,
                    "DualSeasons_Settings_ThermalLagDesc".Translate());

                listing.CheckboxLabeled(
                    "DualSeasons_Settings_OverrideMonth".Translate(),
                    ref OverrideRealMonth,
                    "DualSeasons_Settings_OverrideMonthDesc".Translate());

                if (OverrideRealMonth)
                {
                    FixedRealMonth = Mathf.RoundToInt(listing.SliderLabeled(
                        "DualSeasons_Settings_FixedMonth".Translate(FixedRealMonth),
                        FixedRealMonth,
                        1f,
                        12f));
                }
            }

            if (prevTemp != EnableCombinedTemperature || GUI.changed)
            {
                ThermalCalculator.Recache();
            }

            listing.GapLine(12f);

            // ================= Section 2: Synchronized Holidays =================
            DrawSectionHeader(listing, "DualSeasons_Settings_HolidaysHeader".Translate());
            listing.CheckboxLabeled(
                "DualSeasons_Settings_EnableHolidays".Translate(),
                ref EnableHolidayEvents,
                "DualSeasons_Settings_EnableHolidaysDesc".Translate());

            if (EnableHolidayEvents)
            {
                listing.Gap(4f);
                if (listing.RadioButton(
                        "DualSeasons_Settings_MatchStrict".Translate(),
                        MatchMode == HolidayMatchMode.Strict,
                        tabIn: 16f,
                        tooltip: "DualSeasons_Settings_MatchStrictDesc".Translate()))
                {
                    MatchMode = HolidayMatchMode.Strict;
                }

                if (listing.RadioButton(
                        "DualSeasons_Settings_MatchFlexible".Translate(),
                        MatchMode == HolidayMatchMode.Flexible,
                        tabIn: 16f,
                        tooltip: "DualSeasons_Settings_MatchFlexibleDesc".Translate()))
                {
                    MatchMode = HolidayMatchMode.Flexible;
                }

                if (MatchMode == HolidayMatchMode.Flexible)
                {
                    FlexibleRealDays = Mathf.RoundToInt(listing.SliderLabeled(
                        "DualSeasons_Settings_FlexRealDays".Translate(FlexibleRealDays),
                        FlexibleRealDays,
                        1f,
                        3f));
                    FlexibleGameDays = Mathf.RoundToInt(listing.SliderLabeled(
                        "DualSeasons_Settings_FlexGameDays".Translate(FlexibleGameDays),
                        FlexibleGameDays,
                        1f,
                        3f));
                }

                listing.CheckboxLabeled(
                    "DualSeasons_Settings_MoodRespectsPsychic".Translate(),
                    ref FestiveMoodRespectsPsychicSensitivity,
                    "DualSeasons_Settings_MoodRespectsPsychicDesc".Translate());

                listing.Gap(6f);
                Text.Font = GameFont.Small;
                GUI.color = new Color(0.85f, 0.9f, 1f);
                listing.Label("DualSeasons_Settings_IndividualHolidays".Translate());
                GUI.color = Color.white;

                List<HolidayDef> holidays = GetSortedHolidays();
                for (int i = 0; i < holidays.Count; i++)
                {
                    HolidayDef def = holidays[i];
                    bool enabled = IsHolidayEnabled(def);
                    bool newVal = enabled;
                    string label = def.LabelCap + " (" + def.GetRwDateLabel() + ")";
                    listing.CheckboxLabeled(label, ref newVal, def.description);
                    if (newVal != enabled)
                    {
                        SetHolidayEnabled(def, newVal);
                    }
                }

                listing.Gap(6f);
                GUI.color = new Color(0.85f, 0.9f, 1f);
                listing.Label("DualSeasons_Settings_SpecificOptions".Translate());
                GUI.color = Color.white;

                // Easter
                listing.CheckboxLabeled(
                    "DualSeasons_Settings_EasterHares".Translate(),
                    ref EasterSpawnHares,
                    "DualSeasons_Settings_EasterHaresDesc".Translate());

                // Halloween
                listing.CheckboxLabeled(
                    "DualSeasons_Settings_HalloweenFog".Translate(),
                    ref HalloweenEerieWeather);
                HalloweenThreatMultiplier = Mathf.Round(listing.SliderLabeled(
                    "DualSeasons_Settings_HalloweenMultiplier".Translate(HalloweenThreatMultiplier.ToString("F2")),
                    HalloweenThreatMultiplier,
                    0.25f,
                    1.0f) * 20f) / 20f;
                HalloweenMaxEntities = Mathf.RoundToInt(listing.SliderLabeled(
                    "DualSeasons_Settings_HalloweenMaxEntities".Translate(HalloweenMaxEntities),
                    HalloweenMaxEntities,
                    5f,
                    60f));
                listing.CheckboxLabeled(
                    "DualSeasons_Settings_HalloweenOnlyNoThreats".Translate(),
                    ref HalloweenOnlyWhenNoThreats,
                    "DualSeasons_Settings_HalloweenOnlyNoThreatsDesc".Translate());
                listing.Label("DualSeasons_Settings_HalloweenNoAnomaly".Translate());
                if (listing.RadioButton(
                        "DualSeasons_Settings_HalloweenTreat".Translate(),
                        HalloweenNoAnomalyMode == HalloweenNoAnomalyBehavior.Treat,
                        tabIn: 16f))
                {
                    HalloweenNoAnomalyMode = HalloweenNoAnomalyBehavior.Treat;
                }

                if (listing.RadioButton(
                        "DualSeasons_Settings_HalloweenTrick".Translate(),
                        HalloweenNoAnomalyMode == HalloweenNoAnomalyBehavior.Trick,
                        tabIn: 16f))
                {
                    HalloweenNoAnomalyMode = HalloweenNoAnomalyBehavior.Trick;
                }

                // Thanksgiving
                ThanksgivingMaxTurkeys = Mathf.RoundToInt(listing.SliderLabeled(
                    "DualSeasons_Settings_ThanksgivingMaxTurkeys".Translate(ThanksgivingMaxTurkeys),
                    ThanksgivingMaxTurkeys,
                    4f,
                    40f));
                listing.CheckboxLabeled(
                    "DualSeasons_Settings_ThanksgivingManhunter".Translate(),
                    ref ThanksgivingManhunter,
                    "DualSeasons_Settings_ThanksgivingManhunterDesc".Translate());

                // Christmas
                ChristmasMinPerColonist = Mathf.Round(listing.SliderLabeled(
                    "DualSeasons_Settings_ChristmasMinPerColonist".Translate(ChristmasMinPerColonist.ToString("F0")),
                    ChristmasMinPerColonist,
                    10f,
                    250f) / 10f) * 10f;
                ChristmasMaxPerColonist = Mathf.Round(listing.SliderLabeled(
                    "DualSeasons_Settings_ChristmasMaxPerColonist".Translate(ChristmasMaxPerColonist.ToString("F0")),
                    ChristmasMaxPerColonist,
                    200f,
                    5000f) / 50f) * 50f;
                ChristmasMaxTotalBudget = Mathf.Round(listing.SliderLabeled(
                    "DualSeasons_Settings_ChristmasMaxTotal".Translate(ChristmasMaxTotalBudget.ToString("F0")),
                    ChristmasMaxTotalBudget,
                    1000f,
                    50000f) / 500f) * 500f;
                listing.CheckboxLabeled(
                    "DualSeasons_Settings_ChristmasNaughtyCoal".Translate(),
                    ref ChristmasNaughtyCoal,
                    "DualSeasons_Settings_ChristmasNaughtyCoalDesc".Translate());
            }

            listing.GapLine(12f);

            // ================= Section 3: Interface =================
            DrawSectionHeader(listing, "DualSeasons_Settings_InterfaceHeader".Translate());
            listing.CheckboxLabeled(
                "DualSeasons_Settings_ShowCalendarButton".Translate(),
                ref ShowCalendarButton,
                "DualSeasons_Settings_ShowCalendarButtonDesc".Translate());

            listing.GapLine(12f);

            // ================= Section 4: Debug & Testing Tools =================
            DrawSectionHeader(listing, "DualSeasons_Settings_DebugHeader".Translate());
            Rect simRow = listing.GetRect(28f);
            Widgets.Label(new Rect(simRow.x, simRow.y + 4f, simRow.width * 0.55f, 24f), "DualSeasons_Settings_SimulatedDate".Translate());
            string newSim = Widgets.TextField(
                new Rect(simRow.x + simRow.width * 0.56f, simRow.y, simRow.width * 0.28f, 26f),
                DebugSimulatedDate ?? string.Empty);
            if (newSim != DebugSimulatedDate)
            {
                DebugSimulatedDate = newSim;
                ThermalCalculator.Recache();
            }

            if (Widgets.ButtonText(
                    new Rect(simRow.x + simRow.width * 0.85f, simRow.y, simRow.width * 0.15f, 26f),
                    "DualSeasons_Settings_ClearDate".Translate()))
            {
                DebugSimulatedDate = string.Empty;
                ThermalCalculator.Recache();
            }

            if (!string.IsNullOrWhiteSpace(DebugSimulatedDate) && !DualSeasonsClock.TryParseIsoDate(DebugSimulatedDate, out _))
            {
                GUI.color = ColorLibrary.RedReadable;
                listing.Label("DualSeasons_Settings_SimulatedDateInvalid".Translate());
                GUI.color = Color.white;
            }

            listing.Gap(4f);
            bool inGame = Current.ProgramState == ProgramState.Playing && Current.Game != null;
            if (!inGame)
            {
                GUI.color = Color.gray;
                listing.Label("DualSeasons_Settings_TestRequiresGame".Translate());
                GUI.color = Color.white;
            }
            else
            {
                GameComponent_DualSeasons comp = Current.Game.GetComponent<GameComponent_DualSeasons>();
                if (listing.ButtonText("DualSeasons_Settings_ResetCelebrated".Translate()))
                {
                    if (comp != null)
                    {
                        comp.ClearCelebratedKeys();
                        Messages.Message("DualSeasons_Msg_CelebratedReset".Translate(), MessageTypeDefOf.TaskCompletion, false);
                    }
                }

                listing.Gap(4f);
                List<HolidayDef> allHolidays = GetSortedHolidays();
                for (int i = 0; i < allHolidays.Count; i++)
                {
                    HolidayDef h = allHolidays[i];
                    Rect row = listing.GetRect(26f);
                    Widgets.Label(new Rect(row.x, row.y + 3f, row.width - 150f, 22f), h.LabelCap + " — " + h.GetRwDateLabel());
                    if (Widgets.ButtonText(new Rect(row.xMax - 140f, row.y, 140f, 24f), "DualSeasons_Settings_TestButton".Translate()))
                    {
                        Map map = Find.CurrentMap ?? Find.AnyPlayerHomeMap;
                        if (map != null && comp != null)
                        {
                            comp.TryTriggerHoliday(h, map, isDebugTest: true);
                        }
                        else
                        {
                            Messages.Message("DualSeasons_Msg_NoActiveMap".Translate(), MessageTypeDefOf.RejectInput, false);
                        }
                    }
                }
            }

            listing.Gap(16f);
            cachedContentHeight = listing.CurHeight + 24f;
            listing.End();
            Widgets.EndScrollView();
        }

        private static void DrawSectionHeader(Listing_Standard listing, string text)
        {
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.95f, 0.88f, 0.65f);
            listing.Label(text);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            listing.Gap(2f);
        }

        public static List<HolidayDef> GetSortedHolidays()
        {
            return DefDatabase<HolidayDef>.AllDefsListForReading
                .OrderBy(h => h.sortOrder)
                .ThenBy(h => h.RwDayOfYear1To60)
                .ToList();
        }
    }
}
