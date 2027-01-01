using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace DualSeasons
{
    public class HolidayWorker_StPatricks : HolidayWorker
    {
        private static readonly Color StPatricksGreen = new Color(0.18f, 0.62f, 0.24f);

        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            Faction faction = FindFriendlyHumanlikeFaction();
            if (faction == null)
            {
                // Safe fallback: no friendly active faction exists on this world.
                List<Thing> fallbackBeer = MakeStacks(ThingDefOf.Beer, 12);
                DropPodHelper.DropGroupedThingsSafely(map, fallbackBeer, out IntVec3 dropSpot, out bool usedEdge);
                Log.Message(
                    "[DualSeasons] St. Patrick's Day branch: beer drop-pod fallback (no friendly humanlike faction found; " +
                    "12 beer, usedEdge=" + usedEdge + ", spot=" + dropSpot + ", isDebugTest=" + isDebugTest + ").");
                SendStandardLetter(
                    "DualSeasons_Letter_StPatricks_FallbackLabel".Translate(),
                    "DualSeasons_Letter_StPatricks_FallbackText".Translate(),
                    LetterDefOf.NeutralEvent,
                    new TargetInfo(dropSpot, map));
                return true;
            }

            if (!TryFindSpawnCell(map, out IntVec3 entryCell))
            {
                entryCell = map.Center;
            }

            PawnKindDef kind = faction.def?.basicMemberKind ?? PawnKindDefOf.Villager;
            PawnGenerationRequest request = new PawnGenerationRequest(
                kind: kind,
                faction: faction,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                mustBeCapableOfViolence: false,
                dontGiveWeapon: true);

            Pawn brewer = PawnGenerator.GeneratePawn(request);
            DyeApparelGreen(brewer);
            PopulateBrewerStock(brewer, faction, map);

            GenSpawn.Spawn(brewer, entryCell, map);

            IntVec3 chillSpot;
            if (!RCellFinder.TryFindRandomSpotJustOutsideColony(brewer, out chillSpot))
            {
                chillSpot = map.Center;
            }

            LordMaker.MakeNewLord(
                faction,
                new LordJob_TradeWithColony(faction, chillSpot),
                map,
                new List<Pawn> { brewer });

            Log.Message(
                "[DualSeasons] St. Patrick's Day branch: friendly green brewer arrival (" +
                brewer.LabelShortCap + " from " + faction.Name + ", entryCell=" + entryCell +
                ", isDebugTest=" + isDebugTest + ").");

            SendStandardLetter(
                "DualSeasons_Letter_StPatricks_Label".Translate(),
                "DualSeasons_Letter_StPatricks_Text".Translate(brewer.LabelShortCap, faction.Name),
                LetterDefOf.PositiveEvent,
                new TargetInfo(brewer));

            return true;
        }

        private static Faction FindFriendlyHumanlikeFaction()
        {
            Faction candidate = Find.FactionManager.RandomNonHostileFaction(
                allowHidden: false,
                allowDefeated: false,
                allowNonHumanlike: false,
                minTechLevel: TechLevel.Undefined);

            if (candidate != null && !candidate.IsPlayer && !candidate.HostileTo(Faction.OfPlayer))
            {
                return candidate;
            }

            return null;
        }

        private static void DyeApparelGreen(Pawn pawn)
        {
            if (pawn?.apparel == null)
            {
                return;
            }

            List<Apparel> worn = pawn.apparel.WornApparel;
            if (worn == null)
            {
                return;
            }

            for (int i = 0; i < worn.Count; i++)
            {
                Apparel item = worn[i];
                if (item != null && item.TryGetComp<CompColorable>() != null)
                {
                    item.SetColor(StPatricksGreen, reportFailure: false);
                }
            }
        }

        private static void PopulateBrewerStock(Pawn brewer, Faction faction, Map map)
        {
            if (brewer.trader == null)
            {
                brewer.trader = new Pawn_TraderTracker(brewer);
            }

            brewer.trader.traderKind = DualSeasonsDefOf.DualSeasons_StPatricksTrader;
            if (brewer.mindState != null)
            {
                brewer.mindState.wantsToTradeWithColony = true;
            }

            ThingSetMakerParams parms = default(ThingSetMakerParams);
            parms.traderDef = DualSeasonsDefOf.DualSeasons_StPatricksTrader;
            parms.tile = map.Tile;
            parms.makingFaction = faction;

            List<Thing> generated = ThingSetMakerDefOf.TraderStock.root.Generate(parms);
            if (generated != null && brewer.inventory != null)
            {
                for (int i = 0; i < generated.Count; i++)
                {
                    Thing thing = generated[i];
                    if (thing != null && !brewer.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true))
                    {
                        thing.Destroy();
                    }
                }
            }

            // Softly add wine if VFE - Medieval 2 or VFE - Medieval is loaded.
            ThingDef wineDef = DefDatabase<ThingDef>.GetNamedSilentFail("VFEM2_Wine")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("VFEM_Wine");
            if (wineDef != null && brewer.inventory != null)
            {
                int wineCount = Rand.RangeInclusive(12, 24);
                List<Thing> wineStacks = wineDef.HasComp(typeof(CompQuality))
                    ? MakeStacks(wineDef, wineCount, QualityCategory.Normal)
                    : MakeStacks(wineDef, wineCount);

                for (int i = 0; i < wineStacks.Count; i++)
                {
                    Thing wine = wineStacks[i];
                    if (wine != null && !brewer.inventory.innerContainer.TryAdd(wine, canMergeWithExistingStacks: true))
                    {
                        wine.Destroy();
                    }
                }
            }
        }
    }
}
