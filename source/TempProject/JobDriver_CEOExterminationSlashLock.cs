using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace TempProject
{
    public class JobDriver_CEOExterminationSlashLock : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            rotateToFace = TargetIndex.A;

            Toil lockFacing = ToilMaker.MakeToil("CEOExterminationSlashLockJob");
            lockFacing.initAction = delegate
            {
                pawn.pather.StopDead();
                ForceFaceCurrentTarget();
            };
            lockFacing.handlingFacing = true;
            lockFacing.tickAction = delegate
            {
                pawn.pather.StopDead();
                ForceFaceCurrentTarget();
            };
            lockFacing.AddEndCondition(delegate
            {
                CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
                if (controller == null)
                {
                    return JobCondition.Succeeded;
                }

                bool active = controller.IsExterminationSlashActive(pawn);
                return active ? JobCondition.Ongoing : JobCondition.Succeeded;
            });
            lockFacing.defaultCompleteMode = ToilCompleteMode.Never;
            yield return lockFacing;
        }

        private void ForceFaceCurrentTarget()
        {
            LocalTargetInfo target = job.GetTarget(TargetIndex.A);
            if (!target.IsValid)
            {
                return;
            }

            IntVec3 faceCell = target.Cell.IsValid ? target.Cell : target.Thing.PositionHeld;
            pawn.rotationTracker.FaceCell(faceCell);
        }

    }
}
