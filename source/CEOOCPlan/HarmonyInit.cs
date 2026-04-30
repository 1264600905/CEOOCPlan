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
            harmony.Patch(AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.RenderPawnAt), new[] { typeof(Vector3), typeof(Rot4?), typeof(bool) }), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPrefix)));
            harmony.Patch(AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.RenderPawnAt), new[] { typeof(Vector3), typeof(Rot4?), typeof(bool) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPostfix)));
            harmony.Patch(AccessTools.Method(typeof(BodyPartDef), nameof(BodyPartDef.GetMaxHealth), new[] { typeof(Pawn) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(BodyPartDefGetMaxHealthPostfix)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.LethalDamageThreshold)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnHealthTrackerLethalDamageThresholdPostfix)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Pawn), nameof(Pawn.BodySize)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnBodySizePostfix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn_GeneTracker), "Notify_GenesChanged", new[] { typeof(GeneDef) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnGeneTrackerNotifyGenesChangedPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Pawn), nameof(Pawn.ExposeData)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnExposeDataPostfix)));
            harmony.Patch(AccessTools.Method(typeof(Thing), nameof(Thing.SpecialDisplayStats)), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(ThingSpecialDisplayStatsPostfix)));
        }

        public static void PawnPreApplyDamagePrefix(Pawn __instance, ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = false;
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

        public static void PawnRendererRenderPawnAtPrefix(PawnRenderer __instance, Vector3 drawLoc)
        {
            Pawn pawn = (Pawn)PawnRendererPawnField.GetValue(__instance);
            LeapBoostEffectUtility.DrawUnderPawn(pawn, drawLoc);
        }

        public static void PawnSpawnSetupPostfix(Pawn __instance)
        {
            HarHeadOverrideUtility.TryLockPresidentHead(__instance);
        }

        public static void PawnRendererRenderPawnAtPostfix(PawnRenderer __instance)
        {
            Pawn pawn = (Pawn)PawnRendererPawnField.GetValue(__instance);
            ReflectShieldUtility.DrawShieldBubble(pawn);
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
    }
}
