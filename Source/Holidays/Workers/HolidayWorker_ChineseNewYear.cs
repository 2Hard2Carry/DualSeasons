using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_ChineseNewYear : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            int colonists = GetColonistCount(map);
            float wealth = map.wealthWatcher != null ? map.wealthWatcher.WealthTotal : 0f;
            int silverAmount = Mathf.Clamp(Mathf.RoundToInt(colonists * 60f + wealth * 0.002f), 100, 3000);

            List<Thing> items = MakeStacks(ThingDefOf.Silver, silverAmount);
            DropPodHelper.DropGroupedThingsSafely(map, items, out IntVec3 spot, out bool usedEdge);
            ApplyFestiveMood(map);

            string textKey = usedEdge ? "DualSeasons_Letter_ChineseNewYear_Edge" : "DualSeasons_Letter_ChineseNewYear_Text";
            SendStandardLetter(
                "DualSeasons_Letter_ChineseNewYear_Label".Translate(),
                textKey.Translate(silverAmount),
                LetterDefOf.PositiveEvent,
                new TargetInfo(spot, map));

            return true;
        }
    }
}
