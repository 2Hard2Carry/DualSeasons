using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_AprilFools : HolidayWorker
    {
        private const int MinDelayTicks = 4 * GenDate.TicksPerHour; // 10,000 ticks (4 in-game hours)
        private const int MaxDelayTicks = 8 * GenDate.TicksPerHour; // 20,000 ticks (8 in-game hours)
        private const float ThreatPointsMultiplier = 10f;
        private const float QueryFailureFallbackPoints = 100f;
        private const float DefaultBaselineCombatPower = 80f;
        private const int MinDistinctKinds = 5;
        private const int MaxDistinctKinds = 7;
        public const int MinEnemyCount = 2;

        // Known defName for [RH2] Faction: V.O.I.D. (soft match only; zero hard dependency).
        private const string KnownVoidFactionDefName = "RH_VOID";

        private static readonly string[] FallbackVanillaKindDefNames =
        {
            "Pirate",
            "Mercenary_Gunner",
            "Mercenary_Sniper",
            "Mercenary_Slasher",
            "Grenadier_Destructive",
            "Mercenary_Heavy",
            "Scavenger"
        };

        private static readonly Regex VoidAcronymRegex = new Regex(
            @"(?<![A-Za-z0-9])V\.O\.I\.D\.?(?![A-Za-z0-9])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex VoidWordRegex = new Regex(
            @"(?<![A-Za-z0-9-])VOID(?![A-Za-z0-9-])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex VoidDefNameTokenRegex = new Regex(
            @"(?<![A-Za-z0-9-])VOID(?![A-Za-z0-9-])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly string[] ExcludedVoidSubstrings =
        {
            "touched",
            "cult",
            "horax",
            "entit",
            "anomal",
            "monolith",
            "shard",
            "nerotonin",
            "horde"
        };

        private struct WeightedKindOption
        {
            public PawnKindDef Kind;
            public string Label;
            public float Power;
            public float Weight;
        }

        private struct CompositionEntry
        {
            public string Label;
            public int Count;
            public float Power;
        }

        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            GameComponent_DualSeasons comp = Current.Game?.GetComponent<GameComponent_DualSeasons>();
            if (comp != null)
            {
                comp.EndActiveAprilFoolsDecoyQuest();
            }

            Faction chosenFaction = SelectThreatFaction();
            string plainFactionName = GetUsableFactionName(chosenFaction);
            string plainColonyName = ResolveTargetColonyName(map);
            float fakePoints = ComputeFakeThreatPoints(map);
            string composition = GenerateComposition(chosenFaction, fakePoints, out int totalCount);

            if (isDebugTest)
            {
                string debugFaction = chosenFaction != null
                    ? plainFactionName + " (" + (chosenFaction.def != null ? chosenFaction.def.defName : "no-def") + ")"
                    : "<independent>";
                Log.Message(
                    "[DualSeasons] April Fools debug: chosenFaction=" + debugFaction +
                    ", colony=" + plainColonyName +
                    ", fakePoints=" + fakePoints.ToString("0.#") +
                    ", totalUnits=" + totalCount +
                    ", composition=[" + composition + "].");
            }

            string questTitle = BuildQuestTitle(plainFactionName);
            string coloredFactionName = ColorizeFactionName(plainFactionName);
            string coloredColonyName = ColorizeColonyName(plainColonyName);

            Quest decoyQuest = CreateAndStartDecoyQuest(
                questTitle,
                plainFactionName,
                plainColonyName,
                composition,
                coloredFactionName,
                coloredColonyName);

            // Red ThreatBig alarm linked to the decoy quest (zero enemies, zero Lords, zero world sites, no faction side effects).
            if (Find.LetterStack != null)
            {
                Find.LetterStack.ReceiveLetter(
                    "DualSeasons_Letter_AprilFools_AlarmLabel".Translate(),
                    BuildAlarmText(coloredFactionName, coloredColonyName, composition),
                    LetterDefOf.ThreatBig,
                    LookTargets.Invalid,
                    relatedFaction: null,
                    quest: decoyQuest);
            }

            if (comp != null && Find.TickManager != null)
            {
                int delay = Rand.RangeInclusive(MinDelayTicks, MaxDelayTicks);
                comp.ScheduleAprilFoolsResolution(
                    Find.TickManager.TicksGame + delay,
                    decoyQuest,
                    composition,
                    plainColonyName,
                    totalCount,
                    chosenFaction);
            }

            return true;
        }

        public static Faction SelectThreatFaction()
        {
            // Priority 1: V.O.I.D. (soft runtime check only).
            Faction voidFaction = FindHostileVoidFaction();
            if (voidFaction != null)
            {
                return voidFaction;
            }

            // Priority 2: Random eligible hostile world faction capable of combat raids.
            return FindRandomEligibleHostileFaction();
        }

        public static Faction FindHostileVoidFaction()
        {
            if (Find.FactionManager == null || Faction.OfPlayer == null)
            {
                return null;
            }

            List<Faction> factions = Find.FactionManager.AllFactionsListForReading;
            if (factions == null || factions.Count == 0)
            {
                return null;
            }

            // Pass 1: exact known defName from [RH2] Faction: V.O.I.D.
            for (int i = 0; i < factions.Count; i++)
            {
                Faction f = factions[i];
                if (!IsFactionValidAndHostile(f) || f.temporary || f.def == null)
                {
                    continue;
                }

                if (string.Equals(f.def.defName, KnownVoidFactionDefName, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrEmpty(f.Name))
                {
                    return f;
                }
            }

            // Pass 2: conservative acronym/word match on Name, def.label, or def.defName.
            for (int i = 0; i < factions.Count; i++)
            {
                Faction f = factions[i];
                if (!IsFactionValidAndHostile(f) || f.temporary || string.IsNullOrEmpty(f.Name))
                {
                    continue;
                }

                if (MatchesVoidIdentity(f))
                {
                    return f;
                }
            }

            return null;
        }

        public static Faction FindRandomEligibleHostileFaction()
        {
            if (Find.FactionManager == null || Faction.OfPlayer == null)
            {
                return null;
            }

            List<Faction> factions = Find.FactionManager.AllFactionsListForReading;
            if (factions == null || factions.Count == 0)
            {
                return null;
            }

            List<Faction> visibleCandidates = null;
            List<Faction> hiddenCandidates = null;

            for (int i = 0; i < factions.Count; i++)
            {
                Faction f = factions[i];
                if (!IsRaidCapableHostileFaction(f))
                {
                    continue;
                }

                bool isHidden = f.Hidden || f.def.hidden;
                if (!isHidden)
                {
                    if (visibleCandidates == null)
                    {
                        visibleCandidates = new List<Faction>();
                    }

                    visibleCandidates.Add(f);
                }
                else
                {
                    if (hiddenCandidates == null)
                    {
                        hiddenCandidates = new List<Faction>();
                    }

                    hiddenCandidates.Add(f);
                }
            }

            if (visibleCandidates != null && visibleCandidates.Count > 0)
            {
                return visibleCandidates.RandomElement();
            }

            if (hiddenCandidates != null && hiddenCandidates.Count > 0)
            {
                return hiddenCandidates.RandomElement();
            }

            // Priority 3: independent hostile group fallback.
            return null;
        }

        public static bool IsFactionValidAndHostile(Faction faction)
        {
            if (faction == null || faction.defeated || faction.deactivated || faction.IsPlayer)
            {
                return false;
            }

            if (faction.def != null && faction.def.isPlayer)
            {
                return false;
            }

            Faction playerFaction = Faction.OfPlayer;
            if (playerFaction == null || faction == playerFaction)
            {
                return false;
            }

            return faction.HostileTo(playerFaction);
        }

        private static bool IsRaidCapableHostileFaction(Faction faction)
        {
            if (!IsFactionValidAndHostile(faction) || faction.temporary || faction.def == null)
            {
                return false;
            }

            if (faction.def.raidsForbidden || string.IsNullOrEmpty(faction.Name))
            {
                return false;
            }

            return HasValidCombatPawnGroupMaker(faction.def);
        }

        private static bool HasValidCombatPawnGroupMaker(FactionDef def)
        {
            List<PawnGroupMaker> makers = def?.pawnGroupMakers;
            if (makers == null || makers.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < makers.Count; i++)
            {
                if (IsValidCombatMaker(makers[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidCombatMaker(PawnGroupMaker maker)
        {
            if (maker == null || maker.kindDef != PawnGroupKindDefOf.Combat || maker.commonality <= 0f)
            {
                return false;
            }

            List<PawnGenOption> options = maker.options;
            if (options == null || options.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < options.Count; i++)
            {
                PawnGenOption opt = options[i];
                if (opt != null && opt.kind != null && opt.selectionWeight > 0f && GetValidOptionCombatPower(opt) > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetUsableFactionName(Faction faction)
        {
            if (!IsFactionValidAndHostile(faction) || string.IsNullOrEmpty(faction.Name))
            {
                return null;
            }

            string plain = ColoredText.StripTags(faction.Name);
            return string.IsNullOrWhiteSpace(plain) ? null : plain;
        }

        public static string ResolveTargetColonyName(Map map)
        {
            if (map != null && Find.WorldObjects != null)
            {
                Settlement settlement = Find.WorldObjects.SettlementAt(map.Tile);
                if (settlement != null && !string.IsNullOrEmpty(settlement.Name))
                {
                    string plainSettlement = ColoredText.StripTags(settlement.Name);
                    if (!string.IsNullOrWhiteSpace(plainSettlement))
                    {
                        return plainSettlement;
                    }
                }
            }

            if (map?.Parent != null && !string.IsNullOrEmpty(map.Parent.Label))
            {
                string plainParent = ColoredText.StripTags(map.Parent.Label);
                if (!string.IsNullOrWhiteSpace(plainParent))
                {
                    return plainParent;
                }
            }

            return ColoredText.StripTags("DualSeasons_AprilFools_DefaultColonyName".Translate().ToString());
        }

        public static string ColorizeFactionName(string plainFactionName)
        {
            if (string.IsNullOrEmpty(plainFactionName))
            {
                return null;
            }

            return ColoredText.Colorize(plainFactionName, ColoredText.FactionColor_Hostile);
        }

        public static string ColorizeColonyName(string plainColonyName)
        {
            string safe = !string.IsNullOrWhiteSpace(plainColonyName)
                ? ColoredText.StripTags(plainColonyName)
                : ColoredText.StripTags("DualSeasons_AprilFools_DefaultColonyName".Translate().ToString());
            return ColoredText.Colorize(safe, ColorLibrary.SkyBlue);
        }

        private static bool MatchesVoidIdentity(Faction faction)
        {
            string name = faction.Name;
            string label = faction.def?.label;
            string defName = faction.def?.defName;

            if (ContainsExcludedTerm(name) || ContainsExcludedTerm(label) || ContainsExcludedTerm(defName))
            {
                return false;
            }

            if (MatchesVoidAcronym(name) || MatchesVoidAcronym(label) || MatchesVoidAcronym(defName))
            {
                return true;
            }

            if (MatchesVoidWord(name) || MatchesVoidWord(label))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(defName))
            {
                string spacedDefName = defName.Replace('_', ' ');
                if (VoidDefNameTokenRegex.IsMatch(spacedDefName))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool MatchesVoidAcronym(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && VoidAcronymRegex.IsMatch(value);
        }

        private static bool MatchesVoidWord(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && VoidWordRegex.IsMatch(value);
        }

        private static bool ContainsExcludedTerm(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            for (int i = 0; i < ExcludedVoidSubstrings.Length; i++)
            {
                if (value.IndexOf(ExcludedVoidSubstrings[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static string BuildQuestTitle(string plainFactionName)
        {
            string title = !string.IsNullOrEmpty(plainFactionName)
                ? "DualSeasons_Quest_AprilFools_Title_Faction".Translate(plainFactionName).ToString()
                : "DualSeasons_Quest_AprilFools_Title".Translate().ToString();
            return ColoredText.StripTags(title);
        }

        private static TaggedString BuildAlarmText(string coloredFactionName, string coloredColonyName, string composition)
        {
            return !string.IsNullOrEmpty(coloredFactionName)
                ? "DualSeasons_Letter_AprilFools_AlarmText_Faction".Translate(coloredFactionName, coloredColonyName, composition)
                : "DualSeasons_Letter_AprilFools_AlarmText".Translate(coloredColonyName, composition);
        }

        public static TaggedString BuildQuestDescription(string coloredFactionName, string coloredColonyName, string composition)
        {
            return !string.IsNullOrEmpty(coloredFactionName)
                ? "DualSeasons_Quest_AprilFools_Desc_Faction".Translate(coloredFactionName, coloredColonyName, composition)
                : "DualSeasons_Quest_AprilFools_Desc".Translate(coloredColonyName, composition);
        }

        private static TaggedString BuildResolvedText(string coloredFactionName, string coloredColonyName, string composition)
        {
            return !string.IsNullOrEmpty(coloredFactionName)
                ? "DualSeasons_Letter_AprilFools_ResolvedText_Faction".Translate(coloredFactionName, coloredColonyName, composition)
                : "DualSeasons_Letter_AprilFools_ResolvedText".Translate(coloredColonyName, composition);
        }

        public static float ComputeFakeThreatPoints(Map map)
        {
            float basePoints = 0f;
            if (map != null)
            {
                try
                {
                    basePoints = StorytellerUtility.DefaultThreatPointsNow(map);
                }
                catch (Exception ex)
                {
                    Log.Warning("[DualSeasons] Failed to query threat points for April Fools: " + ex);
                    basePoints = 0f;
                }
            }

            if (float.IsNaN(basePoints) || float.IsInfinity(basePoints) || basePoints <= 0f)
            {
                return QueryFailureFallbackPoints;
            }

            // Pure 10x storyteller points without clamping to vanilla raid caps or adding a flat floor.
            double scaled = (double)basePoints * ThreatPointsMultiplier;
            if (double.IsNaN(scaled) || double.IsInfinity(scaled) || scaled <= 0d)
            {
                return QueryFailureFallbackPoints;
            }

            return scaled >= float.MaxValue ? float.MaxValue : (float)scaled;
        }

        public static string GenerateComposition(Faction faction, float fakePoints, out int totalCount)
        {
            float safePoints = (float.IsNaN(fakePoints) || float.IsInfinity(fakePoints) || fakePoints <= 0f)
                ? QueryFailureFallbackPoints
                : fakePoints;

            List<WeightedKindOption> pool = BuildOptionsPoolFromFaction(faction, safePoints);
            if (pool == null || pool.Count == 0)
            {
                pool = BuildFallbackOptionsPool();
            }

            return AllocateComposition(pool, safePoints, out totalCount);
        }

        public static string BuildLegacyFallbackComposition(
            Faction faction,
            int existingTotalCount,
            int legacyPoints,
            out int totalCount)
        {
            float points = legacyPoints > 0
                ? legacyPoints
                : Math.Max(MinEnemyCount, existingTotalCount) * DefaultBaselineCombatPower;
            return GenerateComposition(faction, points, out totalCount);
        }

        private static List<WeightedKindOption> BuildOptionsPoolFromFaction(Faction faction, float fakePoints)
        {
            List<PawnGroupMaker> makers = faction?.def?.pawnGroupMakers;
            if (makers == null || makers.Count == 0)
            {
                return null;
            }

            PawnGroupMaker chosenMaker = PickCombatMaker(makers, fakePoints);
            if (chosenMaker == null || chosenMaker.options == null || chosenMaker.options.Count == 0)
            {
                return null;
            }

            List<WeightedKindOption> merged = new List<WeightedKindOption>();
            Dictionary<PawnKindDef, int> indexByKind = new Dictionary<PawnKindDef, int>();

            for (int i = 0; i < chosenMaker.options.Count; i++)
            {
                PawnGenOption opt = chosenMaker.options[i];
                if (opt == null || opt.kind == null || opt.selectionWeight <= 0f)
                {
                    continue;
                }

                float power = GetValidOptionCombatPower(opt);
                if (power <= 0f)
                {
                    continue;
                }

                if (indexByKind.TryGetValue(opt.kind, out int existingIdx))
                {
                    WeightedKindOption existing = merged[existingIdx];
                    existing.Weight += opt.selectionWeight;
                    merged[existingIdx] = existing;
                }
                else
                {
                    string label = GetReadableKindLabel(opt.kind);
                    indexByKind[opt.kind] = merged.Count;
                    merged.Add(new WeightedKindOption
                    {
                        Kind = opt.kind,
                        Label = label,
                        Power = power,
                        Weight = opt.selectionWeight
                    });
                }
            }

            return merged.Count > 0 ? merged : null;
        }

        private static PawnGroupMaker PickCombatMaker(List<PawnGroupMaker> makers, float fakePoints)
        {
            List<PawnGroupMaker> matchingBudget = null;
            List<PawnGroupMaker> allValid = null;

            for (int i = 0; i < makers.Count; i++)
            {
                PawnGroupMaker maker = makers[i];
                if (!IsValidCombatMaker(maker))
                {
                    continue;
                }

                if (allValid == null)
                {
                    allValid = new List<PawnGroupMaker>();
                }

                allValid.Add(maker);

                bool withinMax = float.IsNaN(maker.maxTotalPoints)
                    || float.IsInfinity(maker.maxTotalPoints)
                    || maker.maxTotalPoints <= 0f
                    || fakePoints <= maker.maxTotalPoints;
                if (withinMax)
                {
                    if (matchingBudget == null)
                    {
                        matchingBudget = new List<PawnGroupMaker>();
                    }

                    matchingBudget.Add(maker);
                }
            }

            List<PawnGroupMaker> candidates = (matchingBudget != null && matchingBudget.Count > 0)
                ? matchingBudget
                : allValid;

            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            return candidates.RandomElementByWeight(m => m.commonality);
        }

        private static List<WeightedKindOption> BuildFallbackOptionsPool()
        {
            List<WeightedKindOption> pool = new List<WeightedKindOption>();

            for (int i = 0; i < FallbackVanillaKindDefNames.Length; i++)
            {
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(FallbackVanillaKindDefNames[i]);
                if (kind == null)
                {
                    continue;
                }

                float power = kind.combatPower;
                if (float.IsNaN(power) || float.IsInfinity(power) || power <= 0f)
                {
                    continue;
                }

                pool.Add(new WeightedKindOption
                {
                    Kind = kind,
                    Label = GetReadableKindLabel(kind),
                    Power = power,
                    Weight = power <= 75f ? 10f : (power <= 105f ? 6f : 3f)
                });
            }

            if (pool.Count > 0)
            {
                return pool;
            }

            // Pure localized fallback if a total-conversion mod removes vanilla combat PawnKindDefs.
            pool.Add(new WeightedKindOption
            {
                Kind = null,
                Label = FormatLabelLowercase("DualSeasons_AprilFools_FallbackUnit_Raider".Translate().ToString()),
                Power = 55f,
                Weight = 10f
            });
            pool.Add(new WeightedKindOption
            {
                Kind = null,
                Label = FormatLabelLowercase("DualSeasons_AprilFools_FallbackUnit_Gunner".Translate().ToString()),
                Power = 80f,
                Weight = 8f
            });
            pool.Add(new WeightedKindOption
            {
                Kind = null,
                Label = FormatLabelLowercase("DualSeasons_AprilFools_FallbackUnit_Grenadier".Translate().ToString()),
                Power = 95f,
                Weight = 4f
            });

            return pool;
        }

        private static string AllocateComposition(List<WeightedKindOption> pool, float fakePoints, out int totalCount)
        {
            int maxKinds = Rand.RangeInclusive(MinDistinctKinds, MaxDistinctKinds);
            List<WeightedKindOption> selected = SelectSubsetWeighted(pool, maxKinds);

            // Proportional weighted allocation with mild randomization; O(K) regardless of fakePoints magnitude.
            double[] jitteredWeights = new double[selected.Count];
            double totalWeight = 0d;
            for (int i = 0; i < selected.Count; i++)
            {
                double w = (double)selected[i].Weight * Rand.Range(0.75f, 1.30f);
                if (double.IsNaN(w) || double.IsInfinity(w) || w <= 0d)
                {
                    w = 1d;
                }

                jitteredWeights[i] = w;
                totalWeight += w;
            }

            if (totalWeight <= 0d)
            {
                totalWeight = selected.Count;
            }

            int[] counts = new int[selected.Count];
            long runningTotal = 0L;
            for (int i = 0; i < selected.Count; i++)
            {
                double sharePoints = (double)fakePoints * (jitteredWeights[i] / totalWeight);
                double safePower = Math.Max(1d, selected[i].Power);
                double rawCount = sharePoints / safePower;
                int count;
                if (double.IsNaN(rawCount) || double.IsInfinity(rawCount) || rawCount <= 0d)
                {
                    count = 0;
                }
                else if (rawCount >= int.MaxValue / 4d)
                {
                    count = int.MaxValue / 4;
                }
                else
                {
                    count = Mathf.RoundToInt((float)rawCount);
                }

                counts[i] = count;
                runningTotal += count;
            }

            // Guarantee total count is at least 2 so plural/group wording always fits naturally.
            if (runningTotal < MinEnemyCount)
            {
                int cheapestIdx = FindCheapestOptionIndex(selected);
                long deficit = MinEnemyCount - runningTotal;
                counts[cheapestIdx] += (int)deficit;
                runningTotal += deficit;
            }

            List<CompositionEntry> entries = new List<CompositionEntry>(selected.Count);
            Dictionary<string, int> mergedByLabel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < selected.Count; i++)
            {
                if (counts[i] <= 0)
                {
                    continue;
                }

                string label = selected[i].Label;
                if (mergedByLabel.TryGetValue(label, out int existingIdx))
                {
                    CompositionEntry existing = entries[existingIdx];
                    existing.Count = SafeAddCount(existing.Count, counts[i]);
                    existing.Power = Math.Max(existing.Power, selected[i].Power);
                    entries[existingIdx] = existing;
                }
                else
                {
                    mergedByLabel[label] = entries.Count;
                    entries.Add(new CompositionEntry
                    {
                        Label = label,
                        Count = counts[i],
                        Power = selected[i].Power
                    });
                }
            }

            // Sort descending by count, then descending by combatPower so core ranks lead and specialists stay readable.
            entries.Sort((a, b) =>
            {
                int cmp = b.Count.CompareTo(a.Count);
                if (cmp != 0)
                {
                    return cmp;
                }

                cmp = b.Power.CompareTo(a.Power);
                if (cmp != 0)
                {
                    return cmp;
                }

                return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
            });

            totalCount = runningTotal >= int.MaxValue ? int.MaxValue : (int)runningTotal;

            string[] parts = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                int c = entries[i].Count;
                string countStr = c >= 1000 ? c.ToString("N0") : c.ToString();
                parts[i] = countStr + " " + entries[i].Label;
            }

            return string.Join(", ", parts);
        }

        private static List<WeightedKindOption> SelectSubsetWeighted(List<WeightedKindOption> pool, int maxKinds)
        {
            if (pool.Count <= maxKinds)
            {
                return new List<WeightedKindOption>(pool);
            }

            List<WeightedKindOption> remaining = new List<WeightedKindOption>(pool);
            List<WeightedKindOption> picked = new List<WeightedKindOption>(maxKinds);

            for (int k = 0; k < maxKinds && remaining.Count > 0; k++)
            {
                float weightSum = 0f;
                for (int i = 0; i < remaining.Count; i++)
                {
                    weightSum += Math.Max(0.01f, remaining[i].Weight);
                }

                float roll = Rand.Range(0f, weightSum);
                int chosenIdx = remaining.Count - 1;
                float accum = 0f;
                for (int i = 0; i < remaining.Count; i++)
                {
                    accum += Math.Max(0.01f, remaining[i].Weight);
                    if (roll <= accum)
                    {
                        chosenIdx = i;
                        break;
                    }
                }

                picked.Add(remaining[chosenIdx]);
                remaining.RemoveAt(chosenIdx);
            }

            return picked;
        }

        private static int FindCheapestOptionIndex(List<WeightedKindOption> options)
        {
            int bestIdx = 0;
            for (int i = 1; i < options.Count; i++)
            {
                if (options[i].Power < options[bestIdx].Power
                    || (Mathf.Approximately(options[i].Power, options[bestIdx].Power) && options[i].Weight > options[bestIdx].Weight))
                {
                    bestIdx = i;
                }
            }

            return bestIdx;
        }

        private static int SafeAddCount(int a, int b)
        {
            long sum = (long)a + b;
            return sum >= int.MaxValue ? int.MaxValue : (int)sum;
        }

        private static float GetValidOptionCombatPower(PawnGenOption opt)
        {
            if (opt == null)
            {
                return 0f;
            }

            float power = opt.Cost;
            if (float.IsNaN(power) || float.IsInfinity(power) || power <= 0f)
            {
                power = opt.kind != null ? opt.kind.combatPower : 0f;
            }

            if (float.IsNaN(power) || float.IsInfinity(power) || power <= 0f)
            {
                return 0f;
            }

            return power;
        }

        private static string GetReadableKindLabel(PawnKindDef kind)
        {
            if (kind == null)
            {
                return FormatLabelLowercase("DualSeasons_AprilFools_FallbackUnit_Raider".Translate().ToString());
            }

            string raw = !string.IsNullOrWhiteSpace(kind.label) ? kind.label : kind.defName;
            return FormatLabelLowercase(ColoredText.StripTags(raw));
        }

        private static string FormatLabelLowercase(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "raider" : value.Trim().ToLowerInvariant();
        }

        private static Quest CreateAndStartDecoyQuest(
            string plainQuestTitle,
            string plainFactionName,
            string plainColonyName,
            string composition,
            string coloredFactionName,
            string coloredColonyName)
        {
            QuestScriptDef scriptDef = DualSeasonsDefOf.DualSeasons_AprilFoolsDecoy;
            if (scriptDef == null || Find.QuestManager == null || QuestGen.Working)
            {
                return null;
            }

            try
            {
                int displayTicks = Rand.RangeInclusive(
                    QuestNode_AprilFoolsDecoy.MinDisplayDelayTicks,
                    QuestNode_AprilFoolsDecoy.MaxDisplayDelayTicks);

                TaggedString questDescription = BuildQuestDescription(coloredFactionName, coloredColonyName, composition);

                Slate slate = new Slate();
                slate.Set("resolvedQuestName", plainQuestTitle);
                slate.Set("resolvedQuestDescription", questDescription.ToString());
                slate.Set(QuestNode_AprilFoolsDecoy.DisplayDelayTicksSlateKey, displayTicks);
                slate.Set(QuestNode_AprilFoolsDecoy.CompositionSlateKey, composition);
                slate.Set(QuestNode_AprilFoolsDecoy.ColonyNameSlateKey, plainColonyName);
                if (!string.IsNullOrEmpty(plainFactionName))
                {
                    slate.Set(QuestNode_AprilFoolsDecoy.FactionNameSlateKey, plainFactionName);
                }

                Quest quest = QuestGen.Generate(scriptDef, slate);
                if (quest == null)
                {
                    return null;
                }

                // Keep quest.name strictly plain text so no raw <color=...> tags leak into titles or letter links.
                quest.name = plainQuestTitle;
                quest.description = questDescription;
                quest.challengeRating = 3;

                if (!quest.initiallyAccepted && quest.State == QuestState.NotYetAccepted)
                {
                    quest.SetInitiallyAccepted();
                }

                Find.QuestManager.Add(quest);
                return quest;
            }
            catch (Exception ex)
            {
                Log.Warning("[DualSeasons] Failed to create April Fools decoy quest: " + ex);
                return null;
            }
        }

        public static void EndDecoyQuestSilently(Quest quest)
        {
            if (quest == null || quest.State != QuestState.Ongoing)
            {
                return;
            }

            quest.End(QuestEndOutcome.Unknown, sendLetter: false, playSound: false);
        }

        public static void SendResolutionLetter(
            string composition,
            string plainColonyName,
            int totalCount,
            Faction chosenFaction = null)
        {
            if (Find.LetterStack == null)
            {
                return;
            }

            string plainFactionName = GetUsableFactionName(chosenFaction);
            string safeComposition = !string.IsNullOrWhiteSpace(composition)
                ? composition
                : BuildLegacyFallbackComposition(chosenFaction, totalCount, 0, out _);
            string safeColonyName = !string.IsNullOrWhiteSpace(plainColonyName)
                ? plainColonyName
                : ResolveTargetColonyName(Find.AnyPlayerHomeMap);

            string coloredFactionName = ColorizeFactionName(plainFactionName);
            string coloredColonyName = ColorizeColonyName(safeColonyName);

            SendStandardLetter(
                "DualSeasons_Letter_AprilFools_ResolvedLabel".Translate(),
                BuildResolvedText(coloredFactionName, coloredColonyName, safeComposition),
                LetterDefOf.PositiveEvent,
                TargetInfo.Invalid);
        }
    }
}
