using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    public class CompAbilityEffect_ExterminationSlash : CompAbilityEffect
    {
        private readonly List<IntVec3> tmpCells = new List<IntVec3>();
        private readonly HashSet<Thing> tmpTargets = new HashSet<Thing>();

        private new CompProperties_AbilityExterminationSlash Props => (CompProperties_AbilityExterminationSlash)props;

        private Pawn Caster => parent.pawn;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Map map = Caster.MapHeld;
            if (map == null)
            {
                return;
            }

            List<IntVec3> cells = AffectedCells(target);
            if (cells.Count > 0)
            {
                Vector3 effectCenter = (target.IsValid && target.Cell.IsValid ? target.Cell : cells[cells.Count / 2]).ToVector3Shifted();
                float rotation = Caster.DrawPos.AngleToFlat(effectCenter) + 270f;
                CEOEffectUtility.SpawnStaticMote("CEO_Mote_ExterminationSlash", map, effectCenter, 0.7f, rotation);
            }

            tmpTargets.Clear();

            for (int i = 0; i < cells.Count; i++)
            {
                IntVec3 cell = cells[i];
                FleckMaker.ThrowDustPuff(cell.ToVector3Shifted(), map, 1.2f);
                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (!CanDamage(thing))
                    {
                        continue;
                    }

                    if (tmpTargets.Add(thing))
                    {
                        thing.TakeDamage(new DamageInfo(Props.damageDef, Props.damageAmount, Props.armorPenetration, -1f, Caster));
                    }
                }
            }

            base.Apply(target, dest);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            GenDraw.DrawFieldEdges(AffectedCells(target));
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            if (Caster.Faction == null)
            {
                return true;
            }

            List<IntVec3> cells = AffectedCells(target);
            bool foundHostile = false;

            for (int i = 0; i < cells.Count; i++)
            {
                List<Thing> things = cells[i].GetThingList(Caster.MapHeld);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (CanDamage(thing))
                    {
                        foundHostile = true;
                        break;
                    }
                }

                if (foundHostile)
                {
                    break;
                }
            }

            return foundHostile;
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            if (AffectedCells(target).Count == 0)
            {
                if (showMessages)
                {
                    Messages.Message("CEO_ExterminationSlashInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

            return base.Valid(target, showMessages);
        }

        private List<IntVec3> AffectedCells(LocalTargetInfo target)
        {
            tmpCells.Clear();

            Map map = Caster.MapHeld;
            if (map == null)
            {
                return tmpCells;
            }

            IntVec3 origin = Caster.Position;
            IntVec3 targetCell = target.Cell.IsValid ? target.Cell : origin + Caster.Rotation.FacingCell;
            IntVec3 delta = targetCell - origin;
            Rot4 facing = ResolveFacing(delta, Caster.Rotation);

            IntVec3 forward = facing.FacingCell;
            IntVec3 right = new IntVec3(forward.z, 0, -forward.x);
            int halfWidth = Props.width / 2;

            for (int depth = 1; depth <= Props.depth; depth++)
            {
                IntVec3 rowCenter = origin + forward * depth;
                for (int offset = -halfWidth; offset <= halfWidth; offset++)
                {
                    IntVec3 cell = rowCenter + right * offset;
                    if (cell.InBounds(map))
                    {
                        tmpCells.Add(cell);
                    }
                }
            }

            return tmpCells;
        }

        private bool CanDamage(Thing thing)
        {
            if (thing == null || thing == Caster || thing.Destroyed || !thing.def.useHitPoints)
            {
                return false;
            }

            if (thing is Pawn pawn)
            {
                return pawn.HostileTo(Caster);
            }

            if (thing.Faction != null && Caster.Faction != null)
            {
                return thing.HostileTo(Caster);
            }

            return thing.def.category == ThingCategory.Building;
        }

        private static Rot4 ResolveFacing(IntVec3 delta, Rot4 fallback)
        {
            if (delta.x == 0 && delta.z == 0)
            {
                return fallback;
            }

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.z))
            {
                return delta.x >= 0 ? Rot4.East : Rot4.West;
            }

            return delta.z >= 0 ? Rot4.North : Rot4.South;
        }
    }
}
