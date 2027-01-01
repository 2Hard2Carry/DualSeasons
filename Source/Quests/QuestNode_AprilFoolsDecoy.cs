using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace DualSeasons
{
    public class QuestNode_AprilFoolsDecoy : QuestNode
    {
        public const string DisplayDelayTicksSlateKey = "dualSeasonsDecoyDisplayTicks";
        public const string CompositionSlateKey = "dualSeasonsComposition";
        public const string ColonyNameSlateKey = "dualSeasonsColonyName";
        public const string FactionNameSlateKey = "dualSeasonsEstimatedThreatFactionName";
        public const int MinDisplayDelayTicks = 11 * GenDate.TicksPerHour + (GenDate.TicksPerHour / 2); // 11.5 in-game hours
        public const int MaxDisplayDelayTicks = 12 * GenDate.TicksPerHour + (GenDate.TicksPerHour / 2); // 12.5 in-game hours

        protected override bool TestRunInt(Slate slate)
        {
            return true;
        }

        protected override void RunInt()
        {
            Quest quest = QuestGen.quest;
            Slate slate = QuestGen.slate;
            if (quest == null || slate == null)
            {
                return;
            }

            string plainFactionName = ColoredText.StripTags(slate.Get<string>(FactionNameSlateKey));
            string plainColonyName = slate.Get<string>(ColonyNameSlateKey);
            string composition = slate.Get<string>(CompositionSlateKey);
            if (string.IsNullOrWhiteSpace(composition))
            {
                composition = HolidayWorker_AprilFools.GenerateComposition(null, 100f, out _);
            }

            string coloredFactionName = HolidayWorker_AprilFools.ColorizeFactionName(plainFactionName);
            string coloredColonyName = HolidayWorker_AprilFools.ColorizeColonyName(plainColonyName);

            slate.SetIfNone("resolvedQuestName", HolidayWorker_AprilFools.BuildQuestTitle(plainFactionName));
            slate.SetIfNone(
                "resolvedQuestDescription",
                HolidayWorker_AprilFools.BuildQuestDescription(coloredFactionName, coloredColonyName, composition).ToString());

            int displayTicks = slate.Get(DisplayDelayTicksSlateKey, 12 * GenDate.TicksPerHour);
            if (displayTicks < MinDisplayDelayTicks)
            {
                displayTicks = 12 * GenDate.TicksPerHour;
            }

            string inSignal = slate.Get<string>("inSignal");
            if (inSignal.NullOrEmpty())
            {
                inSignal = quest.InitiateSignal;
            }

            QuestPart_Delay delay = new QuestPart_Delay
            {
                inSignalEnable = inSignal,
                delayTicks = displayTicks,
                isBad = true,
                waitUntilPlayerHasHomeMap = false,
                expiryInfoPart = "DualSeasons_Quest_AprilFools_ExpiryInfo".Translate(),
                expiryInfoPartTip = "DualSeasons_Quest_AprilFools_ExpiryInfoTip".Translate()
            };
            quest.AddPart(delay);

            // Fail-safe: even if the displayed countdown were somehow reached, end silently with no raid.
            QuestPart_QuestEnd endPart = new QuestPart_QuestEnd
            {
                inSignal = delay.OutSignalCompleted,
                outcome = QuestEndOutcome.Unknown,
                sendLetter = false,
                playSound = false
            };
            quest.AddPart(endPart);
        }
    }
}
