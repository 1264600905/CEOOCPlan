using RimWorld;
using System;
using System.Reflection;
using Verse;

namespace CEOOCPlan
{
    public class QuestPart_PresidentArrivalState : QuestPart
    {
        private const string PresidentUniqueId = "CEO_President";

        public string acceptedSignal;
        public Pawn presidentPawn;
        private bool accepted;
        private bool registeredToAriandel;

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
            if (accepted && !registeredToAriandel && quest != null && quest.State == QuestState.EndedSuccess && presidentPawn != null)
            {
                registeredToAriandel = TryRegisterToAriandel(presidentPawn);
                LogUtils.RuntimeMessage($"President arrival quest completed. Ariandel registration result: registered={registeredToAriandel}, pawn={presidentPawn.Name?.ToStringFull ?? presidentPawn.LabelShort}.");
            }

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
            Scribe_References.Look(ref presidentPawn, "presidentPawn");
            Scribe_Values.Look(ref accepted, "accepted", defaultValue: false);
            Scribe_Values.Look(ref registeredToAriandel, "registeredToAriandel", defaultValue: false);
        }

        private static bool TryRegisterToAriandel(Pawn pawn)
        {
            try
            {
                Type managerType = GenTypes.GetTypeInAnyAssembly("AriandelLibrary.VoidPawnManager");
                if (managerType == null)
                {
                    LogUtils.RuntimeMessage("Ariandel registration skipped: VoidPawnManager type not found.");
                    return false;
                }

                object manager = managerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                if (manager == null)
                {
                    LogUtils.RuntimeMessage("Ariandel registration skipped: VoidPawnManager.Instance is null.");
                    return false;
                }

                managerType.GetMethod("CheckAndRegisterPawn", BindingFlags.Public | BindingFlags.Instance)?.Invoke(manager, new object[] { pawn });
                object unlocked = managerType.GetMethod("IsPawnUnlockedByStaticID", BindingFlags.Public | BindingFlags.Instance)?.Invoke(manager, new object[] { PresidentUniqueId });
                return unlocked is bool flag && flag;
            }
            catch (Exception ex)
            {
                LogUtils.Error("PresidentArrival", $"Failed to register president with Ariandel Library: {ex}");
                return false;
            }
        }
    }
}
