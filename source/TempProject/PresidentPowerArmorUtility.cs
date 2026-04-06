using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public static class PresidentPowerArmorUtility
    {
        private const string PowerArmorDefName = "CEO_PresidentCommanderArmor";
        private const string DamageLimitHediffDefName = "CEO_PresidentPowerArmorDamageLimit";
        private const float DamageLimit = 6f;

        public static void RefreshDamageLimitHediff(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null)
            {
                return;
            }

            HediffDef hediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(DamageLimitHediffDefName);
            if (hediffDef == null)
            {
                return;
            }

            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
            if (HasPowerArmorEquipped(pawn))
            {
                if (existing == null)
                {
                    existing = HediffMaker.MakeHediff(hediffDef, pawn);
                    pawn.health.AddHediff(existing);
                }

                existing.Severity = DamageLimit;
            }
            else if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
        }

        public static bool TryApplyDamageLimit(Pawn pawn, ref DamageInfo dinfo)
        {
            if (pawn?.health?.hediffSet == null)
            {
                return false;
            }

            RefreshDamageLimitHediff(pawn);
            HediffDef hediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(DamageLimitHediffDefName);
            DamageLimitHediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef) as DamageLimitHediff;
            if (hediff == null || !hediff.ShouldApplyDamageLimit(dinfo))
            {
                return false;
            }

            dinfo.SetAmount(hediff.DamageLimit);
            return true;
        }

        private static bool HasPowerArmorEquipped(Pawn pawn)
        {
            if (pawn?.apparel?.WornApparel == null)
            {
                return false;
            }

            for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
            {
                if (pawn.apparel.WornApparel[i].def?.defName == PowerArmorDefName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
