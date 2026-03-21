using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace TempProject
{
    public class JobDriver_CEOGiantCrush : JobDriver_CastAbility
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !job.ability.CanCast && !job.ability.Casting);
            AddFinishAction(delegate
            {
                if (job.ability != null && job.def.abilityCasting)
                {
                    job.ability.StartCooldown(job.ability.def.cooldownTicksRange.RandomInRange);
                }
            });

            Toil stop = ToilMaker.MakeToil("CEOGiantCrushStop");
            stop.initAction = delegate
            {
                pawn.pather.StopDead();
                ForceFaceCurrentTarget();
            };
            stop.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return stop;

            Toil cast = Toils_Combat.CastVerb(TargetIndex.A, TargetIndex.B, canHitNonTargetPawns: false);
            cast.handlingFacing = true;
            cast.initAction = (System.Action)System.Delegate.Combine(cast.initAction, (System.Action)delegate
            {
                pawn.pather.StopDead();
                ForceFaceCurrentTarget();
            });
            cast.tickAction = (System.Action)System.Delegate.Combine(cast.tickAction, (System.Action)delegate
            {
                pawn.pather.StopDead();
                ForceFaceCurrentTarget();
            });
            if (job.ability != null && job.ability.def.showCastingProgressBar && job.verbToUse != null)
            {
                cast.WithProgressBar(TargetIndex.A, () => job.verbToUse.WarmupProgress);
            }
            yield return cast;

            Toil lockFacing = ToilMaker.MakeToil("CEOGiantCrushLock");
            lockFacing.handlingFacing = true;
            lockFacing.initAction = delegate
            {
                pawn.pather.StopDead();
                ForceFaceCurrentTarget();
            };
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

                return controller.IsGiantCrushPending(pawn) ? JobCondition.Ongoing : JobCondition.Succeeded;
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
