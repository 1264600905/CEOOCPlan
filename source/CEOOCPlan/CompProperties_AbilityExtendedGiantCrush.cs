using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompProperties_AbilityExtendedGiantCrush : CompProperties_AbilityEffect
    {
        public int stunTicks = 90;
        public float approachRange = 30f;
        public float carryRange = 30f;
        public float explosionRadius = 2.9f;
        public float approachDamageMultiplier = 2.2f;
        public float carryDamageMultiplier = 4.5f;
        public float armorPenetration = 0.8f;
        public DamageDef damageDef;

        public CompProperties_AbilityExtendedGiantCrush()
        {
            compClass = typeof(CompAbilityEffect_ExtendedGiantCrush);
        }
    }
}
