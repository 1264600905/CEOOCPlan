using System.Collections.Generic;
using RimWorld;
using Verse;
using UnityEngine;

namespace CEOOCPlan
{
    public static class CompAbilityEffectUtility
    {
        public static bool TryConsumeEnergy(CompAbilityEffect comp)
        {
            if (comp?.parent == null)
            {
                return false;
            }

            CompAbilityCost_Energy energyCost = comp.parent.CompOfType<CompAbilityCost_Energy>();
            return energyCost == null || energyCost.Consume();
        }

        public static List<IntVec3> RadialCells(Map map, IntVec3 center, float radius)
        {
            List<IntVec3> cells = new List<IntVec3>();
            if (map == null)
            {
                return cells;
            }

            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, radius, useCenter: true))
            {
                if (cell.InBounds(map))
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        public static List<IntVec3> LineCells(IntVec3 start, IntVec3 end, Map map)
        {
            List<IntVec3> cells = new List<IntVec3>();
            if (map == null)
            {
                return cells;
            }

            foreach (IntVec3 cell in GenSight.PointsOnLineOfSight(start, end))
            {
                if (cell.InBounds(map))
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        public static void DoShockwaveDamage(Pawn caster, Map map, IntVec3 center, float radius, DamageDef damageDef, int damageAmount, float armorPenetration, int launchDistance, Thing skipLaunchThing = null)
        {
            DoShockwaveDamage(caster, map, center, radius, damageDef, damageAmount, armorPenetration, launchDistance,
                Mathf.Max(0.9f, radius * 0.55f), Mathf.Max(1f, radius * 0.65f), skipLaunchThing);
        }

        public static void DoShockwaveDamage(Pawn caster, Map map, IntVec3 center, float radius, DamageDef damageDef, int damageAmount, float armorPenetration, int launchDistance, float flashScale, float shockwaveScale, Thing skipLaunchThing = null)
        {
            if (caster == null || map == null || damageDef == null)
            {
                return;
            }

            FleckMaker.Static(center, map, FleckDefOf.ExplosionFlash, flashScale);
            SpawnShockwave(map, center, shockwaveScale);

            HashSet<Thing> hitThings = new HashSet<Thing>();
            foreach (IntVec3 cell in RadialCells(map, center, radius))
            {
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing thing = things[i];
                    if (!CompAbilityEffect_ExterminationSlash.CanDamage(caster, thing) || !hitThings.Add(thing))
                    {
                        continue;
                    }

                    thing.TakeDamage(new DamageInfo(damageDef, damageAmount, armorPenetration, -1f, caster));
                    if (thing is Pawn pawn && pawn.Spawned && !pawn.Dead && launchDistance > 0 && thing != skipLaunchThing)
                    {
                        LaunchPawnAway(caster, pawn, center, map, launchDistance);
                    }
                }
            }
        }

        public static void LaunchPawnAway(Pawn caster, Pawn pawn, IntVec3 center, Map map, int launchDistance)
        {
            if (pawn == null || map == null || launchDistance <= 0)
            {
                return;
            }

            IntVec3 delta = pawn.Position - center;
            int stepX = delta.x == 0 ? 0 : (delta.x > 0 ? 1 : -1);
            int stepZ = delta.z == 0 ? 0 : (delta.z > 0 ? 1 : -1);
            if (stepX == 0 && stepZ == 0)
            {
                stepZ = 1;
            }

            IntVec3 destination = pawn.Position;
            for (int i = 0; i < launchDistance; i++)
            {
                IntVec3 next = destination + new IntVec3(stepX, 0, stepZ);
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

        public static void SpawnShockwave(Map map, IntVec3 center, float scale)
        {
            if (map == null)
            {
                return;
            }

            FleckDef fleckDef = DefDatabase<FleckDef>.GetNamedSilentFail("ShockwaveFast");
            if (fleckDef != null)
            {
                FleckMaker.Static(center.ToVector3Shifted(), map, fleckDef, scale);
            }
        }
    }
}
