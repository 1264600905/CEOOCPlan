using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace CEOOCPlan
{
    public class QuestNode_AddPresidentArrivalState : QuestNode
    {
        protected override bool TestRunInt(Slate slate)
        {
            return true;
        }

        protected override void RunInt()
        {
            QuestPart_PresidentArrivalState part = new QuestPart_PresidentArrivalState
            {
                acceptedSignal = QuestGen.quest.InitiateSignal,
                presidentPawn = QuestGen.slate.Get<Pawn>("president"),
                signalListenMode = QuestPart.SignalListenMode.Always
            };

            QuestGen.quest.AddPart(part);
        }
    }
}
