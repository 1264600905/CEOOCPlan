using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompAbilityEffect_PurpleAid : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (caster == null || map == null || !target.IsValid)
            {
                return;
            }

            IntVec3 spawnCell = target.Cell;
            if (!spawnCell.InBounds(map) || !spawnCell.Standable(map))
            {
                spawnCell = CellFinder.RandomClosewalkCellNear(target.Cell, map, 2);
            }

            ThingDef portalDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_Mote_PurpleAidPortal");
            ThingDef mineDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_PurpleAidMine");
            if (portalDef == null && mineDef == null)
            {
                return;
            }

            if (!CompAbilityEffectUtility.TryConsumeEnergy(this))
            {
                return;
            }

            if (portalDef != null)
            {
                Mote_PurpleAidPortal portal = ThingMaker.MakeThing(portalDef) as Mote_PurpleAidPortal;
                if (portal != null)
                {
                    portal.exactPosition = spawnCell.ToVector3Shifted();
                    portal.Scale = 1.6f;
                    portal.Caster = caster;
                    portal.MineCell = spawnCell;
                    GenSpawn.Spawn(portal, spawnCell, map);
                }
                else if (!SpawnMineDirectly(caster, map, spawnCell, mineDef))
                {
                    return;
                }
            }
            else if (!SpawnMineDirectly(caster, map, spawnCell, mineDef))
            {
                return;
            }

            base.Apply(target, dest);
        }

        private static bool SpawnMineDirectly(Pawn caster, Map map, IntVec3 cell, ThingDef mineDef)
        {
            if (mineDef == null)
            {
                return false;
            }

            Building_PurpleAidMine mine = ThingMaker.MakeThing(mineDef) as Building_PurpleAidMine;
            if (mine == null)
            {
                return false;
            }

            mine.SetOwner(caster);
            GenSpawn.Spawn(mine, cell, map);
            return true;
        }
    }
}
