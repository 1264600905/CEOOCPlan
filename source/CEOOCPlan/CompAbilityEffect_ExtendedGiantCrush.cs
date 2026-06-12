using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CompAbilityEffect_ExtendedGiantCrush : CompAbilityEffect
    {
        private const string HitMoteDefName = "CEO_Mote_ExtendedGiantCrushHit";

        public struct TrajectoryPlan
        {
            public Vector3 direction;
            public Vector3 approachEnd;
            public Vector3 carryEnd;
            public Vector3 reverseEnd;
            public bool approachBlocked;
            public bool reachedVictim;
            public bool carryHitObstacle;
            public bool hasCarry;
            public bool hasReverse;
        }

        private new CompProperties_AbilityExtendedGiantCrush Props => (CompProperties_AbilityExtendedGiantCrush)props;

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return false;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            Pawn victim = target.Pawn;
            if (caster == null || map == null || victim == null || victim == caster)
            {
                return;
            }

            if (!CompAbilityEffect_ExterminationSlash.CanDamage(caster, victim))
            {
                return;
            }

            CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
            if (controller == null)
            {
                return;
            }

            Rot4 facing = CompAbilityEffect_GiantCrush.ResolveFacing(victim.PositionHeld - caster.PositionHeld, caster.Rotation);
            caster.rotationTracker.FaceCell(caster.PositionHeld + facing.FacingCell);
            CEOEffectUtility.SpawnStaticMote(
                "CEO_Mote_GiantCrushStart",
                map,
                caster.DrawPos + facing.FacingCell.ToVector3() * 0.8f,
                1f,
                caster.DrawPos.AngleToFlat(victim.DrawPos));
            controller.QueueExtendedGiantCrush(caster, victim, this);
            base.Apply(target, dest);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn caster = parent.pawn;
            Pawn victim = target.Pawn;
            Map map = caster?.MapHeld;
            if (caster == null || map == null || victim == null || victim == caster || victim.Destroyed)
            {
                return RejectInvalid(showMessages);
            }

            if (caster.Position.DistanceTo(victim.Position) > Props.approachRange)
            {
                if (showMessages)
                {
                    Messages.Message("CEO_GiantCrushOutOfRange".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

            if (!CompAbilityEffect_ExterminationSlash.CanDamage(caster, victim))
            {
                return RejectInvalid(showMessages);
            }

            return base.Valid(target, showMessages);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            Pawn victim = target.Pawn;
            if (caster == null || map == null || victim == null)
            {
                return;
            }

            Vector3 targetPos = victim.DrawPos;
            Vector3 startPos = caster.DrawPos;
            TrajectoryPlan plan = BuildTrajectoryPlan(caster, map, targetPos);
            var previewCells = new List<IntVec3>();
            var seenCells = new HashSet<IntVec3>();
            AddPreviewCells(map, startPos, plan.approachEnd, seenCells, previewCells);
            if (plan.hasCarry)
            {
                AddPreviewCells(map, plan.approachEnd, plan.carryEnd, seenCells, previewCells);
            }

            if (plan.hasReverse)
            {
                AddPreviewCells(map, plan.carryEnd, plan.reverseEnd, seenCells, previewCells);
            }

            GenDraw.DrawTargetHighlight(victim);
            GenDraw.DrawFieldEdges(previewCells);
        }

        public float ApproachRange => Props.approachRange;

        public float CarryRange => Props.carryRange;

        public float ExplosionRadius => Props.explosionRadius;

        public DamageDef DamageDef => Props.damageDef;

        public float ArmorPenetration => Props.armorPenetration;

        public float ApproachDamageMultiplier => Props.approachDamageMultiplier;

        public float CarryDamageMultiplier => Props.carryDamageMultiplier;

        public int GrabStunTicks => Props.stunTicks;

        public Vector3 ResolveApproachDestination(Pawn caster, Map map, Vector3 targetPos, Vector3 lockedDirection, out bool hitObstacle)
        {
            if (caster == null || map == null)
            {
                hitObstacle = false;
                return targetPos;
            }

            Vector3 start = caster.DrawPos;
            Vector3 direction = new Vector3(lockedDirection.x, 0f, lockedDirection.z);
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = ResolveDirectionVector(start, targetPos);
            }

            direction.Normalize();
            Vector3 toTarget = targetPos - start;
            toTarget.y = 0f;
            float projectedDistance = Vector3.Dot(toTarget, direction);
            float distance = Mathf.Min(Props.approachRange, Mathf.Max(0f, projectedDistance));
            return ResolveLinearDestination(map, start, direction, distance, out hitObstacle);
        }

        public Vector3 ResolveCarryDestination(Map map, Vector3 start, Vector3 direction, out bool hitObstacle)
        {
            return ResolveLinearDestination(map, start, direction, Props.carryRange, out hitObstacle);
        }

        public Vector3 ResolveLinearDestination(Map map, Vector3 start, Vector3 direction, float maxDistance, out bool hitObstacle)
        {
            hitObstacle = false;
            if (map == null)
            {
                return start;
            }

            Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
            if (flatDirection.sqrMagnitude < 0.0001f)
            {
                flatDirection = Vector3.forward;
            }

            flatDirection.Normalize();
            Vector3 current = start;
            float travelled = 0f;
            const float sampleStep = 0.22f;

            while (travelled < maxDistance - 0.001f)
            {
                float step = Mathf.Min(sampleStep, maxDistance - travelled);
                Vector3 next = current + flatDirection * step;
                IntVec3 cell = next.ToIntVec3();
                if (!cell.InBounds(map) || cell.Impassable(map) || !cell.Walkable(map))
                {
                    hitObstacle = true;
                    break;
                }

                current = next;
                travelled += step;
            }

            return current;
        }

        public bool ReachedPosition(Vector3 current, Vector3 target, float tolerance = 0.45f)
        {
            return HorizontalDistance(current, target) <= tolerance;
        }

        public TrajectoryPlan BuildTrajectoryPlan(Pawn caster, Map map, Vector3 targetPos)
        {
            TrajectoryPlan plan = new TrajectoryPlan
            {
                direction = ResolveDirectionVector(caster?.DrawPos ?? targetPos, targetPos)
            };

            if (caster == null || map == null)
            {
                plan.approachEnd = targetPos;
                plan.carryEnd = targetPos;
                plan.reverseEnd = targetPos;
                return plan;
            }

            plan.approachEnd = ResolveApproachDestination(caster, map, targetPos, plan.direction, out plan.approachBlocked);
            plan.reachedVictim = !plan.approachBlocked && ReachedPosition(plan.approachEnd, targetPos);
            plan.carryEnd = plan.approachEnd;
            plan.reverseEnd = plan.approachEnd;

            if (!plan.reachedVictim)
            {
                return plan;
            }

            plan.carryEnd = ResolveCarryDestination(map, plan.approachEnd, plan.direction, out plan.carryHitObstacle);
            plan.hasCarry = !ReachedPosition(plan.approachEnd, plan.carryEnd);
            plan.reverseEnd = ResolveCarryDestination(map, plan.carryEnd, -plan.direction, out _);
            plan.hasReverse = !ReachedPosition(plan.carryEnd, plan.reverseEnd);
            return plan;
        }

        public void ApplyExplosion(Pawn caster, Map map, Vector3 center, float damageMultiplier, Pawn carriedVictim = null)
        {
            IntVec3 cell = center.ToIntVec3();
            if (map == null || !cell.InBounds(map))
            {
                return;
            }

            DefDatabase<SoundDef>.GetNamedSilentFail("Explosion_Bomb")?.PlayOneShot(new TargetInfo(cell, map));
            FleckMaker.ThrowDustPuff(center, map, System.Math.Max(1.4f, Props.explosionRadius * 1.5f));
            Find.CameraDriver?.shaker.DoShake(0.14f);

            AbilityDamageProfile profile = CEOAbilityDamageUtility.Resolve(caster, Props.damageDef, damageMultiplier, Props.armorPenetration);
            if (profile.DamageDef == null)
            {
                return;
            }

            SpawnHitEffect(caster, map, center);
            CompAbilityEffectUtility.DoShockwaveDamage(caster, map, cell, Props.explosionRadius, profile.DamageDef, profile.DamageAmount, profile.ArmorPenetration, launchDistance: 3, skipLaunchThing: carriedVictim);
        }

        public void ApplyGrabImpact(Pawn caster, Pawn victim, Vector3 center)
        {
            Map map = caster?.MapHeld;
            IntVec3 cell = center.ToIntVec3();
            if (caster == null || map == null || !cell.InBounds(map))
            {
                return;
            }

            CompAbilityEffectUtility.SpawnShockwave(map, cell, 0.85f);
            if (victim == null || victim.Destroyed || !CompAbilityEffect_ExterminationSlash.CanDamage(caster, victim))
            {
                return;
            }

            AbilityDamageProfile profile = CEOAbilityDamageUtility.Resolve(caster, Props.damageDef, Props.approachDamageMultiplier, Props.armorPenetration);
            if (profile.DamageDef != null)
            {
                victim.TakeDamage(new DamageInfo(profile.DamageDef, profile.DamageAmount, profile.ArmorPenetration, -1f, caster));
            }

            victim.stances?.stunner?.StunFor(Props.stunTicks, caster, addBattleLog: false, showMote: false);
        }

        private static void SpawnHitEffect(Pawn caster, Map map, Vector3 center)
        {
            if (map == null)
            {
                return;
            }

            float rotation = 0f;
            if (caster != null)
            {
                Vector3 delta = center - caster.DrawPos;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.0001f)
                {
                    rotation = caster.DrawPos.AngleToFlat(center);
                }
            }

            CEOEffectUtility.SpawnStaticMote(HitMoteDefName, map, center, 1f, rotation);
        }

        public static Vector3 ResolveDirectionVector(IntVec3 from, IntVec3 to)
        {
            return ResolveDirectionVector(from.ToVector3Shifted(), to.ToVector3Shifted());
        }

        public static Vector3 ResolveDirectionVector(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.0001f)
            {
                return Vector3.forward;
            }

            return delta.normalized;
        }

        public static IntVec3 ResolveDirectionCell(Vector3 direction)
        {
            Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
            if (flatDirection.sqrMagnitude < 0.0001f)
            {
                flatDirection = Vector3.forward;
            }

            flatDirection.Normalize();
            return new IntVec3(Mathf.RoundToInt(flatDirection.x * 100f), 0, Mathf.RoundToInt(flatDirection.z * 100f));
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

        private static void AddPreviewCells(Map map, Vector3 start, Vector3 end, HashSet<IntVec3> seenCells, List<IntVec3> previewCells)
        {
            if (map == null || seenCells == null || previewCells == null)
            {
                return;
            }

            Vector3 delta = end - start;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance <= 0.001f)
            {
                TryAddPreviewCell(map, start.ToIntVec3(), seenCells, previewCells);
                return;
            }

            Vector3 direction = delta / distance;
            const float sampleStep = 0.22f;
            float travelled = 0f;
            while (travelled <= distance + 0.001f)
            {
                Vector3 sample = start + direction * travelled;
                TryAddPreviewCell(map, sample.ToIntVec3(), seenCells, previewCells);
                travelled += sampleStep;
            }

            TryAddPreviewCell(map, end.ToIntVec3(), seenCells, previewCells);
        }

        private static void TryAddPreviewCell(Map map, IntVec3 cell, HashSet<IntVec3> seenCells, List<IntVec3> previewCells)
        {
            if (cell.InBounds(map) && seenCells.Add(cell))
            {
                previewCells.Add(cell);
            }
        }

        private static bool RejectInvalid(bool showMessages)
        {
            if (showMessages)
            {
                Messages.Message("CEO_GiantCrushInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }

            return false;
        }
    }
}
