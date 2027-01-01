using RimWorld;
using Verse;

namespace DualSeasons
{
    public class HolidayWorker_AprilFools : HolidayWorker
    {
        private const int MinDelayTicks = 5000;  // ~2 in-game hours
        private const int MaxDelayTicks = 10000; // ~4 in-game hours

        public override bool TryExecute(Map map, HolidayDef def, bool isDebugTest)
        {
            // Real red ThreatBig alarm with zero spawned enemies, zero Lords, zero threat points.
            SendStandardLetter(
                "DualSeasons_Letter_AprilFools_AlarmLabel".Translate(),
                "DualSeasons_Letter_AprilFools_AlarmText".Translate(),
                LetterDefOf.ThreatBig,
                TargetInfo.Invalid);

            GameComponent_DualSeasons comp = Current.Game?.GetComponent<GameComponent_DualSeasons>();
            if (comp != null && Find.TickManager != null)
            {
                int delay = Rand.RangeInclusive(MinDelayTicks, MaxDelayTicks);
                comp.ScheduleAprilFoolsResolution(Find.TickManager.TicksGame + delay);
            }

            return true;
        }

        public static void SendResolutionLetter()
        {
            SendStandardLetter(
                "DualSeasons_Letter_AprilFools_ResolvedLabel".Translate(),
                "DualSeasons_Letter_AprilFools_ResolvedText".Translate(),
                LetterDefOf.PositiveEvent,
                TargetInfo.Invalid);
        }
    }
}
