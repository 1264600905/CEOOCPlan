using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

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
                Rot4 facing = ResolveFacing(target.Cell - caster.Position, caster.Rotation);
                caster.rotationTracker.FaceCell(caster.Position + facing.FacingCell);
                CEOEffectUtility.SpawnStaticMote("CEO_Mote_GiantCrushStart", caster.MapHeld, caster.DrawPos + facing.FacingCell.ToVector3() * 0.8f, 1f, caster.DrawPos.AngleToFlat(target.Cell.ToVector3Shifted()));
            }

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

            GenDraw.DrawFieldEdges(DashCollisionCells(caster, target.Cell));
            GenDraw.DrawFieldEdges(LandingDamageCells(map, target.Cell));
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
            caster.rotationTracker.FaceCell(landingCell + ResolveFacing(landingCell - origin, caster.Rotation).FacingCell);
            CEOEffectUtility.SpawnStaticMote("CEO_Mote_GiantCrushLand", map, landingCell.ToVector3Shifted(), 1f, 0f);
            FleckMaker.ThrowDustPuff(landingCell.ToVector3Shifted(), map, 2.2f);
            DefDatabase<SoundDef>.GetNamedSilentFail("Explosion_Bomb")?.PlayOneShot(new TargetInfo(landingCell, map));
            ApplyLandingDamage(caster, map, landingCell);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            foreach (Pawn pawn in PawnsNearStart(parent.pawn, target.Cell))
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

        public void ApplyStartDamage(IntVec3 destination)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (caster == null || map == null)
            {
                return;
            }

            AbilityDamageProfile damageProfile = CEOAbilityDamageUtility.Resolve(caster, Props.damageDef, Props.startDamageMultiplier, Props.armorPenetrationMultiplier);
            if (damageProfile.DamageDef == null)
            {
                return;
            }

            foreach (Thing target in StartDamageTargets(caster, destination))
            {
                target.TakeDamage(new DamageInfo(damageProfile.DamageDef, damageProfile.DamageAmount, damageProfile.ArmorPenetration, -1f, caster));
            }
        }

        public void LaunchDraggedVictim(Pawn victim, IntVec3 origin, IntVec3 destination, List<IntVec3> landingCells)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (caster == null || map == null || victim == null || !victim.Spawned || victim.Dead)
            {
                return;
            }

            Rot4 facing = ResolveFacing(destination - origin, caster.Rotation);
            IntVec3 landingCell = ResolveDraggedVictimCell(map, origin, destination, facing, victim, landingCells);
            ThingDef flyerDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GiantCrushVictimFlyer");
            CEOImpactPawnFlyer flyer = CEOImpactPawnFlyer.MakeFlyer(flyerDef, victim, landingCell, DefDatabase<SoundDef>.GetNamedSilentFail("Explosion_Bomb"));
            if (flyer != null)
            {
                GenSpawn.Spawn(flyer, victim.Position, map);
            }
        }

        private void ApplyLandingDamage(Pawn caster, Map map, IntVec3 landingCell)
        {
            AbilityDamageProfile damageProfile = CEOAbilityDamageUtility.Resolve(caster, Props.damageDef, Props.landingDamageMultiplier, Props.armorPenetrationMultiplier);
            if (damageProfile.DamageDef == null)
            {
                return;
            }

            HashSet<Thing> damagedTargets = new HashSet<Thing>();
            foreach (IntVec3 cell in LandingDamageCells(map, landingCell))
            {
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing thing = things[i];
                    if (!CompAbilityEffect_ExterminationSlash.CanDamage(caster, thing) || !damagedTargets.Add(thing))
                    {
                        continue;
                    }

                    thing.TakeDamage(new DamageInfo(damageProfile.DamageDef, damageProfile.DamageAmount, damageProfile.ArmorPenetration, -1f, caster));
                    if (thing is Pawn pawn && pawn.Spawned && !pawn.Dead)
                    {
                        LaunchImpactVictim(caster, pawn, landingCell, map);
                    }
                }
            }
        }

        public List<IntVec3> GetLandingDamageCells(IntVec3 landingCell)
        {
            return LandingDamageCells(parent.pawn.MapHeld, landingCell);
        }

        private List<IntVec3> LandingDamageCells(Map map, IntVec3 landingCell)
        {
            List<IntVec3> cells = new List<IntVec3>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(landingCell, Props.explosionRadius, useCenter: true))
            {
                if (cell.InBounds(map))
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        private IntVec3 ResolveDraggedVictimCell(Map map, IntVec3 origin, IntVec3 destination, Rot4 facing, Pawn victim, List<IntVec3> landingCells)
        {
            IntVec3 right = new IntVec3(facing.FacingCell.z, 0, -facing.FacingCell.x);
            int lateralOffset = Mathf.Clamp((victim.Position.x - origin.x) * right.x + (victim.Position.z - origin.z) * right.z, -1, 1);
            IntVec3 preferredCell = destination + right * lateralOffset;
            if (preferredCell.InBounds(map) && preferredCell.Walkable(map) && preferredCell.GetFirstPawn(map) == null)
            {
                landingCells.Remove(preferredCell);
                return preferredCell;
            }

            for (int i = 0; i < landingCells.Count; i++)
            {
                IntVec3 cell = landingCells[i];
                if (cell == destination || cell.GetFirstPawn(map) != null || !cell.Walkable(map))
                {
                    continue;
                }

                landingCells.RemoveAt(i);
                return cell;
            }

            return CellFinder.RandomClosewalkCellNear(destination, map, 2);
        }

        private void LaunchImpactVictim(Pawn caster, Pawn victim, IntVec3 landingCell, Map map)
        {
            IntVec3 direction = victim.Position - landingCell;
            if (direction == IntVec3.Zero)
            {
                direction = new IntVec3(0, 0, 1);
            }

            direction = new IntVec3(System.Math.Sign(direction.x), 0, System.Math.Sign(direction.z));
            IntVec3 destination = victim.Position + direction * 2;
            if (!destination.InBounds(map) || !destination.Walkable(map))
            {
                destination = CellFinder.RandomClosewalkCellNear(victim.Position, map, 2);
            }

            ThingDef flyerDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GiantCrushVictimFlyer");
            CEOImpactPawnFlyer flyer = CEOImpactPawnFlyer.MakeFlyer(flyerDef, victim, destination, null);
            if (flyer != null)
            {
                GenSpawn.Spawn(flyer, victim.Position, map);
            }
        }

        private static IEnumerable<Pawn> PawnsNearStart(Pawn caster, IntVec3 destination)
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

        private IEnumerable<Thing> StartDamageTargets(Pawn caster, IntVec3 destination)
        {
            HashSet<Thing> targets = new HashSet<Thing>();
            Map map = caster.MapHeld;
            if (map == null)
            {
                yield break;
            }

            foreach (IntVec3 cell in StartDamageCells(caster, destination))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing thing = things[i];
                    if (!CompAbilityEffect_ExterminationSlash.CanDamage(caster, thing) || !targets.Add(thing))
                    {
                        continue;
                    }

                    yield return thing;
                }
            }
        }

        private List<IntVec3> StartDamageCells(Pawn caster, IntVec3 destination)
        {
            List<IntVec3> cells = new List<IntVec3>();
            Map map = caster.MapHeld;
            if (map == null)
            {
                return cells;
            }

            IntVec3 origin = caster.Position;
            Rot4 facing = ResolveFacing(destination - origin, caster.Rotation);
            IntVec3 forward = facing.FacingCell;
            IntVec3 right = new IntVec3(forward.z, 0, -forward.x);

            for (int depth = 1; depth <= 3; depth++)
            {
                IntVec3 rowCenter = origin + forward * depth;
                for (int offset = -1; offset <= 1; offset++)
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

        private List<IntVec3> DashCollisionCells(Pawn caster, IntVec3 destination)
        {
            return DashCollisionCells(caster.MapHeld, caster.Position, destination, ResolveFacing(destination - caster.Position, caster.Rotation));
        }

        internal static List<IntVec3> DashCollisionCells(Map map, IntVec3 origin, IntVec3 destination, Rot4 facing)
        {
            List<IntVec3> cells = new List<IntVec3>();
            HashSet<IntVec3> uniqueCells = new HashSet<IntVec3>();
            if (map == null)
            {
                return cells;
            }

            IntVec3 right = new IntVec3(facing.FacingCell.z, 0, -facing.FacingCell.x);
            foreach (IntVec3 lineCell in GenSight.PointsOnLineOfSight(origin, destination))
            {
                for (int offset = -1; offset <= 1; offset++)
                {
                    IntVec3 cell = lineCell + right * offset;
                    if (!cell.InBounds(map) || !uniqueCells.Add(cell))
                    {
                        continue;
                    }

                    cells.Add(cell);
                }
            }

            return cells;
        }

        internal static IEnumerable<Pawn> PawnsInDashCollisionBand(Map map, IntVec3 center, Rot4 facing)
        {
            if (map == null)
            {
                yield break;
            }

            IntVec3 right = new IntVec3(facing.FacingCell.z, 0, -facing.FacingCell.x);
            for (int offset = -1; offset <= 1; offset++)
            {
                IntVec3 cell = center + right * offset;
                if (!cell.InBounds(map))
                {
                    continue;
                }

                Pawn pawn = cell.GetFirstPawn(map);
                if (pawn != null)
                {
                    yield return pawn;
                }
            }
        }

        internal static Rot4 ResolveFacing(IntVec3 delta, Rot4 fallback)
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
