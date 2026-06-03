using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CEOOCPlan
{
    public class CompAbilityEffect_ExterminationSlash : CompAbilityEffect
    {
        private readonly List<IntVec3> tmpCells = new List<IntVec3>();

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
                Rot4 facing = ResolveFacing((target.IsValid && target.Cell.IsValid ? target.Cell : cells[cells.Count / 2]) - Caster.Position, Caster.Rotation);
                float rotation = Caster.DrawPos.AngleToFlat(effectCenter) + 270f;
                CEOEffectUtility.SpawnStaticMote("CEO_Mote_ExterminationSlash", map, effectCenter, 0.7f, rotation);
                CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
                if (controller != null)
                {
                    AbilityDamageProfile damageProfile = CEOAbilityDamageUtility.Resolve(Caster, Props.damageDef, Props.damageMultiplier, Props.armorPenetration);
                    List<Thing> damageTargets = CollectDamageTargets(cells);
                    LogUtil.Message($"[ExterminationSlash.Damage] queue caster={Caster.LabelShortCap} damageDef={damageProfile.DamageDef?.defName ?? "null"} damage={damageProfile.DamageAmount} ap={damageProfile.ArmorPenetration} cells={cells.Count} targets={damageTargets.Count}");
                    controller.QueueExterminationSlash(Caster, cells, damageTargets, damageProfile.DamageDef, damageProfile.DamageAmount, damageProfile.ArmorPenetration, Props.damageFrameIndex);
                }

                QueueLockJob(target);
            }

            base.Apply(target, dest);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            GenDraw.DrawFieldEdges(AffectedCells(target));
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn pawn) || pawn == Caster)
            {
                return false;
            }

            if (Caster.Faction == null || pawn.Faction == null)
            {
                return true;
            }

            return pawn.HostileTo(Caster);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            if (!(target.Thing is Pawn pawn) || pawn == Caster)
            {
                if (showMessages)
                {
                    Messages.Message("CEO_ExterminationSlashInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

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

            for (int depth = 0; depth < Props.depth; depth++)
            {
                IntVec3 rowCenter = targetCell + forward * depth;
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

        internal static void ApplyDamage(Pawn caster, IEnumerable<IntVec3> cells, IEnumerable<Thing> targets, DamageDef damageDef, int damageAmount, float armorPenetration)
        {
            Map map = caster?.MapHeld;
            if (map == null)
            {
                LogUtil.Message("[ExterminationSlash.Damage] abort map=null");
                return;
            }

            if (damageDef == null)
            {
                LogUtil.Message($"[ExterminationSlash.Damage] abort caster={caster?.LabelShortCap ?? "null"} damageDef=null");
                return;
            }

            HashSet<Thing> damagedTargets = new HashSet<Thing>();
            int snapshotHits = 0;
            int areaHits = 0;
            if (targets != null)
            {
                foreach (Thing thing in targets)
                {
                    if (!CanDamage(caster, thing) || !damagedTargets.Add(thing))
                    {
                        continue;
                    }

                    thing.TakeDamage(new DamageInfo(damageDef, damageAmount, armorPenetration, -1f, caster));
                    snapshotHits++;
                    LogUtil.Message($"[ExterminationSlash.Damage] snapshot-hit target={thing.LabelCap} pos={thing.PositionHeld} damage={damageAmount}");
                }
            }

            foreach (IntVec3 cell in cells)
            {
                FleckMaker.ThrowDustPuff(cell.ToVector3Shifted(), map, 1.2f);
                List<Thing> things = cell.GetThingList(map);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing thing = things[i];
                    if (!CanDamage(caster, thing) || !damagedTargets.Add(thing))
                    {
                        continue;
                    }

                    thing.TakeDamage(new DamageInfo(damageDef, damageAmount, armorPenetration, -1f, caster));
                    areaHits++;
                    LogUtil.Message($"[ExterminationSlash.Damage] area-hit target={thing.LabelCap} cell={cell} damage={damageAmount}");
                }
            }

            LogUtil.Message($"[ExterminationSlash.Damage] applied caster={caster.LabelShortCap} snapshotHits={snapshotHits} areaHits={areaHits} total={damagedTargets.Count}");
        }

        internal static bool CanDamage(Pawn caster, Thing thing)
        {
            if (thing == null || thing == caster || thing.Destroyed)
            {
                return false;
            }

            if (thing is Pawn pawn)
            {
                if (pawn.Faction != null && caster.Faction != null && pawn.Faction == caster.Faction)
                {
                    return false;
                }

                return true;
            }

            if (!thing.def.useHitPoints)
            {
                return false;
            }

            if (thing.Faction != null && caster.Faction != null)
            {
                return thing.Faction != caster.Faction;
            }

            return thing.def.category == ThingCategory.Building;
        }

        internal static Rot4 ResolveFacing(IntVec3 delta, Rot4 fallback)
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

        internal static List<Thing> CollectDamageTargets(Pawn caster, IEnumerable<IntVec3> cells)
        {
            List<Thing> targets = new List<Thing>();
            HashSet<Thing> uniqueTargets = new HashSet<Thing>();
            Map map = caster?.MapHeld;
            if (map == null)
            {
                LogUtil.Message("[ExterminationSlash.Damage] collect abort map=null");
                return targets;
            }

            foreach (IntVec3 cell in cells)
            {
                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (!CanDamage(caster, thing) || !uniqueTargets.Add(thing))
                    {
                        continue;
                    }

                    targets.Add(thing);
                    LogUtil.Message($"[ExterminationSlash.Damage] collect target={thing.LabelCap} pos={thing.PositionHeld} cell={cell}");
                }
            }

            LogUtil.Message($"[ExterminationSlash.Damage] collect done caster={caster?.LabelShortCap ?? "null"} targets={targets.Count}");
            return targets;
        }

        private List<Thing> CollectDamageTargets(List<IntVec3> cells)
        {
            return CollectDamageTargets(Caster, cells);
        }
    }
}
