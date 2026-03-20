using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TempProject
{
    public class CompAbilityEffect_GiantCrush : CompAbilityEffect, ICompAbilityEffectOnJumpCompleted
    {
        private new CompProperties_AbilityGiantCrush Props => (CompProperties_AbilityGiantCrush)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            if (caster.MapHeld != null)
            {
                CEOEffectUtility.SpawnStaticMote("CEO_Mote_GiantCrushStart", caster.MapHeld, caster.DrawPos + caster.Rotation.FacingCell.ToVector3() * 0.8f, 1f, caster.DrawPos.AngleToFlat(target.Cell.ToVector3Shifted()));
            }

            foreach (Pawn pawn in PawnsToStun(caster, target.Cell))
            {
                if (pawn == null || !pawn.HostileTo(caster))
                {
                    continue;
                }

                pawn.stances.stunner.StunFor(Props.stunTicks, caster, addBattleLog: false, showMote: true);
            }

            base.Apply(target, dest);
        }

        public void OnJumpCompleted(IntVec3 origin, LocalTargetInfo target)
        {
            Pawn caster = parent.pawn;
            Map map = caster.MapHeld;
            if (map == null)
            {
                return;
            }

            IntVec3 landingCell = caster.Position;
            CEOEffectUtility.SpawnStaticMote("CEO_Mote_GiantCrushLand", map, landingCell.ToVector3Shifted(), 1f);
            FleckMaker.ThrowDustPuff(landingCell.ToVector3Shifted(), map, 2.2f);
            GenExplosion.DoExplosion(
                landingCell,
                map,
                Props.explosionRadius,
                Props.explosionDamageDef,
                caster,
                Props.explosionDamage,
                armorPenetration: 0.4f,
                applyDamageToExplosionCellsNeighbors: true);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            foreach (Pawn pawn in PawnsToStun(parent.pawn, target.Cell))
            {
                if (pawn != null && pawn.HostileTo(parent.pawn))
                {
                    return true;
                }
            }

            return true;
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn caster = parent.pawn;
            Map map = caster.MapHeld;
            IntVec3 cell = target.Cell;
            if (map == null || !cell.IsValid || !cell.InBounds(map))
            {
                return Reject(showMessages, "CEO_GiantCrushInvalidTarget");
            }

            if (cell == caster.Position)
            {
                return Reject(showMessages, "CEO_GiantCrushInvalidTarget");
            }

            if (caster.Position.DistanceTo(cell) > Props.jumpRange)
            {
                return Reject(showMessages, "CEO_GiantCrushOutOfRange");
            }

            if (cell.Impassable(map) || !cell.Walkable(map))
            {
                return Reject(showMessages, "CEO_GiantCrushBlocked");
            }

            return base.Valid(target, showMessages);
        }

        private bool Reject(bool showMessages, string key)
        {
            if (showMessages)
            {
                Messages.Message(key.Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }

            return false;
        }

        private static IEnumerable<Pawn> PawnsToStun(Pawn caster, IntVec3 destination)
        {
            IntVec3 origin = caster.Position;
            Rot4 facing = ResolveFacing(destination - origin, caster.Rotation);
            Map map = caster.MapHeld;

            IntVec3 front = origin + facing.FacingCell;
            if (front.InBounds(map))
            {
                Pawn pawn = front.GetFirstPawn(map);
                if (pawn != null)
                {
                    yield return pawn;
                }
            }

            IntVec3 left = origin + facing.FacingCell + facing.Rotated(RotationDirection.Counterclockwise).FacingCell;
            if (left.InBounds(map))
            {
                Pawn pawn = left.GetFirstPawn(map);
                if (pawn != null)
                {
                    yield return pawn;
                }
            }

            IntVec3 right = origin + facing.FacingCell + facing.Rotated(RotationDirection.Clockwise).FacingCell;
            if (right.InBounds(map))
            {
                Pawn pawn = right.GetFirstPawn(map);
                if (pawn != null)
                {
                    yield return pawn;
                }
            }
        }

        private static Rot4 ResolveFacing(IntVec3 delta, Rot4 fallback)
        {
            if (delta.x == 0 && delta.z == 0)
            {
                return fallback;
            }

            if (System.Math.Abs(delta.x) > System.Math.Abs(delta.z))
            {
                return delta.x >= 0 ? Rot4.East : Rot4.West;
            }

            return delta.z >= 0 ? Rot4.North : Rot4.South;
        }
    }
}
