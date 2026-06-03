using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        private static readonly FieldInfo PawnRendererPawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");
        private static readonly MethodInfo DrawShadowInternalMethod = AccessTools.Method(typeof(PawnRenderer), "DrawShadowInternal");

        static HarmonyInit()
        {
            Harmony harmony = new Harmony("trigger.ceoocplan");
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.SpawnSetup)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnSpawnSetupPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.PreApplyDamage)), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnPreApplyDamagePrefix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelChanged)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnApparelTrackerNotifyApparelChangedPostfix)));
            harmony.Patch(AccessTools.Method(typeof(QualityUtility), nameof(QualityUtility.GenerateQualityCreatedByPawn), new[] { typeof(Pawn), typeof(SkillDef), typeof(bool) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(QualityUtilityGenerateQualityCreatedByPawnPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Projectile), "CheckForFreeInterceptBetween"), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(ProjectileCheckForFreeInterceptBetweenPrefix)));
            harmony.Patch(AccessTools.Method(typeof(Projectile), "ImpactSomething"), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(ProjectileImpactSomethingPrefix)));
            harmony.Patch(AccessTools.Method(typeof(Verb_ShootBeam), "ApplyDamage", new[] { typeof(Thing), typeof(IntVec3), typeof(float) }), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(VerbShootBeamApplyDamagePrefix)));
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(typeof(PawnRenderer)))
            {
                if (method.Name != nameof(PawnRenderer.RenderPawnAt))
                {
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 3)
                {
                    harmony.Patch(method,
                        prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPrefixWithRot)),
                        postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPostfixCommon)));
                }
                else if (parameters.Length == 2)
                {
                    harmony.Patch(method,
                        prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPrefixSimple)),
                        postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPostfixWithDrawLoc)));
                }
            }
            harmony.Patch(AccessTools.Method(typeof(BodyPartDef), nameof(BodyPartDef.GetMaxHealth), new[] { typeof(Pawn) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(BodyPartDefGetMaxHealthPostfix)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.LethalDamageThreshold)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnHealthTrackerLethalDamageThresholdPostfix)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Pawn), nameof(Pawn.BodySize)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnBodySizePostfix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn_GeneTracker), "Notify_GenesChanged", new[] { typeof(GeneDef) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnGeneTrackerNotifyGenesChangedPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.ExposeData)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnExposeDataPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Thing), nameof(Thing.SpecialDisplayStats)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(ThingSpecialDisplayStatsPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnGetGizmosPostfix)));
        }

        public static void PawnPreApplyDamagePrefix(Pawn __instance, ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = false;
            if (__instance?.health?.hediffSet?.HasHediff(DefDatabase<HediffDef>.GetNamedSilentFail("CEO_AstonishingDeathEndInvulnerable")) == true)
            {
                absorbed = true;
                return;
            }

            PresidentPowerArmorUtility.EnsureDamageLimitHediff(__instance);
        }

        public static void PawnApparelTrackerNotifyApparelChangedPostfix(Pawn_ApparelTracker __instance)
        {
            PresidentPowerArmorUtility.RefreshDamageLimitHediff(__instance?.pawn);
        }

        public static void QualityUtilityGenerateQualityCreatedByPawnPostfix(Pawn pawn, ref QualityCategory __result)
        {
            ProductionQualityOffsetUtility.ApplyBackstoryQualityOffset(pawn, ref __result);
        }

        public static bool ProjectileCheckForFreeInterceptBetweenPrefix(Projectile __instance, Vector3 lastExactPos, Vector3 newExactPos, ref bool __result)
        {
            if (ReflectShieldUtility.TryInterceptProjectile(__instance, lastExactPos, newExactPos, out bool intercepted) && intercepted)
            {
                __result = true;
                return false;
            }

            return true;
        }

        public static bool ProjectileImpactSomethingPrefix(Projectile __instance)
        {
            return !ReflectShieldUtility.TryInterceptProjectile(__instance);
        }

        public static bool VerbShootBeamApplyDamagePrefix(Verb_ShootBeam __instance, Thing thing)
        {
            return !(thing is Pawn pawn && ReflectShieldUtility.TryInterceptBeam(pawn, __instance.caster));
        }

        public static bool PawnRendererRenderPawnAtPrefixWithRot(PawnRenderer __instance, Vector3 drawLoc, Rot4? rotOverride, bool neverAimWeapon)
        {
            Pawn pawn = (Pawn)PawnRendererPawnField.GetValue(__instance);
            if (pawn == null)
            {
                return true;
            }

            if (!CEOPawnPoseController.TryGetPose(pawn, out CEOPawnPoseController.Pose pose))
            {
                LeapBoostEffectUtility.DrawUnderPawn(pawn, drawLoc);
                return true;
            }

            Vector3 adjustedDrawLoc = CEOPawnPoseController.ApplyPose(drawLoc, pose);
            LogUtil.Message("PawnPoseRender", $"{pawn.LabelShortCap} angle={pose.bodyAngle:F1} alt={pose.altitudeOffset:F2} draw=({adjustedDrawLoc.x:F2},{adjustedDrawLoc.y:F2},{adjustedDrawLoc.z:F2})");
            LeapBoostEffectUtility.DrawUnderPawn(pawn, adjustedDrawLoc);
            return RenderPawnWithPose(__instance, pawn, drawLoc, adjustedDrawLoc, rotOverride, neverAimWeapon, pose);
        }

        public static bool PawnRendererRenderPawnAtPrefixSimple(PawnRenderer __instance, Vector3 drawLoc, bool neverAimWeapon)
        {
            return PawnRendererRenderPawnAtPrefixWithRot(__instance, drawLoc, null, neverAimWeapon);
        }

        public static void PawnSpawnSetupPostfix(Pawn __instance)
        {
            HarHeadOverrideUtility.TryLockPresidentHead(__instance);
            PresidentExtendedAbilityUtility.EnsureExtendedState(__instance);
        }

        public static void PawnRendererRenderPawnAtPostfixCommon(PawnRenderer __instance)
        {
            Pawn pawn = (Pawn)PawnRendererPawnField.GetValue(__instance);
            ReflectShieldUtility.DrawShieldBubble(pawn);
        }

        public static void PawnRendererRenderPawnAtPostfixWithDrawLoc(PawnRenderer __instance, Vector3 drawLoc, bool neverAimWeapon)
        {
            PawnRendererRenderPawnAtPostfixCommon(__instance);
        }

        private static bool RenderPawnWithPose(PawnRenderer renderer, Pawn pawn, Vector3 baseDrawLoc, Vector3 adjustedDrawLoc, Rot4? rotOverride, bool neverAimWeapon, CEOPawnPoseController.Pose pose)
        {
            if (renderer == null || pawn == null)
            {
                return true;
            }

            try
            {
                if (!CEOPawnPoseRenderer.DrawPawn(pawn, adjustedDrawLoc, rotOverride, neverAimWeapon, pose.bodyAngle))
                {
                    return true;
                }

                if (pawn.GetPosture() == PawnPosture.Standing && !pose.suppressShadow)
                {
                    Vector3 shadowDrawLoc = baseDrawLoc + new Vector3(pose.horizontalOffset.x, 0f, pose.horizontalOffset.z);
                    DrawShadowInternalMethod?.Invoke(renderer, new object[] { shadowDrawLoc });
                }

                if (pawn.Spawned && !pawn.Dead)
                {
                    pawn.stances?.StanceTrackerDraw();
                    pawn.pather?.PatherDraw();
                    pawn.roping?.RopingDraw();
                }

                return false;
            }
            catch (System.Exception ex)
            {
                Log.ErrorOnce("CEOOCPlan custom pawn pose render failed: " + ex, 884172331);
                return true;
            }
        }

        public static void BodyPartDefGetMaxHealthPostfix(Pawn pawn, ref float __result)
        {
            if (__result <= 0f)
            {
                return;
            }

            float factor = PresidentGeneFactorCache.GetBodyPartMaxHealthFactor(pawn);
            if (factor == 1f)
            {
                return;
            }

            __result = Mathf.Max(1f, Mathf.Floor(__result * factor));
        }

        public static void PawnHealthTrackerLethalDamageThresholdPostfix(Pawn_HealthTracker __instance, ref float __result)
        {
            if (__result <= 0f)
            {
                return;
            }

            Pawn pawn = (Pawn)AccessTools.Field(typeof(Pawn_HealthTracker), "pawn").GetValue(__instance);
            float factor = PresidentGeneFactorCache.GetBodyPartMaxHealthFactor(pawn);
            if (factor == 1f)
            {
                return;
            }

            __result *= factor;
        }

        public static void PawnBodySizePostfix(Pawn __instance, ref float __result)
        {
            if (__result <= 0f)
            {
                return;
            }

            float factor = PresidentGeneFactorCache.GetBodySizeFactor(__instance);
            if (factor == 1f)
            {
                return;
            }

            __result *= factor;
        }

        public static void PawnGeneTrackerNotifyGenesChangedPostfix(Pawn_GeneTracker __instance)
        {
            Pawn pawn = (Pawn)AccessTools.Field(typeof(Pawn_GeneTracker), "pawn").GetValue(__instance);
            PresidentGeneFactorCache.NotifyGenesChanged(pawn);
            HarHeadOverrideUtility.TryLockPresidentHead(pawn);
        }

        public static void PawnExposeDataPostfix(Pawn __instance)
        {
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                HarHeadOverrideUtility.TryLockPresidentHead(__instance);
                PresidentExtendedAbilityUtility.EnsureExtendedState(__instance);
            }
        }

        public static void ThingSpecialDisplayStatsPostfix(Thing __instance, ref IEnumerable<StatDrawEntry> __result)
        {
            if (!(__instance is Pawn pawn))
            {
                return;
            }

            List<StatDrawEntry> stats = __result == null ? new List<StatDrawEntry>() : new List<StatDrawEntry>(__result);
            InfoCardGeneStatUtility.AddPresidentGeneStats(pawn, stats);
            __result = stats;
        }

        public static void PawnGetGizmosPostfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
        {
            if (!PresidentExtendedAbilityUtility.ShouldUseExtendedAbilities(__instance))
            {
                return;
            }

            if (Find.Selector.SingleSelectedThing != __instance)
            {
                return;
            }

            List<Gizmo> gizmos = __result == null ? new List<Gizmo>() : new List<Gizmo>(__result);
            gizmos.Insert(0, new Gizmo_PresidentEnergy(__instance));
            __result = gizmos;
        }
    }
}
