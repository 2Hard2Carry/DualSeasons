using System;
using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace DualSeasons
{
    public static class DebugActions_DualSeasons
    {
        private const string CategoryName = "Dual Seasons";

        [DebugAction(CategoryName, "Trigger Holiday...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static List<DebugActionNode> TriggerHoliday()
        {
            List<DebugActionNode> nodes = new List<DebugActionNode>();
            List<HolidayDef> holidays = DualSeasonsSettings.GetSortedHolidays();

            for (int i = 0; i < holidays.Count; i++)
            {
                HolidayDef holiday = holidays[i];
                string label = holiday.LabelCap + " (" + holiday.GetRwDateLabel() + ")";
                nodes.Add(new DebugActionNode(label, DebugActionType.Action, () =>
                {
                    Map map = Find.CurrentMap;
                    if (map == null)
                    {
                        Messages.Message("DualSeasons_Msg_NoActiveMap".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                        return;
                    }

                    GameComponent_DualSeasons comp = Current.Game?.GetComponent<GameComponent_DualSeasons>();
                    bool ok;
                    if (comp != null)
                    {
                        ok = comp.TryTriggerHoliday(holiday, map, isDebugTest: true);
                    }
                    else
                    {
                        HolidayWorker worker = holiday.Worker;
                        if (worker == null)
                        {
                            Log.Warning("[DualSeasons] HolidayDef '" + holiday.defName + "' has no valid workerClass.");
                            return;
                        }

                        ok = worker.TryExecute(map, holiday, isDebugTest: true);
                    }

                    Log.Message(
                        "[DualSeasons] Dev Mode triggered holiday '" + holiday.defName +
                        "' on map " + map.Index + " (result=" + ok + ").");
                }));
            }

            return nodes;
        }

        [DebugAction(CategoryName, "Reset Celebrated Holidays", allowedGameStates = AllowedGameStates.Playing)]
        private static void ResetCelebratedHolidays()
        {
            GameComponent_DualSeasons comp = Current.Game?.GetComponent<GameComponent_DualSeasons>();
            if (comp == null)
            {
                Log.Warning("[DualSeasons] GameComponent_DualSeasons not found in current game.");
                return;
            }

            DateTime effectiveDate = DualSeasonsClock.GetEffectiveRealDate(out bool isSimulated);
            int year = effectiveDate.Year;
            int removed = comp.ClearCelebratedKeysForYear(year);

            string msg = "[DualSeasons] Reset celebrated holidays for year " + year +
                (isSimulated ? " (simulated)" : string.Empty) +
                ": cleared " + removed + " key(s) and deferred queue.";
            Log.Message(msg);
            Messages.Message(msg, MessageTypeDefOf.TaskCompletion, historical: false);
        }
    }
}
