using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_Christmas : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            DualSeasonsSettings settings = DualSeasonsMod.Settings;
            int colonists = GetColonistCount(map);

            float wealth = map.wealthWatcher != null ? map.wealthWatcher.WealthTotal : 0f;
            float minPer = settings != null ? settings.ChristmasMinPerColonist : 50f;
            float maxPer = settings != null ? settings.ChristmasMaxPerColonist : 1500f;
            if (maxPer < minPer) maxPer = minPer;
            float maxTotal = settings != null ? settings.ChristmasMaxTotalBudget : 25000f;

            float rawBudget = wealth * 0.01f;
            float perColonistBudget = Mathf.Clamp(rawBudget / colonists, minPer, maxPer);
            float totalBudget = Mathf.Min(perColonistBudget * colonists, maxTotal);

            List<Thing> items = BuildGiftBundle(totalBudget, colonists);

            int naughtyCount = 0;
            bool coalEnabled = settings == null || settings.ChristmasNaughtyCoal;
            if (coalEnabled)
            {
                naughtyCount = AddNaughtySteelGifts(map, items);
            }

            DropPodHelper.DropGroupedThingsSafely(map, items, out IntVec3 spot, out bool usedEdge);
            ApplyFestiveMood(map);

            int roundedBudget = Mathf.RoundToInt(totalBudget);
            string textKey = naughtyCount > 0
                ? (usedEdge ? "DualSeasons_Letter_Christmas_CoalEdge" : "DualSeasons_Letter_Christmas_CoalText")
                : (usedEdge ? "DualSeasons_Letter_Christmas_Edge" : "DualSeasons_Letter_Christmas_Text");

            SendStandardLetter(
                "DualSeasons_Letter_Christmas_Label".Translate(),
                naughtyCount > 0
                    ? textKey.Translate(roundedBudget, naughtyCount)
                    : textKey.Translate(roundedBudget),
                LetterDefOf.PositiveEvent,
                new TargetInfo(spot, map));

            return true;
        }

        private static List<Thing> BuildGiftBundle(float budget, int colonists)
        {
            List<Thing> items = new List<Thing>();
            float remaining = budget;

            // 1. Festive chocolate for everyone (up to ~15% of budget, min 1 per colonist if affordable)
            int chocoCount = Math.Max(colonists, Mathf.FloorToInt((budget * 0.12f) / Math.Max(1f, ThingDefOf.Chocolate.BaseMarketValue)));
            chocoCount = Math.Min(chocoCount, 75);
            remaining -= SpendItem(items, ThingDefOf.Chocolate, chocoCount, remaining, allowPartial: true);

            // 2. Medicine (glitterworld bonus for wealthier colonies)
            if (remaining >= 150f && budget >= 1200f)
            {
                int ultraCount = Math.Min(10, Mathf.FloorToInt((budget * 0.12f) / Math.Max(1f, ThingDefOf.MedicineUltratech.BaseMarketValue)));
                if (ultraCount > 0)
                {
                    remaining -= SpendItem(items, ThingDefOf.MedicineUltratech, ultraCount, remaining, allowPartial: true);
                }
            }

            int medTarget = Math.Min(30, Mathf.Max(1, Mathf.FloorToInt((budget * 0.18f) / Math.Max(1f, ThingDefOf.MedicineIndustrial.BaseMarketValue))));
            remaining -= SpendItem(items, ThingDefOf.MedicineIndustrial, medTarget, remaining, allowPartial: true);

            // 3. Components (plus advanced component for rich colonies)
            if (remaining >= 300f && budget >= 1800f)
            {
                int advTarget = Math.Min(8, Mathf.FloorToInt((budget * 0.14f) / Math.Max(1f, ThingDefOf.ComponentSpacer.BaseMarketValue)));
                if (advTarget > 0)
                {
                    remaining -= SpendItem(items, ThingDefOf.ComponentSpacer, advTarget, remaining, allowPartial: true);
                }
            }

            int compTarget = Math.Min(40, Math.Max(1, Mathf.FloorToInt((budget * 0.25f) / Math.Max(1f, ThingDefOf.ComponentIndustrial.BaseMarketValue))));
            remaining -= SpendItem(items, ThingDefOf.ComponentIndustrial, compTarget, remaining, allowPartial: true);

            // 4. Nice quality apparel (1-2 pieces) when budget supports it
            if (remaining >= 160f)
            {
                int apparelCount = budget >= 2500f ? 2 : 1;
                for (int i = 0; i < apparelCount; i++)
                {
                    Thing giftApparel = TryMakeQualityGiftApparel(remaining);
                    if (giftApparel != null)
                    {
                        items.Add(giftApparel);
                        remaining -= giftApparel.MarketValue;
                    }
                }
            }

            // 5. Plasteel & Gold to cleanly absorb remaining budget without raw silver piles
            if (remaining >= ThingDefOf.Plasteel.BaseMarketValue)
            {
                int plasteelCount = Math.Min(250, Mathf.FloorToInt((remaining * 0.65f) / Math.Max(1f, ThingDefOf.Plasteel.BaseMarketValue)));
                if (plasteelCount > 0)
                {
                    remaining -= SpendItem(items, ThingDefOf.Plasteel, plasteelCount, remaining, allowPartial: true);
                }
            }

            if (remaining >= ThingDefOf.Gold.BaseMarketValue)
            {
                int goldCount = Math.Min(200, Mathf.FloorToInt(remaining / Math.Max(1f, ThingDefOf.Gold.BaseMarketValue)));
                if (goldCount > 0)
                {
                    remaining -= SpendItem(items, ThingDefOf.Gold, goldCount, remaining, allowPartial: true);
                }
            }

            // Top off any tiny leftover with chocolate
            if (remaining >= ThingDefOf.Chocolate.BaseMarketValue)
            {
                int extraChoco = Math.Min(40, Mathf.FloorToInt(remaining / Math.Max(1f, ThingDefOf.Chocolate.BaseMarketValue)));
                if (extraChoco > 0)
                {
                    items.AddRange(MakeStacks(ThingDefOf.Chocolate, extraChoco));
                }
            }

            if (items.Count == 0)
            {
                items.AddRange(MakeStacks(ThingDefOf.Chocolate, Math.Max(5, colonists)));
            }

            return items;
        }

        private static float SpendItem(List<Thing> items, ThingDef def, int desiredCount, float remainingBudget, bool allowPartial)
        {
            if (def == null || desiredCount <= 0 || remainingBudget <= 0f)
            {
                return 0f;
            }

            float unitValue = Math.Max(0.5f, def.BaseMarketValue);
            int maxAffordable = Mathf.FloorToInt(remainingBudget / unitValue);
            int count = Math.Min(desiredCount, maxAffordable);
            if (count <= 0 || (!allowPartial && count < desiredCount))
            {
                return 0f;
            }

            items.AddRange(MakeStacks(def, count));
            return count * unitValue;
        }

        private static Thing TryMakeQualityGiftApparel(float maxValue)
        {
            string[] preferredDefNames = { "Apparel_Parka", "Apparel_Jacket", "Apparel_Duster", "Apparel_Tuque" };
            List<ThingDef> candidates = new List<ThingDef>();
            for (int i = 0; i < preferredDefNames.Length; i++)
            {
                ThingDef apparelDef = DefDatabase<ThingDef>.GetNamedSilentFail(preferredDefNames[i]);
                if (apparelDef != null && apparelDef.IsApparel)
                {
                    candidates.Add(apparelDef);
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            ThingDef chosen = candidates.RandomElement();
            ThingDef stuff = chosen.MadeFromStuff ? (ThingDefOf.Cloth ?? GenStuff.DefaultStuffFor(chosen)) : null;
            Thing apparel = ThingMaker.MakeThing(chosen, stuff);
            CompQuality compQuality = apparel.TryGetComp<CompQuality>();
            if (compQuality != null)
            {
                QualityCategory quality = Rand.Chance(0.35f) ? QualityCategory.Excellent : QualityCategory.Good;
                compQuality.SetQuality(quality, ArtGenerationContext.Outsider);
            }

            if (apparel.MarketValue > maxValue * 1.15f)
            {
                apparel.Destroy();
                return null;
            }

            return apparel;
        }

        private static int AddNaughtySteelGifts(Map map, List<Thing> items)
        {
            int naughtyCount = 0;
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                if (p?.story?.traits == null)
                {
                    continue;
                }

                if (p.story.traits.HasTrait(TraitDefOf.Pyromaniac) || p.story.traits.HasTrait(TraitDefOf.Bloodlust))
                {
                    naughtyCount++;
                }
            }

            if (naughtyCount > 0)
            {
                items.AddRange(MakeStacks(ThingDefOf.Steel, naughtyCount * 5));
            }

            return naughtyCount;
        }
    }
}
