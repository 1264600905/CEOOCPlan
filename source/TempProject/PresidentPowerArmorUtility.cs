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

        public static void EnsureDamageLimitHediff(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null)
            {
                return;
            }

            RefreshDamageLimitHediff(pawn);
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
