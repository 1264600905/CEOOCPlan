using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompProperties_AbilityLeapBoost : CompProperties_AbilityEffect
    {
        public HediffDef hediffDef;
        public int puffCount = 6;

        public CompProperties_AbilityLeapBoost()
        {
            compClass = typeof(CompAbilityEffect_LeapBoost);
        }
    }
}
