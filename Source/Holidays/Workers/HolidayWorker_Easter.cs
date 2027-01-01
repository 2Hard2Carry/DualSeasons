using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_Easter : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            int colonists = GetColonistCount(map);
            List<Thing> items = MakeStacks(ThingDefOf.Chocolate, colonists);
            DropPodHelper.DropGroupedThingsSafely(map, items, out IntVec3 spot, out bool usedEdge);

            int spawnedHares = 0;
            bool spawnHares = DualSeasonsMod.Settings != null && DualSeasonsMod.Settings.EasterSpawnHares;
            if (spawnHares)
            {
                PawnKindDef hareKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Hare");
                if (hareKind != null && TryFindSpawnCell(map, out IntVec3 edgeCell))
                {
                    int hareCount = Rand.RangeInclusive(2, 3);
                    for (int i = 0; i < hareCount; i++)
                    {
                        Pawn hare = PawnGenerator.GeneratePawn(hareKind, faction: null);
                        IntVec3 cell = CellFinder.RandomClosewalkCellNear(edgeCell, map, 4);
                        if (!cell.IsValid || !cell.InBounds(map))
                        {
                            cell = edgeCell;
                        }

                        GenSpawn.Spawn(hare, cell, map);
                        spawnedHares++;
                    }
                }
            }

            string textKey = spawnedHares > 0
                ? (usedEdge ? "DualSeasons_Letter_Easter_HaresEdge" : "DualSeasons_Letter_Easter_HaresText")
                : (usedEdge ? "DualSeasons_Letter_Easter_Edge" : "DualSeasons_Letter_Easter_Text");

            SendStandardLetter(
                "DualSeasons_Letter_Easter_Label".Translate(),
                spawnedHares > 0
                    ? textKey.Translate(colonists, spawnedHares)
                    : textKey.Translate(colonists),
                LetterDefOf.PositiveEvent,
                new TargetInfo(spot, map));

            return true;
        }
    }
}
