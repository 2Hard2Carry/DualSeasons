using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public static class DropPodHelper
    {
        private const int MaxStacksPerPod = 6;
        private const int MaxPodCount = 6;

        public static bool DropGroupedThingsSafely(Map map, List<Thing> items, out IntVec3 deliveredSpot, out bool usedEdgeFallback)
        {
            deliveredSpot = IntVec3.Invalid;
            usedEdgeFallback = false;

            if (map == null || items == null || items.Count == 0)
            {
                return false;
            }

            List<List<Thing>> groups = GroupItems(items);

            if (TryFindSafeUnroofedDropSpot(map, out IntVec3 dropSpot))
            {
                DropPodUtility.DropThingGroupsNear(
                    dropCenter: dropSpot,
                    map: map,
                    thingsGroups: groups,
                    openDelay: 110,
                    instaDrop: false,
                    leaveSlag: false,
                    canRoofPunch: false,
                    forbid: false,
                    allowFogged: false,
                    canTransfer: false,
                    faction: null);
                deliveredSpot = dropSpot;
                return true;
            }

            // Final fallback for fully roofed / subterranean maps: place cleanly near an accessible edge cell.
            usedEdgeFallback = true;
            if (!TryFindAccessibleEdgeCell(map, out IntVec3 edgeCell))
            {
                edgeCell = map.Center;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Thing thing = items[i];
                if (thing != null && !thing.Destroyed)
                {
                    GenPlace.TryPlaceThing(thing, edgeCell, map, ThingPlaceMode.Near);
                }
            }

            deliveredSpot = edgeCell;
            return true;
        }

        private static List<List<Thing>> GroupItems(List<Thing> items)
        {
            List<List<Thing>> groups = new List<List<Thing>>();
            if (items.Count <= MaxStacksPerPod)
            {
                groups.Add(new List<Thing>(items));
                return groups;
            }

            int desiredPods = (items.Count + MaxStacksPerPod - 1) / MaxStacksPerPod;
            if (desiredPods > MaxPodCount)
            {
                desiredPods = MaxPodCount;
            }

            for (int i = 0; i < desiredPods; i++)
            {
                groups.Add(new List<Thing>());
            }

            for (int i = 0; i < items.Count; i++)
            {
                groups[i % desiredPods].Add(items[i]);
            }

            return groups;
        }

        private static bool TryFindSafeUnroofedDropSpot(Map map, out IntVec3 spot)
        {
            spot = IntVec3.Invalid;

            // 1. Prefer powered orbital trade beacon / trade drop spot if unroofed.
            IntVec3 anchor = DropCellFinder.TradeDropSpot(map);
            if (anchor.IsValid && TryFindUnroofedNear(anchor, map, out spot))
            {
                return true;
            }

            // 2. Try safe landing spot close to the colony.
            IntVec3 close = DropCellFinder.TryFindSafeLandingSpotCloseToColony(map, IntVec2.One, Faction.OfPlayer, borderWidth: 2);
            if (close.IsValid && IsSafeOpenCell(close, map))
            {
                spot = close;
                return true;
            }

            // 3. Try around map center.
            if (TryFindUnroofedNear(map.Center, map, out spot))
            {
                return true;
            }

            // 4. Random unroofed non-fogged standable cell anywhere on map.
            if (CellFinder.TryFindRandomCell(map, c => IsSafeOpenCell(c, map), out IntVec3 randomOpen))
            {
                spot = randomOpen;
                return true;
            }

            return false;
        }

        private static bool TryFindUnroofedNear(IntVec3 center, Map map, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (!center.IsValid)
            {
                return false;
            }

            if (DropCellFinder.TryFindDropSpotNear(
                    center,
                    map,
                    out IntVec3 candidate,
                    allowFogged: false,
                    canRoofPunch: false,
                    allowIndoors: false,
                    size: null,
                    mustBeReachableFromCenter: false)
                && IsSafeOpenCell(candidate, map))
            {
                result = candidate;
                return true;
            }

            return false;
        }

        private static bool IsSafeOpenCell(IntVec3 c, Map map)
        {
            if (!c.InBounds(map) || c.Fogged(map) || !c.Standable(map))
            {
                return false;
            }

            RoofDef roof = map.roofGrid.RoofAt(c);
            if (roof != null)
            {
                // Avoid thick roofs (overhead mountain / modded heavy steel roofs) and any roofed tiles.
                return false;
            }

            return true;
        }

        public static bool TryFindAccessibleEdgeCell(Map map, out IntVec3 edgeCell)
        {
            if (RCellFinder.TryFindRandomPawnEntryCell(out edgeCell, map, CellFinder.EdgeRoadChance_Friendly, allowFogged: false, extraValidator: null))
            {
                return true;
            }

            if (RCellFinder.TryFindRandomPawnEntryCell(out edgeCell, map, CellFinder.EdgeRoadChance_Ignore, allowFogged: true, extraValidator: null))
            {
                return true;
            }

            return CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, CellFinder.EdgeRoadChance_Ignore, out edgeCell);
        }
    }
}
