using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            Harmony harmony = new Harmony("TempProject.CEOOCPlan");
            harmony.Patch(AccessTools.Method(typeof(Projectile), "ImpactSomething"), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(ProjectileImpactSomethingPrefix)));
            harmony.Patch(AccessTools.Method(typeof(Verb_ShootBeam), "ApplyDamage", new[] { typeof(Thing), typeof(IntVec3), typeof(float) }), prefix: new HarmonyMethod(typeof(HarmonyInit), nameof(VerbShootBeamApplyDamagePrefix)));
            harmony.Patch(AccessTools.Method(typeof(PawnRenderer), nameof(PawnRenderer.RenderPawnAt), new[] { typeof(Vector3), typeof(Rot4?), typeof(bool) }), postfix: new HarmonyMethod(typeof(HarmonyInit), nameof(PawnRendererRenderPawnAtPostfix)));
        }

        public static bool ProjectileImpactSomethingPrefix(Projectile __instance)
        {
            return !ReflectShieldUtility.TryInterceptProjectile(__instance);
        }

        public static bool VerbShootBeamApplyDamagePrefix(Verb_ShootBeam __instance, Thing thing)
        {
            return !(thing is Pawn pawn && ReflectShieldUtility.TryInterceptBeam(pawn, __instance.caster));
        }

        public static void PawnRendererRenderPawnAtPostfix(PawnRenderer __instance)
        {
            Pawn pawn = (Pawn)AccessTools.Field(typeof(PawnRenderer), "pawn").GetValue(__instance);
            ReflectShieldUtility.DrawShieldBubble(pawn);
        }
    }
}
