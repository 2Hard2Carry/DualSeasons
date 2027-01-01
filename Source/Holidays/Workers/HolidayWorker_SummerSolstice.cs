using RimWorld;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_SummerSolstice : HolidayWorker
    {
        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            ApplyFestiveMood(map);
            SendStandardLetter(
                "DualSeasons_Letter_SummerSolstice_Label".Translate(),
                "DualSeasons_Letter_SummerSolstice_Text".Translate(),
                LetterDefOf.PositiveEvent,
                TargetInfo.Invalid);
            return true;
        }
    }
}
