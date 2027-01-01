using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_Thanksgiving : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            PawnKindDef turkeyKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Turkey");
            if (turkeyKind == null)
            {
                return false;
            }

            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            int maxTurkeys = settings != null ? settings.ThanksgivingMaxTurkeys : 15;
            bool manhunter = settings != null && settings.ThanksgivingManhunter;

            int colonists = GetColonistCount(map);
            int count = Math.Min(maxTurkeys, Math.Max(2, colonists + 2));

            if (!TryFindSpawnCell(map, out IntVec3 edgeCell))
            {
                edgeCell = map.Center;
            }

            List<Pawn> spawned = new List<Pawn>(count);
            for (int i = 0; i < count; i++)
            {
                Pawn turkey = PawnGenerator.GeneratePawn(turkeyKind, faction: null);
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(edgeCell, map, 5);
                if (!cell.IsValid || !cell.InBounds(map))
                {
                    cell = edgeCell;
                }

                GenSpawn.Spawn(turkey, cell, map);
                if (manhunter && turkey.mindState?.mentalStateHandler != null)
                {
                    turkey.mindState.mentalStateHandler.TryStartMentalState(
                        MentalStateDefOf.Manhunter,
                        reason: null,
                        forced: true);
                }

                spawned.Add(turkey);
            }

            TargetInfo lookTarget = spawned.Count > 0 ? new TargetInfo(spawned[0]) : new TargetInfo(edgeCell, map);
            if (manhunter)
            {
                SendStandardLetter(
                    "DualSeasons_Letter_Thanksgiving_RevengeLabel".Translate(),
                    "DualSeasons_Letter_Thanksgiving_RevengeText".Translate(spawned.Count),
                    LetterDefOf.ThreatSmall,
                    lookTarget);
            }
            else
            {
                SendStandardLetter(
                    "DualSeasons_Letter_Thanksgiving_Label".Translate(),
                    "DualSeasons_Letter_Thanksgiving_Text".Translate(spawned.Count),
                    LetterDefOf.PositiveEvent,
                    lookTarget);
            }

            return true;
        }
    }
}
