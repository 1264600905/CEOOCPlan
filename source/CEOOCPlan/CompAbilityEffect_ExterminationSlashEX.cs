using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CEOOCPlan
{
    public class CompAbilityEffect_ExterminationSlashEX : CompAbilityEffect
    {
        private readonly List<IntVec3> previewCells = new List<IntVec3>();

        private new CompProperties_AbilityExterminationSlashEX Props => (CompProperties_AbilityExterminationSlashEX)props;

        private Pawn Caster => parent.pawn;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = Caster;
            if (caster?.MapHeld == null || !(target.Thing is Pawn))
            {
                return;
            }

            CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
            if (controller == null)
            {
                return;
            }

            if (!CompAbilityEffectUtility.TryConsumeEnergy(this))
            {
                return;
            }

            controller.QueueExterminationSlashEX(caster, target, this);
            QueueLockJob(target);
            base.Apply(target, dest);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            GenDraw.DrawFieldEdges(AllAffectedCells(target));
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return ValidateTarget(target, showMessages: false);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            return ValidateTarget(target, showMessages) && base.Valid(target, showMessages);
        }

        public Rot4 ResolveFacing(LocalTargetInfo target)
        {
            IntVec3 targetCell = ResolveTargetCell(target);
            return CompAbilityEffect_ExterminationSlash.ResolveFacing(targetCell - Caster.Position, Caster.Rotation);
        }

        public List<IntVec3> BuildStageCells(LocalTargetInfo target, int stageIndex)
        {
            IntVec3 targetCell = ResolveTargetCell(target);
            Rot4 facing = ResolveFacing(target);
            Map map = Caster.MapHeld;
            if (map == null)
            {
                return new List<IntVec3>();
            }

            switch (stageIndex)
            {
                case 0:
                    return BuildRectCells(map, targetCell, facing, 0, Props.stageOneWidth, Props.stageOneDepth);
                case 1:
                    return BuildRectCells(map, targetCell, facing, Props.stageTwoForwardOffset, Props.stageTwoWidth, Props.stageTwoDepth);
                default:
                    return BuildRectCells(map, targetCell, facing, 0, Props.stageThreeWidth, Props.stageThreeDepth);
            }
        }

        public AbilityDamageProfile ResolveStageDamageProfile(int stageIndex)
        {
            switch (stageIndex)
            {
                case 0:
                    return CEOAbilityDamageUtility.Resolve(Caster, Props.damageDef, Props.stageOneDamageMultiplier, Props.armorPenetration);
                case 1:
                    return CEOAbilityDamageUtility.Resolve(Caster, Props.damageDef, Props.stageTwoDamageMultiplier, Props.armorPenetration);
                default:
                    return CEOAbilityDamageUtility.Resolve(Caster, Props.damageDef, Props.stageThreeDamageMultiplier, Props.armorPenetration);
            }
        }

        public List<Thing> CollectStageTargets(List<IntVec3> cells)
        {
            return CompAbilityEffect_ExterminationSlash.CollectDamageTargets(Caster, cells);
        }

        public void SpawnStageEffect(Pawn caster, int stageIndex, Rot4 facing)
        {
            Map map = caster?.MapHeld;
            if (caster == null || map == null)
            {
                return;
            }

            float facingAngle = ResolveEffectAngle(caster, facing, stageIndex);
            switch (stageIndex)
            {
                case 0:
                    CEOEffectUtility.SpawnStaticMote(
                        "CEO_Mote_ExterminationSlashEXArcLarge",
                        map,
                        caster.DrawPos + CEOPawnPoseController.ResolveHorizontalOffset(facing, 0.1f) + (Altitudes.AltIncVect * 0.25f),
                        1f,
                        facingAngle);
                    break;
                case 1:
                    CEOEffectUtility.SpawnStaticMote(
                        "CEO_Mote_ExterminationSlashEXLines",
                        map,
                        caster.DrawPos + CEOPawnPoseController.ResolveHorizontalOffset(facing, 0.9f) + (Altitudes.AltIncVect * 0.22f),
                        0.9f,
                        facingAngle);
                    break;
                default:
                    CEOEffectUtility.SpawnStaticMote(
                        "CEO_Mote_ExterminationSlashEXArcLarge",
                        map,
                        caster.DrawPos + CEOPawnPoseController.ResolveHorizontalOffset(facing, 0.1f) + (Altitudes.AltIncVect * 0.28f),
                        1.18f,
                        facingAngle);
                    break;
            }
        }

        public int StageOneTickOffset => Props.stageOneTickOffset;

        public int StageTwoTickOffset => Props.stageTwoTickOffset;

        public int StageThreeTickOffset => Props.stageThreeTickOffset;

        public int ReleaseTickOffset => Props.releaseTickOffset;

        private bool ValidateTarget(LocalTargetInfo target, bool showMessages)
        {
            if (!(target.Thing is Pawn pawn) || pawn == Caster)
            {
                if (showMessages)
                {
                    Messages.Message("CEO_ExterminationSlashInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

            if (!CompAbilityEffect_ExterminationSlash.CanDamage(Caster, pawn))
            {
                if (showMessages)
                {
                    Messages.Message("CEO_ExterminationSlashInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

            return AllAffectedCells(target).Count > 0;
        }

        private List<IntVec3> AllAffectedCells(LocalTargetInfo target)
        {
            previewCells.Clear();
            HashSet<IntVec3> uniqueCells = new HashSet<IntVec3>();
            for (int stageIndex = 0; stageIndex < 3; stageIndex++)
            {
                List<IntVec3> stageCells = BuildStageCells(target, stageIndex);
                for (int i = 0; i < stageCells.Count; i++)
                {
                    if (uniqueCells.Add(stageCells[i]))
                    {
                        previewCells.Add(stageCells[i]);
                    }
                }
            }

            return previewCells;
        }

        private IntVec3 ResolveTargetCell(LocalTargetInfo target)
        {
            if (target.Cell.IsValid)
            {
                return target.Cell;
            }

            if (target.Thing != null)
            {
                return target.Thing.PositionHeld;
            }

            return Caster.Position + Caster.Rotation.FacingCell;
        }

        private static List<IntVec3> BuildRectCells(Map map, IntVec3 targetCell, Rot4 facing, int startOffset, int width, int depth)
        {
            List<IntVec3> cells = new List<IntVec3>();
            IntVec3 forward = facing.FacingCell;
            IntVec3 right = new IntVec3(forward.z, 0, -forward.x);
            int halfWidth = width / 2;

            for (int depthIndex = 0; depthIndex < depth; depthIndex++)
            {
                IntVec3 rowCenter = targetCell + forward * (startOffset + depthIndex);
                for (int offset = -halfWidth; offset <= halfWidth; offset++)
                {
                    IntVec3 cell = rowCenter + right * offset;
                    if (cell.InBounds(map))
                    {
                        cells.Add(cell);
                    }
                }
            }

            return cells;
        }

        private static float FacingToAngle(Rot4 facing)
        {
            switch (facing.AsInt)
            {
                case 0:
                    return 0f;
                case 1:
                    return 90f;
                case 2:
                    return 180f;
                default:
                    return 270f;
            }
        }

        private static float ResolveEffectAngle(Pawn caster, Rot4 facing, int stageIndex)
        {
            if (stageIndex == 1)
            {
                return FacingToAngle(facing);
            }

            switch (facing.AsInt)
            {
                case 0:
                    return 180f;
                case 1:
                    return 90f;
                case 2:
                    return 0f;
                default:
                    return 270f;
            }
        }

        private void QueueLockJob(LocalTargetInfo target)
        {
            if (Caster?.jobs == null || !target.IsValid)
            {
                return;
            }

            Job lockJob = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("CEO_ExterminationSlashLock"), target);
            lockJob.playerForced = true;
            Caster.jobs.TryTakeOrderedJob(lockJob, JobTag.Misc, requestQueueing: true);
        }
    }
}
