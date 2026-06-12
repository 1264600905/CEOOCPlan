using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    [StaticConstructorOnStartup]
    public static class ReflectShieldUtility
    {
        private static readonly AccessTools.FieldRef<Projectile, Thing> ProjectileEquipmentRef = AccessTools.FieldRefAccess<Projectile, Thing>("equipment");
        private static readonly AccessTools.FieldRef<Projectile, ThingDef> ProjectileEquipmentDefRef = AccessTools.FieldRefAccess<Projectile, ThingDef>("equipmentDef");
        private static readonly AccessTools.FieldRef<Projectile, QualityCategory> ProjectileEquipmentQualityRef = AccessTools.FieldRefAccess<Projectile, QualityCategory>("equipmentQuality");
        private static readonly Material[] ShieldMats =
        {
            MaterialPool.MatFrom("CEO/Effects/ReflectShield/PrototypeShieldA", ShaderDatabase.Transparent),
            MaterialPool.MatFrom("CEO/Effects/ReflectShield/PrototypeShieldB", ShaderDatabase.Transparent),
            MaterialPool.MatFrom("CEO/Effects/ReflectShield/PrototypeShieldC", ShaderDatabase.Transparent),
            MaterialPool.MatFrom("CEO/Effects/ReflectShield/PrototypeShieldD", ShaderDatabase.Transparent)
        };
        private static readonly Material ForceFieldMat = MaterialPool.MatFrom("CEO/Effects/ReflectShield/ForceField", ShaderDatabase.Transparent);

        public static bool TryInterceptProjectile(Projectile projectile, Vector3 lastExactPos, Vector3 newExactPos, out bool intercepted)
        {
            intercepted = false;
            if (projectile?.Map == null)
            {
                return false;
            }

            Pawn pawn = FindShieldPawn(projectile, lastExactPos, newExactPos);
            if (pawn == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield))
            {
                return false;
            }

            intercepted = true;
            LogUtil.Message($"[ReflectShield] intercept projectile={projectile.def.defName} launcher={projectile.Launcher?.LabelCap ?? "null"} pawn={pawn.LabelShortCap} last={lastExactPos} new={newExactPos}");
            Vector3 source = projectile.Launcher?.DrawPos ?? lastExactPos;
            shield.NotifyAbsorbed(source, projectile.DamageAmount);
            TryReflectHostileProjectile(projectile, pawn, shield);
            projectile.Destroy();
            return true;
        }

        public static bool TryInterceptProjectile(Projectile projectile)
        {
            Pawn pawn = FindShieldPawn(projectile, projectile.ExactPosition, projectile.ExactPosition);
            if (pawn == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield))
            {
                return false;
            }

            Vector3 source = projectile.Launcher?.DrawPos ?? projectile.ExactPosition - projectile.ExactRotation * Vector3.forward;
            shield.NotifyAbsorbed(source, projectile.DamageAmount);
            TryReflectHostileProjectile(projectile, pawn, shield);
            projectile.Destroy();
            return true;
        }

        public static bool TryInterceptBeam(Pawn pawn, Thing source)
        {
            if (pawn == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield))
            {
                return false;
            }

            shield.NotifyAbsorbed(source?.DrawPos ?? pawn.DrawPos + Vector3.back, 0f);
            return true;
        }

        public static void DrawShieldBubble(Pawn pawn)
        {
            if (pawn == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield) || !shield.ShouldDraw)
            {
                return;
            }

            Vector3 s = new Vector3(shield.BubbleSize, 1f, shield.BubbleSize);
            Matrix4x4 matrix = default;
            matrix.SetTRS(shield.DrawPos, Quaternion.identity, s);
            Material shieldMat = ShieldMats[(Find.TickManager.TicksGame / 8) % ShieldMats.Length];
            Graphics.DrawMesh(MeshPool.plane10, matrix, shieldMat, 0);

            if (shield.HasRecentImpact)
            {
                Vector3 flashScale = new Vector3(shield.BubbleSize * 1.04f, 1f, shield.BubbleSize * 1.04f);
                Matrix4x4 flashMatrix = default;
                flashMatrix.SetTRS(shield.DrawPos, Quaternion.identity, flashScale);
                Graphics.DrawMesh(MeshPool.plane10, flashMatrix, FadedMaterialPool.FadedVersionOf(ForceFieldMat, 0.92f), 0);
            }
        }

        public static bool TryGetShield(Pawn pawn, out HediffComp_ReflectShield shield)
        {
            shield = null;
            if (pawn?.health?.hediffSet == null)
            {
                return false;
            }

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                HediffComp_ReflectShield comp = hediffs[i].TryGetComp<HediffComp_ReflectShield>();
                if (comp != null)
                {
                    shield = comp;
                    return true;
                }
            }

            return false;
        }

        private static Pawn FindShieldPawn(Projectile projectile, Vector3 lastExactPos, Vector3 newExactPos)
        {
            if (projectile?.Map == null || !projectile.Spawned)
            {
                return null;
            }

            if (projectile.def.projectile.alwaysFreeIntercept || lastExactPos == newExactPos)
            {
                return null;
            }

            if (projectile.usedTarget.HasThing && projectile.usedTarget.Thing is Pawn targetPawn && IntersectsShield(targetPawn, lastExactPos, newExactPos))
            {
                return targetPawn;
            }

            IReadOnlyList<Pawn> pawns = projectile.Map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (IntersectsShield(pawn, lastExactPos, newExactPos))
                {
                    return pawn;
                }
            }

            return null;
        }

        private static void TryReflectHostileProjectile(Projectile projectile, Pawn shieldPawn, HediffComp_ReflectShield shield)
        {
            Thing launcher = projectile.Launcher;
            if (launcher == null || !launcher.HostileTo(shieldPawn))
            {
                LogUtil.Message($"[ReflectShield] absorb friendly projectile={projectile.def.defName} launcher={launcher?.LabelCap ?? "null"} pawn={shieldPawn.LabelShortCap}");
                return;
            }

            TryReflectProjectile(projectile, shieldPawn, shield);
        }

        private static void TryReflectProjectile(Projectile projectile, Pawn shieldPawn, HediffComp_ReflectShield shield)
        {
            Thing targetThing;
            IntVec3 targetCell;
            if (!TryGetReflectionTarget(projectile, shieldPawn, shield, out targetThing, out targetCell))
            {
                LogUtil.Message($"[ReflectShield] reflect aborted projectile={projectile.def.defName} pawn={shieldPawn.LabelShortCap}");
                return;
            }

            Vector3 reflectOrigin = projectile.ExactPosition;
            Projectile reflected = (Projectile)GenSpawn.Spawn(projectile.def, reflectOrigin.ToIntVec3(), shieldPawn.Map);
            reflected.damageDefOverride = projectile.damageDefOverride;
            reflected.stoppingPower = projectile.stoppingPower;
            reflected.extraDamages = new List<ExtraDamage>(projectile.extraDamages);

            Thing equipment = ProjectileEquipmentRef(projectile);
            LocalTargetInfo usedTarget = targetThing != null ? new LocalTargetInfo(targetThing) : new LocalTargetInfo(targetCell);
            reflected.Launch(shieldPawn, reflectOrigin, usedTarget, usedTarget, ProjectileHitFlags.All, preventFriendlyFire: false, equipment: equipment);
            ProjectileEquipmentDefRef(reflected) = ProjectileEquipmentDefRef(projectile);
            ProjectileEquipmentQualityRef(reflected) = ProjectileEquipmentQualityRef(projectile);
            LogUtil.Message($"[ReflectShield] reflected projectile={projectile.def.defName} pawn={shieldPawn.LabelShortCap} origin={reflectOrigin} targetThing={targetThing?.LabelCap ?? "null"} targetCell={targetCell}");
        }

        private static bool TryGetReflectionTarget(Projectile projectile, Pawn shieldPawn, HediffComp_ReflectShield shield, out Thing targetThing, out IntVec3 targetCell)
        {
            targetThing = null;
            Thing launcher = projectile.Launcher;
            if (launcher != null && !launcher.Destroyed && launcher.Map == shieldPawn.Map && launcher != shieldPawn)
            {
                IntVec3 sourceCell = launcher.PositionHeld;
                if (sourceCell.IsValid && sourceCell.InBounds(shieldPawn.Map))
                {
                    targetThing = launcher;
                    targetCell = sourceCell;
                    return true;
                }
            }

            Vector3 reverse = -(projectile.ExactRotation * Vector3.forward) + Gen.RandomHorizontalVector(1f) * shield.Props.reflectionScatterFactor;
            if (reverse.sqrMagnitude < 0.001f)
            {
                reverse = -shield.ImpactAngleVect;
            }

            Vector3 fallback = projectile.ExactPosition + reverse.normalized * shield.Props.reflectionFallbackDistance;
            fallback += Gen.RandomHorizontalVector(shield.Props.reflectionFallbackMissRadius);
            targetCell = fallback.ToIntVec3().ClampInsideMap(shieldPawn.Map);
            return targetCell.IsValid && targetCell.InBounds(shieldPawn.Map);
        }

        private static bool IntersectsShield(Pawn pawn, Vector3 lastExactPos, Vector3 newExactPos)
        {
            if (pawn == null || pawn.Dead || pawn.MapHeld == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield) || !shield.ShouldDraw)
            {
                return false;
            }

            Vector3 center = pawn.TrueCenter();
            float radius = shield.InterceptRadius;
            Vector2 center2 = new Vector2(center.x, center.z);
            Vector2 last2 = new Vector2(lastExactPos.x, lastExactPos.z);
            Vector2 new2 = new Vector2(newExactPos.x, newExactPos.z);
            if ((center2 - last2).sqrMagnitude <= radius * radius)
            {
                return false;
            }

            return GenGeo.IntersectLineCircleOutline(center2, radius, last2, new2);
        }
    }
}
