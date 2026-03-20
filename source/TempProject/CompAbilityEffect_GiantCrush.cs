using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TempProject
{
    public class CompAbilityEffect_GiantCrush : CompAbilityEffect
    {
        private new CompProperties_AbilityGiantCrush Props => (CompProperties_AbilityGiantCrush)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster.MapHeld;
            if (map == null)
            {
                return;
            }

            IntVec3 destination = target.Cell;
            if (!destination.IsValid || !destination.InBounds(map) || destination == caster.Position)
            {
                return;
            }

            foreach (Pawn pawn in PawnsToStun(caster, destination))
            {
                if (pawn == null || !pawn.HostileTo(caster))
                {
                    continue;
                }

                pawn.stances.stunner.StunFor(Props.stunTicks, caster, addBattleLog: false, showMote: true);
            }

            EffecterDefOf.Skip_Entry.Spawn(caster.Position, map).Cleanup();

            caster.Position = destination;
            if ((caster.Faction == Faction.OfPlayer || caster.IsPlayerControlled) && destination.Fogged(map))
            {
                FloodFillerFog.FloodUnfog(destination, map);
            }

            EffecterDefOf.Skip_Exit.Spawn(destination, map).Cleanup();
            FleckMaker.ThrowDustPuff(destination.ToVector3Shifted(), map, 2.2f);
            GenExplosion.DoExplosion(
                destination,
                map,
                Props.explosionRadius,
                Props.explosionDamageDef,
                caster,
                Props.explosionDamage,
                armorPenetration: 0.4f,
                applyDamageToExplosionCellsNeighbors: true);

            base.Apply(target, dest);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            GenDraw.DrawTargetHighlight(target);
            GenDraw.DrawRadiusRing(parent.pawn.Position, Props.jumpRange);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            IntVec3 cell = target.Cell;
            if (!cell.IsValid || !cell.InBounds(parent.pawn.MapHeld))
            {
                return false;
            }

            foreach (Pawn pawn in PawnsToStun(parent.pawn, cell))
            {
                if (pawn != null && pawn.HostileTo(parent.pawn))
                {
                    return true;
                }
            }

            return false;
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
            IntVec3 delta = destination - origin;
            Rot4 facing = ResolveFacing(delta, caster.Rotation);
            Map map = caster.MapHeld;

            yield return origin + facing.FacingCell is IntVec3 front && front.InBounds(map)
                ? front.GetFirstPawn(map)
                : null;

            IntVec3 left = origin + facing.FacingCell + facing.Rotated(RotationDirection.Counterclockwise).FacingCell;
            if (left.InBounds(map))
            {
                yield return left.GetFirstPawn(map);
            }

            IntVec3 right = origin + facing.FacingCell + facing.Rotated(RotationDirection.Clockwise).FacingCell;
            if (right.InBounds(map))
            {
                yield return right.GetFirstPawn(map);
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
