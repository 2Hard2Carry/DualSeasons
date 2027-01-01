using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public abstract class HolidayWorker
    {
        public const int FestiveMoodDurationTicks = 60000; // 1 full in-game day

        public abstract bool TryExecute(Map map, HolidayDef def, bool isDebugTest);

        protected static void ApplyFestiveMood(Map map)
        {
            if (map == null || map.gameConditionManager == null)
            {
                return;
            }

            GameConditionDef condDef = DualSeasonsDefOf.DualSeasons_FestiveMood;
            if (condDef == null)
            {
                return;
            }

            GameCondition existing = map.gameConditionManager.GetActiveCondition(condDef);
            if (existing != null)
            {
                if (existing.TicksLeft < FestiveMoodDurationTicks)
                {
                    existing.Duration = existing.TicksPassed + FestiveMoodDurationTicks;
                }

                return;
            }

            GameCondition cond = GameConditionMaker.MakeCondition(condDef, FestiveMoodDurationTicks);
            map.gameConditionManager.RegisterCondition(cond);
        }

        // Soft check order: VFEM2_Wine -> VFEM_Wine -> vanilla Beer
        protected static ThingDef ResolveFestiveDrinkDef(out bool isWine)
        {
            ThingDef wine2 = DefDatabase<ThingDef>.GetNamedSilentFail("VFEM2_Wine");
            if (wine2 != null)
            {
                isWine = true;
                return wine2;
            }

            ThingDef wine1 = DefDatabase<ThingDef>.GetNamedSilentFail("VFEM_Wine");
            if (wine1 != null)
            {
                isWine = true;
                return wine1;
            }

            isWine = false;
            return ThingDefOf.Beer;
        }

        protected static int GetColonistCount(Map map)
        {
            if (map == null || map.mapPawns == null)
            {
                return 1;
            }

            int count = map.mapPawns.FreeColonistsCount;
            return count < 1 ? 1 : count;
        }

        protected static List<Thing> MakeStacks(ThingDef def, int totalCount, QualityCategory? fixedQuality = null)
        {
            List<Thing> result = new List<Thing>();
            if (def == null || totalCount <= 0)
            {
                return result;
            }

            int stackLimit = def.stackLimit > 0 ? def.stackLimit : 1;
            int remaining = totalCount;
            while (remaining > 0)
            {
                int batch = Math.Min(remaining, stackLimit);
                Thing thing = ThingMaker.MakeThing(def);
                thing.stackCount = batch;

                if (fixedQuality.HasValue)
                {
                    CompQuality compQuality = thing.TryGetComp<CompQuality>();
                    if (compQuality != null)
                    {
                        compQuality.SetQuality(fixedQuality.Value, ArtGenerationContext.Outsider);
                    }
                }

                result.Add(thing);
                remaining -= batch;
            }

            return result;
        }

        protected static bool TryFindSpawnCell(Map map, out IntVec3 cell)
        {
            return DropPodHelper.TryFindAccessibleEdgeCell(map, out cell);
        }

        protected static void SendStandardLetter(string label, string text, LetterDef letterDef, TargetInfo lookTarget)
        {
            if (lookTarget.IsValid)
            {
                Find.LetterStack.ReceiveLetter(label, text, letterDef, lookTarget);
            }
            else
            {
                Find.LetterStack.ReceiveLetter(label, text, letterDef);
            }
        }
    }
}
