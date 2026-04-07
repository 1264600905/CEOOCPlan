using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public static class PresidentPowerArmorUtility
    {
        private const string PowerArmorDefName = "CEO_PresidentCommanderArmor";
        private const string DamageLimitHediffDefName = "CEO_PresidentPowerArmorDamageLimit";
        private const float DamageLimit = 30f;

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
            bool hasPowerArmorEquipped = HasPowerArmorEquipped(pawn);
            Log.Message($"[CEOOCPlan][DamageLimit] RefreshHediff pawn={pawn.LabelShortCap} hasArmor={hasPowerArmorEquipped} existing={(existing != null)}");
            if (hasPowerArmorEquipped)
            {
                if (existing == null)
                {
                    existing = HediffMaker.MakeHediff(hediffDef, pawn);
                    pawn.health.AddHediff(existing);
                    Log.Message($"[CEOOCPlan][DamageLimit] Added damage limit hediff to {pawn.LabelShortCap}");
                }

                existing.Severity = DamageLimit;
                Log.Message($"[CEOOCPlan][DamageLimit] Set severity to {DamageLimit:F1} for {pawn.LabelShortCap}");
            }
            else if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
                Log.Message($"[CEOOCPlan][DamageLimit] Removed damage limit hediff from {pawn.LabelShortCap}");
            }
        }

        public static void EnsureDamageLimitHediff(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null)
            {
                return;
            }

            Log.Message($"[CEOOCPlan][DamageLimit] PreApplyDamage ensure pawn={pawn.LabelShortCap}");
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
