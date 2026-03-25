using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class QuestPart_PresidentArrivalState : QuestPart
    {
        public string acceptedSignal;
        private bool accepted;

        public override void Notify_QuestSignalReceived(Signal signal)
        {
            if (signal.tag == acceptedSignal)
            {
                accepted = true;
                LogUtils.RuntimeMessage($"President arrival state part received accepted signal: {signal.tag}.");
                Current.Game?.GetComponent<PresidentArrivalGameComponent>()?.MarkAccepted();
            }
        }

        public override void Notify_PreCleanup()
        {
            base.Notify_PreCleanup();
            if (!accepted && quest != null && quest.State == QuestState.EndedOfferExpired)
            {
                LogUtils.RuntimeMessage("President arrival quest expired before acceptance.");
                Current.Game?.GetComponent<PresidentArrivalGameComponent>()?.MarkRejected();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref acceptedSignal, "acceptedSignal");
            Scribe_Values.Look(ref accepted, "accepted", defaultValue: false);
        }
    }
}
