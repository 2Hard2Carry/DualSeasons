using RimWorld;

namespace DualSeasons
{
    public class MainButtonWorker_DualSeasons : MainButtonWorker_ToggleTab
    {
        public override bool Visible
        {
            get
            {
                bool show = DualSeasonsMod.Settings == null || DualSeasonsMod.Settings.ShowCalendarButton;
                return show && base.Visible;
            }
        }
    }
}
