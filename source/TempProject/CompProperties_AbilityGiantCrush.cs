using RimWorld;
using Verse;

namespace TempProject
{
    public class CompProperties_AbilityGiantCrush : CompProperties_AbilityEffect
    {
        public int stunTicks = 45;
        public float jumpRange = 7.9f;
        public float explosionRadius = 1.5f;
        public float startDamageMultiplier = 1.1f;
        public float landingDamageMultiplier = 2.2f;
        public float armorPenetrationMultiplier = 1f;
        public DamageDef damageDef;

        public CompProperties_AbilityGiantCrush()
        {
            compClass = typeof(CompAbilityEffect_GiantCrush);
        }
    }
}
