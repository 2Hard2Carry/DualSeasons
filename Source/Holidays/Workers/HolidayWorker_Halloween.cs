using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace DualSeasons
{
    public class HolidayWorker_Halloween : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            bool onlyNoThreats = settings != null && settings.HalloweenOnlyWhenNoThreats;

            if (!isDebugTest && onlyNoThreats
                && GenHostility.AnyHostileActiveThreatToPlayer(map, countDormantPawnsAsHostile: false, canBeFogged: false))
            {
                GameComponent_DualSeasons comp = Current.Game?.GetComponent<GameComponent_DualSeasons>();
                if (comp != null)
                {
                    comp.MarkDeferred(def);
                }

                return false;
            }

            if (settings != null && settings.HalloweenEerieWeather && map.weatherManager != null && WeatherDefOf.Fog != null)
            {
                map.weatherManager.TransitionTo(WeatherDefOf.Fog);
            }

            if (ModsConfig.AnomalyActive)
            {
                return ExecuteAnomalyShamblerAssault(map, settings);
            }

            return ExecuteNoAnomalyFallback(map, settings);
        }

        private static bool ExecuteAnomalyShamblerAssault(Map map, DualSeasonsSettings settings)
        {
            float mult = settings != null ? settings.HalloweenThreatMultiplier : 0.5f;
            int maxEntities = settings != null ? settings.HalloweenMaxEntities : 25;

            PawnKindDef swarmer = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerSwarmer");
            PawnKindDef soldier = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerSoldier");
            PawnKindDef gorehulk = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerGorehulk");

            if (swarmer == null)
            {
                // Anomaly active but expected def missing — safe fallback without red error.
                return ExecuteNoAnomalyFallback(map, settings);
            }

            float budget = Math.Max(swarmer.combatPower, StorytellerUtility.DefaultThreatPointsNow(map) * mult);
            List<PawnKindDef> roster = BuildShamblerRoster(budget, maxEntities, swarmer, soldier, gorehulk);

            Faction entitiesFaction = Find.FactionManager.OfEntities ?? Find.FactionManager.OfAncientsHostile;
            if (!TryFindSpawnCell(map, out IntVec3 entryCell))
            {
                entryCell = map.Center;
            }

            List<Pawn> spawned = new List<Pawn>(roster.Count);
            for (int i = 0; i < roster.Count; i++)
            {
                PawnGenerationRequest req = new PawnGenerationRequest(
                    kind: roster[i],
                    faction: entitiesFaction,
                    context: PawnGenerationContext.NonPlayer,
                    tile: map.Tile,
                    forceGenerateNewPawn: true,
                    allowDead: false,
                    allowDowned: false);

                Pawn shambler = PawnGenerator.GeneratePawn(req);
                IntVec3 spawnPos = CellFinder.RandomClosewalkCellNear(entryCell, map, 5);
                if (!spawnPos.IsValid || !spawnPos.InBounds(map))
                {
                    spawnPos = entryCell;
                }

                GenSpawn.Spawn(shambler, spawnPos, map);
                spawned.Add(shambler);
            }

            if (spawned.Count > 0 && entitiesFaction != null)
            {
                LordMaker.MakeNewLord(entitiesFaction, new LordJob_ShamblerAssault(), map, spawned);
            }

            TargetInfo lookTarget = spawned.Count > 0 ? new TargetInfo(spawned[0]) : new TargetInfo(entryCell, map);
            SendStandardLetter(
                "DualSeasons_Letter_Halloween_ShamblersLabel".Translate(),
                "DualSeasons_Letter_Halloween_ShamblersText".Translate(spawned.Count),
                LetterDefOf.ThreatBig,
                lookTarget);

            return true;
        }

        // Caps entity count to protect TPS; when budget exceeds cap * swarmer power, upgrades to tougher variants.
        private static List<PawnKindDef> BuildShamblerRoster(
            float budget,
            int maxEntities,
            PawnKindDef swarmer,
            PawnKindDef soldier,
            PawnKindDef gorehulk)
        {
            List<PawnKindDef> roster = new List<PawnKindDef>();
            if (maxEntities < 1)
            {
                maxEntities = 1;
            }

            float swarmerCost = Math.Max(10f, swarmer.combatPower);
            float soldierCost = soldier != null ? Math.Max(swarmerCost, soldier.combatPower) : swarmerCost;
            float gorehulkCost = gorehulk != null ? Math.Max(soldierCost, gorehulk.combatPower) : soldierCost;

            int desiredCount = Math.Min(maxEntities, Math.Max(1, (int)Math.Round(budget / swarmerCost)));
            float remaining = budget;

            for (int i = 0; i < desiredCount; i++)
            {
                roster.Add(swarmer);
                remaining -= swarmerCost;
            }

            // First pass: upgrade swarmers to soldiers while remaining points allow.
            if (soldier != null)
            {
                float upgradeDiff = soldierCost - swarmerCost;
                for (int i = 0; i < roster.Count && upgradeDiff > 0f && remaining >= upgradeDiff; i++)
                {
                    roster[i] = soldier;
                    remaining -= upgradeDiff;
                }
            }

            // Second pass: upgrade to gorehulks to soak surplus budget without raising pawn count.
            if (gorehulk != null)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    float currentCost = roster[i] == soldier ? soldierCost : swarmerCost;
                    float upgradeDiff = gorehulkCost - currentCost;
                    if (upgradeDiff > 0f && remaining >= upgradeDiff)
                    {
                        roster[i] = gorehulk;
                        remaining -= upgradeDiff;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            return roster;
        }

        private static bool ExecuteNoAnomalyFallback(Map map, DualSeasonsSettings settings)
        {
            HalloweenNoAnomalyBehavior mode = settings != null
                ? settings.HalloweenNoAnomalyMode
                : HalloweenNoAnomalyBehavior.Treat;

            if (mode == HalloweenNoAnomalyBehavior.Treat)
            {
                int count = GetColonistCount(map) * 2;
                List<Thing> candy = MakeStacks(ThingDefOf.Chocolate, count);
                DropPodHelper.DropGroupedThingsSafely(map, candy, out IntVec3 spot, out bool usedEdge);

                string textKey = usedEdge ? "DualSeasons_Letter_Halloween_TreatEdge" : "DualSeasons_Letter_Halloween_TreatText";
                SendStandardLetter(
                    "DualSeasons_Letter_Halloween_TreatLabel".Translate(),
                    textKey.Translate(count),
                    LetterDefOf.PositiveEvent,
                    new TargetInfo(spot, map));
            }
            else
            {
                SendStandardLetter(
                    "DualSeasons_Letter_Halloween_TrickLabel".Translate(),
                    "DualSeasons_Letter_Halloween_TrickText".Translate(),
                    LetterDefOf.NeutralEvent,
                    TargetInfo.Invalid);
            }

            return true;
        }
    }
}
