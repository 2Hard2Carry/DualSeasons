using RimWorld;
using Verse;

namespace DualSeasons
{
    [DefOf]
    public static class DualSeasonsDefOf
    {
        public static GameConditionDef DualSeasons_FestiveMood;
        public static ThoughtDef DualSeasons_FestiveMood_Flat;
        public static ThoughtDef DualSeasons_FestiveMood_Psychic;
        public static TraderKindDef DualSeasons_StPatricksTrader;
        public static MainButtonDef DualSeasons_Calendar;
        public static QuestScriptDef DualSeasons_AprilFoolsDecoy;

        static DualSeasonsDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DualSeasonsDefOf));
        }
    }
}
