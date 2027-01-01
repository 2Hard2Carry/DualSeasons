using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public class DualSeasonsMod : Mod
    {
        public const string HarmonyId = "2Hard2Carry.DualSeasons";

        public static DualSeasonsSettings Settings { get; private set; }

        public DualSeasonsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<DualSeasonsSettings>();
            ThermalCalculator.Recache();
        }

        public override string SettingsCategory()
        {
            return "DualSeasons_ModTitle".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.DoWindowContents(inRect);
        }

        public override void WriteSettings()
        {
            base.WriteSettings();
            ThermalCalculator.Recache();
        }
    }

    [StaticConstructorOnStartup]
    public static class DualSeasonsBootstrap
    {
        static DualSeasonsBootstrap()
        {
            Harmony harmony = new Harmony(DualSeasonsMod.HarmonyId);
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            DualSeasonsClock.RefreshRealDateNow();
            ThermalCalculator.Recache();
        }
    }
}
