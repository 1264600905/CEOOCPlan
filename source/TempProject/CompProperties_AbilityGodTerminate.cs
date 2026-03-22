using RimWorld;
using Verse;

namespace TempProject
{
    public class CompProperties_AbilityGodTerminate : CompProperties_AbilityEffect
    {
        public float jumpRange = 12.9f;
        public float explosionRadius = 2.5f;
        public float absorbRadius = 7.5f;
        public float damageMultiplier = 2.4f;
        public float armorPenetrationMultiplier = 1f;
        public int explosionDelayTicks = 10;
        public int stunTicks = 300;
        public int launchDistance = 8;
        public DamageDef damageDef;

        public CompProperties_AbilityGodTerminate()
        {
            compClass = typeof(CompAbilityEffect_GodTerminate);
        }
    }
}
