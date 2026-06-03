using RimWorld;
using Verse;
using Verse.AI;

namespace CEOOCPlan
{
    public class Verb_CastAbilityExtendedGiantCrush : Verb_CastAbility
    {
        public override void OrderForceTarget(LocalTargetInfo target)
        {
            ability.QueueCastingJob(target, null);
        }

        protected override bool TryCastShot()
        {
            return ability.Activate(currentTarget, currentDestination);
        }

        public override void DrawHighlight(LocalTargetInfo target)
        {
            GenDraw.DrawRadiusRing(caster.Position, EffectiveRange);
            if (target.IsValid)
            {
                GenDraw.DrawTargetHighlight(target);
                ability.DrawEffectPreviews(target);
            }
        }
    }
}
