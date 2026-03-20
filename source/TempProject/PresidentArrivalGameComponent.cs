using RimWorld;
using Verse;

namespace TempProject
{
    public class PresidentArrivalGameComponent : GameComponent
    {
        private const string PresidentPawnKindDefName = "CEO_President";
        private const int TriggerTick = 3 * GenDate.TicksPerDay;
        private const int TickInterval = 250;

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

            Map map = Find.AnyPlayerHomeMap;
            if (map == null)
            {
                return;
            }

            SendArrivalLetter(map);
        }

        public void Accept(Map map)
        {
            if (accepted || rejected || spawned)
            {
                return;
            }

            Map targetMap = map ?? Find.AnyPlayerHomeMap;
            if (targetMap == null)
            {
                Messages.Message("CEO_ArrivalLetterNoMap".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            PawnKindDef pawnKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(PresidentPawnKindDefName);
            if (pawnKind == null)
            {
                LogUtils.Error("PresidentArrival", "Missing pawn kind CEO_President.");
                Messages.Message("CEO_ArrivalSpawnFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                pawnKind,
                Faction.OfPlayer,
                PawnGenerationContext.NonPlayer,
                targetMap.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false,
                mustBeCapableOfViolence: true,
                forceRecruitable: true));

            IntVec3 spawnCell;
            if (!CellFinder.TryFindRandomEdgeCellWith(
                    c => c.Standable(targetMap) && !c.Fogged(targetMap) && targetMap.reachability.CanReachColony(c),
                    targetMap,
                    CellFinder.EdgeRoadChance_Neutral,
                    out spawnCell))
            {
                spawnCell = DropCellFinder.TradeDropSpot(targetMap);
            }

            GenSpawn.Spawn(pawn, spawnCell, targetMap);
            spawned = true;
            accepted = true;

            CameraJumper.TryJumpAndSelect(pawn);
            Find.LetterStack.ReceiveLetter(
                "CEO_ArrivalJoinedLabel".Translate(),
                "CEO_ArrivalJoinedText".Translate(pawn.Named("PAWN")).AdjustedFor(pawn),
                LetterDefOf.PositiveEvent,
                pawn);
            LogUtils.RuntimeMessage("President joined through arrival event.");
        }

        public void Reject()
        {
            if (accepted || rejected || spawned)
            {
                return;
            }

            rejected = true;
            LogUtils.RuntimeMessage("President arrival event rejected for this save.");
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
                SendArrivalLetter(map);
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

        private void SendArrivalLetter(Map map)
        {
            PresidentArrivalChoiceLetter letter = (PresidentArrivalChoiceLetter)LetterMaker.MakeLetter(
                "CEO_ArrivalLetterLabel".Translate(),
                "CEO_ArrivalLetterText".Translate(),
                LetterDefOf.AcceptJoiner);
            letter.map = map;
            letter.lookTargets = new TargetInfo(map.Center, map);
            Find.LetterStack.ReceiveLetter(letter);
            letterSent = true;
            LogUtils.RuntimeMessage("Arrival letter sent on day 3.");
        }
    }
}
