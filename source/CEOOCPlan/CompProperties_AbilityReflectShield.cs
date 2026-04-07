using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompProperties_AbilityReflectShield : CompProperties_AbilityEffect
    {
        public HediffDef hediffDef;
        public float startupFlashScale = 2.4f;

        public CompProperties_AbilityReflectShield()
        {
            compClass = typeof(CompAbilityEffect_ReflectShield);
        }
    }
}
