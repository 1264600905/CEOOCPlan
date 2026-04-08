using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CompAbilityEffect_LeapBoost : CompAbilityEffect
    {
        private new CompProperties_AbilityLeapBoost Props => (CompProperties_AbilityLeapBoost)props;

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
            }
            else
            {
                existing.Severity = 1f;
                HediffComp_Disappears comp = existing.TryGetComp<HediffComp_Disappears>();
                comp?.CompPostPostAdd(null);
            }

            if (caster.MapHeld != null)
            {
                if (!string.IsNullOrEmpty(Props.castMoteDefName))
                {
                    CEOEffectUtility.SpawnAttachedMote(Props.castMoteDefName, caster, Vector3.zero, 1f);
                }

                DefDatabase<SoundDef>.GetNamedSilentFail("PsychicShockLanceCast")?.PlayOneShot(new TargetInfo(caster.PositionHeld, caster.MapHeld));

                for (int i = 0; i < Props.puffCount; i++)
                {
                    Vector3 pos = caster.DrawPos + Gen.RandomHorizontalVector(0.8f);
                    FleckMaker.ThrowDustPuff(pos, caster.MapHeld, 1.2f);
                }
            }

            base.Apply(target, dest);
        }
    }
}
