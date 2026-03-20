using RimWorld;
using Verse;

namespace TempProject
{
    public class CompAbilityEffect_ReflectShield : CompAbilityEffect
    {
        private new CompProperties_AbilityReflectShield Props => (CompProperties_AbilityReflectShield)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            if (caster?.health == null || Props.hediffDef == null)
            {
                base.Apply(target, dest);
                return;
            }

            Hediff existing = caster.health.hediffSet.GetFirstHediffOfDef(Props.hediffDef);
            if (existing == null)
            {
                Hediff hediff = HediffMaker.MakeHediff(Props.hediffDef, caster);
                caster.health.AddHediff(hediff);
                existing = hediff;
            }
            else
            {
                existing.Severity = 1f;
                HediffComp_Disappears comp = existing.TryGetComp<HediffComp_Disappears>();
                comp?.CompPostPostAdd(null);
            }

            HediffComp_ReflectShield shieldComp = existing.TryGetComp<HediffComp_ReflectShield>();
            shieldComp?.NotifyActivated();
            if (caster.MapHeld != null)
            {
                FleckMaker.AttachedOverlay(caster, FleckDefOf.PsycastSkipFlashEntry, Verse.Vector3Utility.HorizontalVectorFromAngle(Rand.Range(0f, 360f)) * 0.25f, Props.startupFlashScale);
                FleckMaker.ThrowDustPuff(caster.DrawPos, caster.MapHeld, 1.8f);
            }

            base.Apply(target, dest);
        }
    }
}
