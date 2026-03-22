using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TempProject
{
    public class Verb_CastAbilityGodTerminateJump : Verb_CastAbilityJump
    {
        public override ThingDef JumpFlyerDef => DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GodTerminateFlyer") ?? ThingDefOf.PawnFlyer;

        public override void OrderForceTarget(LocalTargetInfo target)
        {
            ability.QueueCastingJob(target, null);
        }

        public override void DrawHighlight(LocalTargetInfo target)
        {
            if (target.IsValid && JumpUtility.ValidJumpTarget(CasterPawn, caster.Map, target.Cell))
            {
                GenDraw.DrawTargetHighlightWithLayer(target.CenterVector3, AltitudeLayer.MetaOverlays);
            }

            GenDraw.DrawRadiusRing(caster.Position, EffectiveRange, Color.white, c => GenSight.LineOfSight(caster.Position, c, caster.Map) && JumpUtility.ValidJumpTarget(caster, caster.Map, c));

            if (target.IsValid)
            {
                ability.DrawEffectPreviews(target);
            }
        }
    }
}
