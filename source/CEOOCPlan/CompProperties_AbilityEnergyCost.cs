using Verse;

namespace CEOOCPlan
{
    public class CompProperties_AbilityEnergyCost : AbilityCompProperties
    {
        public int energyCost;

        public CompProperties_AbilityEnergyCost()
        {
            compClass = typeof(CompAbilityCost_Energy);
        }
    }
}
