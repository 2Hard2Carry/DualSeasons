using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_Valentines : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            int baseCount = colonists.Count > 0 ? colonists.Count : 1;
            int partnerBonus = 0;

            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                if (HasLivingRomanticPartner(p))
                {
                    partnerBonus++;
                }
            }

            int totalChocolate = baseCount + partnerBonus;
            List<Thing> items = MakeStacks(ThingDefOf.Chocolate, totalChocolate);

            DropPodHelper.DropGroupedThingsSafely(map, items, out IntVec3 spot, out bool usedEdge);
            ApplyFestiveMood(map);

            string textKey = usedEdge ? "DualSeasons_Letter_Valentines_Edge" : "DualSeasons_Letter_Valentines_Text";
            SendStandardLetter(
                "DualSeasons_Letter_Valentines_Label".Translate(),
                textKey.Translate(totalChocolate),
                LetterDefOf.PositiveEvent,
                new TargetInfo(spot, map));

            return true;
        }

        private static bool HasLivingRomanticPartner(Pawn pawn)
        {
            if (pawn?.relations == null)
            {
                return false;
            }

            List<DirectPawnRelation> rels = pawn.relations.DirectRelations;
            if (rels == null)
            {
                return false;
            }

            for (int i = 0; i < rels.Count; i++)
            {
                DirectPawnRelation r = rels[i];
                if (r?.def == null || r.otherPawn == null || r.otherPawn.Dead)
                {
                    continue;
                }

                string name = r.def.defName;
                if (name == "Lover" || name == "Fiance" || name == "Spouse")
                {
                    return true;
                }
            }

            return false;
        }
    }
}
