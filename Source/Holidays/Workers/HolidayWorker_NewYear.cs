using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_NewYear : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            int colonists = GetColonistCount(map);
            ThingDef drinkDef = ResolveFestiveDrinkDef(out bool isWine);

            List<Thing> items = new List<Thing>();
            if (isWine && drinkDef.HasComp(typeof(CompQuality)))
            {
                int goodCount = colonists / 2;
                int normalCount = colonists - goodCount;
                items.AddRange(MakeStacks(drinkDef, normalCount, QualityCategory.Normal));
                items.AddRange(MakeStacks(drinkDef, goodCount, QualityCategory.Good));
            }
            else
            {
                items.AddRange(MakeStacks(drinkDef, colonists));
            }

            DropPodHelper.DropGroupedThingsSafely(map, items, out IntVec3 spot, out bool usedEdge);
            ApplyFestiveMood(map);

            string textKey = usedEdge ? "DualSeasons_Letter_NewYear_Edge" : "DualSeasons_Letter_NewYear_Text";
            SendStandardLetter(
                "DualSeasons_Letter_NewYear_Label".Translate(),
                textKey.Translate(colonists, drinkDef.label),
                LetterDefOf.PositiveEvent,
                new TargetInfo(spot, map));

            return true;
        }
    }
}
