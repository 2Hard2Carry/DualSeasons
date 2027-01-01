using RimWorld;
using Verse;

namespace DualSeasons
{
    public class ThoughtWorker_FestiveMood : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p == null || p.Dead)
            {
                return ThoughtState.Inactive;
            }

            Map map = p.MapHeld;
            if (map == null || map.gameConditionManager == null)
            {
                return ThoughtState.Inactive;
            }

            if (!map.gameConditionManager.ConditionIsActive(DualSeasonsDefOf.DualSeasons_FestiveMood))
            {
                return ThoughtState.Inactive;
            }

            bool respectsPsychic = DualSeasonsMod.Settings != null
                && DualSeasonsMod.Settings.FestiveMoodRespectsPsychicSensitivity;

            if (def == DualSeasonsDefOf.DualSeasons_FestiveMood_Psychic)
            {
                return respectsPsychic ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
            }

            if (def == DualSeasonsDefOf.DualSeasons_FestiveMood_Flat)
            {
                return !respectsPsychic ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
            }

            return ThoughtState.Inactive;
        }
    }
}
