using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CompAbilityEffect_GodTerminate : CompAbilityEffect, ICompAbilityEffectOnJumpCompleted
    {
        private new CompProperties_AbilityGodTerminate Props => (CompProperties_AbilityGodTerminate)props;

        public int DelayTicks => Props.explosionDelayTicks;

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return target.IsValid;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (map == null || !target.IsValid)
            {
                return;
            }

            GenDraw.DrawFieldEdges(ExplosionDamageCells(map, target.Cell));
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

            CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
            if (controller != null)
            {
                controller.QueueGodTerminate(caster, origin, landingCell, this);
            }
            else
            {
                ExecuteDelayedExplosion(caster, map, origin, landingCell);
            }
        }

        public void ExecuteDelayedExplosion(Pawn caster, Map map, IntVec3 origin, IntVec3 center)
        {
            if (caster == null || map == null)
            {
                return;
            }

            AbilityDamageProfile damageProfile = CEOAbilityDamageUtility.Resolve(caster, Props.damageDef, Props.damageMultiplier, Props.armorPenetration);
            if (damageProfile.DamageDef == null)
            {
                return;
            }

            Vector3 effectPos = center.ToVector3Shifted() + new Vector3(0f, 0f, 1f);
            CEOEffectUtility.SpawnStaticMote("CEO_Mote_GodTerminateLand", map, effectPos, 1f);
            FleckMaker.ThrowDustPuff(effectPos, map, 3f);
            DefDatabase<SoundDef>.GetNamedSilentFail("Explosion_Bomb")?.PlayOneShot(new TargetInfo(center, map));
            Find.CameraDriver?.shaker.DoShake(0.18f, 15);

            foreach (Pawn pawn in PawnsInBlast(map, center, caster))
            {
                pawn.TakeDamage(new DamageInfo(damageProfile.DamageDef, damageProfile.DamageAmount, damageProfile.ArmorPenetration, -1f, caster));
                if (pawn.Spawned && !pawn.Dead)
                {
                    LaunchPawnFar(pawn, center, map);
                }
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
            foreach (IntVec3 cell in ExplosionDamageCells(map, center))
            {
                Pawn pawn = cell.GetFirstPawn(map);
                if (pawn != null && pawn.Spawned && !pawn.Dead && CompAbilityEffect_ExterminationSlash.CanDamage(caster, pawn) && !pawns.Contains(pawn))
                {
                    pawns.Add(pawn);
                }
            }

            return pawns;
        }

        private List<IntVec3> ExplosionDamageCells(Map map, IntVec3 center)
        {
            List<IntVec3> cells = new List<IntVec3>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, Props.explosionRadius, useCenter: true))
            {
                if (cell.InBounds(map))
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        private void LaunchPawnFar(Pawn pawn, IntVec3 center, Map map)
        {
            IntVec3 direction = ResolveRelativeDirection(pawn.Position - center);
            IntVec3 step = ResolveStep(direction);
            IntVec3 destination = pawn.Position;
            for (int i = 0; i < Props.launchDistance; i++)
            {
                IntVec3 next = destination + step;
                if (!next.InBounds(map) || !next.Walkable(map) || next.Impassable(map) || next.GetFirstPawn(map) != null)
                {
                    break;
                }

                destination = next;
            }

            if (destination == pawn.Position)
            {
                destination = CellFinder.RandomClosewalkCellNear(pawn.Position, map, 2);
            }

            ThingDef flyerDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GiantCrushVictimFlyer");
            CEOImpactPawnFlyer flyer = CEOImpactPawnFlyer.MakeFlyer(flyerDef, pawn, destination, null);
            if (flyer != null)
            {
                GenSpawn.Spawn(flyer, pawn.Position, map);
            }
        }

        private static IntVec3 ResolveRelativeDirection(IntVec3 primary)
        {
            if (primary != IntVec3.Zero)
            {
                return primary;
            }

            return new IntVec3(0, 0, 1);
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
