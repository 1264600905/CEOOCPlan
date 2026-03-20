using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    public class CompAbilityEffect_GodTerminate : CompAbilityEffect, ICompAbilityEffectOnJumpCompleted
    {
        private new CompProperties_AbilityGodTerminate Props => (CompProperties_AbilityGodTerminate)props;

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return target.IsValid;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster.MapHeld;
            if (map != null)
            {
                Vector3 origin = caster.DrawPos;
                Vector3 destination = target.Cell.ToVector3Shifted();
                CEOEffectUtility.SpawnStaticMote("CEO_Mote_GodTerminateStart", map, origin, 1f, origin.AngleToFlat(destination));
                CEOEffectUtility.SpawnTrail("CEO_Mote_GodTerminateFlight", map, origin, destination, 4, 0.9f);
            }

            base.Apply(target, dest);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn caster = parent.pawn;
            Map map = caster.MapHeld;
            IntVec3 cell = target.Cell;
            if (map == null || !cell.IsValid || !cell.InBounds(map))
            {
                return Reject(showMessages, "CEO_GodTerminateInvalidTarget");
            }

            if (cell == caster.Position)
            {
                return Reject(showMessages, "CEO_GodTerminateInvalidTarget");
            }

            if (caster.Position.DistanceTo(cell) > Props.jumpRange)
            {
                return Reject(showMessages, "CEO_GodTerminateOutOfRange");
            }

            if (cell.Impassable(map) || !cell.Walkable(map))
            {
                return Reject(showMessages, "CEO_GodTerminateBlocked");
            }

            return base.Valid(target, showMessages);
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
            CEOEffectUtility.SpawnStaticMote("CEO_Mote_GodTerminateLand", map, landingCell.ToVector3Shifted(), 1f);
            FleckMaker.ThrowDustPuff(landingCell.ToVector3Shifted(), map, 3f);
            GenExplosion.DoExplosion(
                landingCell,
                map,
                Props.explosionRadius,
                Props.explosionDamageDef,
                caster,
                Props.explosionDamage,
                armorPenetration: 0.5f,
                applyDamageToExplosionCellsNeighbors: true);

            foreach (Pawn pawn in PawnsInBlast(map, landingCell, caster))
            {
                KnockbackPawn(pawn, landingCell, map);
            }
        }

        private bool Reject(bool showMessages, string key)
        {
            if (showMessages)
            {
                Messages.Message(key.Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }

            return false;
        }

        private IEnumerable<Pawn> PawnsInBlast(Map map, IntVec3 center, Pawn caster)
        {
            List<Pawn> pawns = new List<Pawn>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, Props.explosionRadius, useCenter: true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }

                Pawn pawn = cell.GetFirstPawn(map);
                if (pawn != null && pawn != caster && pawn.Spawned && !pawns.Contains(pawn))
                {
                    pawns.Add(pawn);
                }
            }

            return pawns;
        }

        private void KnockbackPawn(Pawn pawn, IntVec3 center, Map map)
        {
            IntVec3 delta = pawn.Position - center;
            if (delta.x == 0 && delta.z == 0)
            {
                delta = pawn.Position - parent.pawn.Position;
            }

            IntVec3 step = ResolveStep(delta);
            IntVec3 current = pawn.Position;
            for (int i = 0; i < Props.knockbackDistance; i++)
            {
                IntVec3 next = current + step;
                if (!next.InBounds(map) || !next.Walkable(map) || next.Impassable(map))
                {
                    break;
                }

                current = next;
            }

            if (current != pawn.Position)
            {
                pawn.Position = current;
                FleckMaker.ThrowDustPuff(current.ToVector3Shifted(), map, 1.1f);
            }
        }

        private static IntVec3 ResolveStep(IntVec3 delta)
        {
            int stepX = delta.x == 0 ? 0 : delta.x > 0 ? 1 : -1;
            int stepZ = delta.z == 0 ? 0 : delta.z > 0 ? 1 : -1;
            if (stepX == 0 && stepZ == 0)
            {
                stepZ = 1;
            }

            return new IntVec3(stepX, 0, stepZ);
        }
    }
}
