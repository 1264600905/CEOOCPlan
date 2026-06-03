using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompProperties_AbilityAstonishingDeathEnd : CompProperties_AbilityEffect
    {
        public int hitCount = 12;
        public int hitIntervalTicks = 8;
        public float hitRadius = 1.6f;
        public float explosionRadius = 1.9f;
        public float shockwaveRadius = 1.5f;
        public float damageMultiplier = 3.8f;
        public float armorPenetration = 1f;
        public int stunTicks = 600;
        public int invulnerableExtraTicks = 15;
        public DamageDef damageDef;

        public CompProperties_AbilityAstonishingDeathEnd()
        {
            compClass = typeof(CompAbilityEffect_AstonishingDeathEnd);
        }
    }
}
