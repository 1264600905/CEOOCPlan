using System;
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
    }
}
