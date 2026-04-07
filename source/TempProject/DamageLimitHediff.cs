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
            Log.Message($"[CEOOCPlan][DamageLimit] PostApplyDamage pawn={pawn?.LabelShortCap ?? "null"} def={dinfo.Def?.defName ?? "null"} incoming={dinfo.Amount:F2} dealt={totalDamageDealt:F2} limit={DamageLimit:F2}");
            if (pawn?.health?.hediffSet == null || totalDamageDealt <= DamageLimit)
            {
                Log.Message($"[CEOOCPlan][DamageLimit] No correction needed pawn={pawn?.LabelShortCap ?? "null"} dealt={totalDamageDealt:F2} limit={DamageLimit:F2}");
                return;
            }

            float excessDamage = totalDamageDealt - DamageLimit;
            if (excessDamage <= 0f)
            {
                Log.Message($"[CEOOCPlan][DamageLimit] Computed excess <= 0 pawn={pawn?.LabelShortCap ?? "null"} excess={excessDamage:F2}");
                return;
            }

            Log.Message($"[CEOOCPlan][DamageLimit] Correcting excess damage pawn={pawn.LabelShortCap} excess={excessDamage:F2}");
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

                float beforeSeverity = injury.Severity;
                float healAmount = Math.Min(injury.Severity, excessDamage);
                Log.Message($"[CEOOCPlan][DamageLimit] Heal injury pawn={pawn.LabelShortCap} injury={injury.LabelBase} part={injury.Part?.Label ?? "none"} before={beforeSeverity:F2} heal={healAmount:F2} excessBefore={excessDamage:F2}");
                injury.Heal(healAmount);
                excessDamage -= healAmount;
                Log.Message($"[CEOOCPlan][DamageLimit] Heal injury result pawn={pawn.LabelShortCap} injury={injury.LabelBase} after={injury.Severity:F2} excessAfter={excessDamage:F2}");
            }

            Log.Message($"[CEOOCPlan][DamageLimit] Correction finished pawn={pawn.LabelShortCap} remainingExcess={excessDamage:F2}");
        }
    }
}
