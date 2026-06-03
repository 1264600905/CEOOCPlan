using RimWorld;

namespace CEOOCPlan
{
    public class CompAbilityEffect_PresidentEnergyCost : CompAbilityEffect
    {
        public override string ExtraTooltipPart()
        {
            CompAbilityCost_Energy energyCost = parent?.CompOfType<CompAbilityCost_Energy>();
            return energyCost?.ExtraTooltipPart();
        }
    }
}
