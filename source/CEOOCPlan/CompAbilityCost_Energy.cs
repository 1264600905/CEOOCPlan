using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompAbilityCost_Energy : AbilityComp
    {
        public CompProperties_AbilityEnergyCost Props => (CompProperties_AbilityEnergyCost)props;

        public override bool GizmoDisabled(out string reason)
        {
            reason = null;
            Pawn pawn = parent?.pawn;
            if (pawn == null || !PresidentExtendedAbilityUtility.ShouldUseExtendedAbilities(pawn))
            {
                return false;
            }

            int current = PresidentExtendedAbilityUtility.CurrentEnergy(pawn);
            if (current >= Props.energyCost)
            {
                return false;
            }

            reason = "CEO_NotEnoughEnergy".Translate(current, Props.energyCost);
            return true;
        }

        public string ExtraTooltipPart()
        {
            return "CEO_AbilityEnergyCost".Translate(Props.energyCost);
        }

        public bool Consume()
        {
            return PresidentExtendedAbilityUtility.TryConsumeEnergy(parent?.pawn, Props.energyCost);
        }
    }
}
