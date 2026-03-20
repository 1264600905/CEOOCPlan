using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    [StaticConstructorOnStartup]
    public static class ReflectShieldUtility
    {
        private static readonly AccessTools.FieldRef<Projectile, Thing> ProjectileEquipmentRef = AccessTools.FieldRefAccess<Projectile, Thing>("equipment");
        private static readonly AccessTools.FieldRef<Projectile, ThingDef> ProjectileEquipmentDefRef = AccessTools.FieldRefAccess<Projectile, ThingDef>("equipmentDef");
        private static readonly AccessTools.FieldRef<Projectile, QualityCategory> ProjectileEquipmentQualityRef = AccessTools.FieldRefAccess<Projectile, QualityCategory>("equipmentQuality");
        private static readonly Material BubbleMat = MaterialPool.MatFrom("Other/ShieldBubble", ShaderDatabase.Transparent);

        public static bool TryInterceptProjectile(Projectile projectile)
        {
            Pawn pawn = FindShieldPawn(projectile);
            if (pawn == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield))
            {
                return false;
            }

            Vector3 source = projectile.Launcher?.DrawPos ?? projectile.ExactPosition - projectile.ExactRotation * Vector3.forward;
            shield.NotifyAbsorbed(source);
            TryReflectProjectile(projectile, pawn, shield);
            projectile.Destroy();
            return true;
        }

        public static bool TryInterceptBeam(Pawn pawn, Thing source)
        {
            if (pawn == null || !TryGetShield(pawn, out HediffComp_ReflectShield shield))
            {
                return false;
            }

            shield.NotifyAbsorbed(source?.DrawPos ?? pawn.DrawPos + Vector3.back);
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
            matrix.SetTRS(shield.DrawPos, Quaternion.AngleAxis((Find.TickManager.TicksGame * 3f) % 360f, Vector3.up), s);
            Graphics.DrawMesh(MeshPool.plane10, matrix, BubbleMat, 0);

            if (shield.HasRecentImpact)
            {
                Vector3 impactPos = shield.DrawPos + shield.ImpactAngleVect * 0.55f;
                Vector3 impactScale = new Vector3(0.75f, 1f, 1.25f);
                Matrix4x4 impactMatrix = default;
                impactMatrix.SetTRS(impactPos, Quaternion.LookRotation(shield.ImpactAngleVect, Vector3.up), impactScale);
                Graphics.DrawMesh(MeshPool.plane10, impactMatrix, FadedMaterialPool.FadedVersionOf(BubbleMat, 0.85f), 0);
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

        private static Pawn FindShieldPawn(Projectile projectile)
        {
            if (projectile?.Map == null || !projectile.Spawned)
            {
                return null;
            }

            if (projectile.usedTarget.HasThing && projectile.usedTarget.Thing is Pawn targetPawn && targetPawn.Position == projectile.Position)
            {
                return targetPawn;
            }

            List<Thing> things = projectile.Position.GetThingList(projectile.Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Pawn pawn)
                {
                    return pawn;
                }
            }

            return null;
        }

        private static void TryReflectProjectile(Projectile projectile, Pawn shieldPawn, HediffComp_ReflectShield shield)
        {
            Thing launcher = projectile.Launcher;
            if (launcher == null || launcher.Destroyed || launcher.Map != shieldPawn.Map || launcher == shieldPawn)
            {
                return;
            }

            IntVec3 targetCell = launcher.PositionHeld;
            if (!targetCell.IsValid || !targetCell.InBounds(shieldPawn.Map))
            {
                return;
            }

            Projectile reflected = (Projectile)ThingMaker.MakeThing(projectile.def);
            reflected.damageDefOverride = projectile.damageDefOverride;
            reflected.stoppingPower = projectile.stoppingPower;
            reflected.extraDamages = new List<ExtraDamage>(projectile.extraDamages);

            Thing equipment = ProjectileEquipmentRef(projectile);
            reflected.Launch(shieldPawn, shieldPawn.DrawPos, targetCell, targetCell, ProjectileHitFlags.All, preventFriendlyFire: false, equipment: equipment);
            ProjectileEquipmentDefRef(reflected) = ProjectileEquipmentDefRef(projectile);
            ProjectileEquipmentQualityRef(reflected) = ProjectileEquipmentQualityRef(projectile);
        }
    }
}
