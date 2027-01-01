using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace DualSeasons
{
    [HarmonyPatch(typeof(GenTemperature), nameof(GenTemperature.GetTemperatureFromSeasonAtTile))]
    public static class Patch_GenTemperature_GetTemperatureFromSeasonAtTile
    {
        public static void Postfix(PlanetTile tile, ref float __result)
        {
            if (Current.ProgramState != ProgramState.Playing)
            {
                return;
            }

            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            if (settings == null || !settings.EnableCombinedTemperature)
            {
                return;
            }

            __result += ThermalCalculator.GetExtraOffsetForTile(tile);
        }
    }
}
