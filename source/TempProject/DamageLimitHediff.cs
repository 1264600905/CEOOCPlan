using System;
using System.Collections.Generic;
using Verse;

namespace CEOOCPlan
{
    public class DamageLimitHediff : HediffWithComps
    {
        public float DamageLimit => Severity > 0f ? Severity : float.MaxValue;

        public bool ShouldApplyDamageLimit(DamageInfo dinfo)
        {
            return pawn != null
                && DamageLimit < float.MaxValue
                && !float.IsNaN(dinfo.Amount)
                && !float.IsInfinity(dinfo.Amount)
                && dinfo.Amount > DamageLimit;
        }

        public override void Notify_PawnPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.Notify_PawnPostApplyDamage(dinfo, totalDamageDealt);
            if (pawn?.health?.hediffSet == null || totalDamageDealt <= DamageLimit)
            {
                return;
            }

            float excessDamage = totalDamageDealt - DamageLimit;
            if (excessDamage <= 0f)
            {
                return;
            }

            HealExcessDamage(excessDamage);
        }

        private void HealExcessDamage(float excessDamage)
        {
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0 && excessDamage > 0f; i--)
            {
                Hediff_Injury injury = hediffs[i] as Hediff_Injury;
                if (injury == null || injury.IsPermanent())
                {
                    continue;
                }

                float healAmount = Math.Min(injury.Severity, excessDamage);
                injury.Heal(healAmount);
                excessDamage -= healAmount;
            }
        }
    }
}
