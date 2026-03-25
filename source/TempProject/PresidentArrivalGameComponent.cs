using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;

namespace CEOOCPlan
{
    public class PresidentArrivalGameComponent : GameComponent
    {
        private const string PresidentArrivalQuestDefName = "CEO_PresidentArrivalQuest";
        private const string PresidentArrivalIncidentDefName = "CEO_GivePresidentArrivalQuest";
        private const int TriggerTick = 3 * GenDate.TicksPerDay;
        private const int TickInterval = GenDate.TicksPerDay;

        private bool letterSent;
        private bool accepted;
        private bool rejected;
        private bool spawned;
        private int lastCheckTick;

        public PresidentArrivalGameComponent(Game game)
        {
        }

        public override void GameComponentTick()
        {
            if (letterSent || accepted || rejected || spawned)
            {
                return;
            }

            int currentTick = Find.TickManager.TicksGame;
            if (currentTick < TriggerTick || currentTick - lastCheckTick < TickInterval)
            {
                return;
            }

            lastCheckTick = currentTick;
            LogUtils.RuntimeMessage($"President arrival daily check: tick={currentTick}, day={(float)currentTick / GenDate.TicksPerDay:F2}, letterSent={letterSent}, accepted={accepted}, rejected={rejected}, spawned={spawned}.");

            Map map = Find.AnyPlayerHomeMap;
            if (map == null)
            {
                LogUtils.RuntimeMessage("President arrival daily check skipped: no player home map available.");
                return;
            }

            LogUtils.RuntimeMessage($"President arrival daily check found map: {map} tile={map.Tile}.");

            SendArrivalQuest(map);
        }

        public void MarkAccepted()
        {
            if (accepted || rejected || spawned)
            {
                return;
            }

            accepted = true;
            spawned = true;
            LogUtils.RuntimeMessage("President arrival quest accepted.");
        }

        public void MarkRejected()
        {
            if (accepted || rejected || spawned)
            {
                return;
            }

            rejected = true;
            LogUtils.RuntimeMessage("President arrival quest rejected for this save.");
            Messages.Message("CEO_ArrivalRejectedMessage".Translate(), MessageTypeDefOf.NeutralEvent, historical: true);
        }

        public void DebugSendLetterNow()
        {
            if (accepted || rejected || spawned)
            {
                Messages.Message("CEO_DebugArrivalUnavailable".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            Map map = Find.AnyPlayerHomeMap;
            if (map == null)
            {
                Messages.Message("CEO_ArrivalLetterNoMap".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            if (!letterSent)
            {
                SendArrivalQuest(map);
            }
            else
            {
                Messages.Message("CEO_DebugArrivalAlreadySent".Translate(), MessageTypeDefOf.NeutralEvent, historical: false);
            }
        }

        public void DebugReset()
        {
            letterSent = false;
            accepted = false;
            rejected = false;
            spawned = false;
            lastCheckTick = 0;
            Messages.Message("CEO_DebugArrivalReset".Translate(), MessageTypeDefOf.TaskCompletion, historical: false);
            LogUtils.RuntimeMessage("President arrival state reset by developer tools.");
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref letterSent, "letterSent", defaultValue: false);
            Scribe_Values.Look(ref accepted, "accepted", defaultValue: false);
            Scribe_Values.Look(ref rejected, "rejected", defaultValue: false);
            Scribe_Values.Look(ref spawned, "spawned", defaultValue: false);
            Scribe_Values.Look(ref lastCheckTick, "lastCheckTick", 0);
        }

        private void SendArrivalQuest(Map map)
        {
            LogUtils.RuntimeMessage($"President arrival attempting quest incident on map={map} tile={map.Tile}.");
            IncidentDef incidentDef = DefDatabase<IncidentDef>.GetNamedSilentFail(PresidentArrivalIncidentDefName);
            if (incidentDef == null)
            {
                LogUtils.Error("PresidentArrival", "Missing incident def CEO_GivePresidentArrivalQuest.");
                Messages.Message("CEO_ArrivalSpawnFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(incidentDef.category, map);
            parms.target = map;
            parms.forced = true;
            parms.questScriptDef = DefDatabase<QuestScriptDef>.GetNamedSilentFail(PresidentArrivalQuestDefName);
            bool canFire = incidentDef.Worker.CanFireNow(parms);
            LogUtils.RuntimeMessage($"President arrival incident CanFireNow result: {canFire} for def={incidentDef.defName}, questDef={parms.questScriptDef?.defName ?? "null"}.");
            if (!canFire)
            {
                LogUtils.Error("PresidentArrival", "President arrival incident could not fire.");
                Messages.Message("CEO_ArrivalSpawnFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            bool executed = incidentDef.Worker.TryExecute(parms);
            LogUtils.RuntimeMessage($"President arrival incident TryExecute result: {executed} for def={incidentDef.defName}.");
            if (!executed)
            {
                Messages.Message("CEO_ArrivalSpawnFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            letterSent = true;
            Quest latestQuest = Find.QuestManager.QuestsListForReading.FindLast(q => q.root?.defName == PresidentArrivalQuestDefName);
            if (latestQuest != null)
            {
                LogUtils.RuntimeMessage($"President arrival quest generated through incident: id={latestQuest.id}, state={latestQuest.State}, initiallyAccepted={latestQuest.initiallyAccepted}, hidden={latestQuest.hidden}, name={latestQuest.name}.");
            }
        }
    }
}
