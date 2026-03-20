using RimWorld;
using Verse;

namespace TempProject
{
    public class CompProperties_AbilityGodTerminate : CompProperties_AbilityEffect
    {
        public float jumpRange = 12.9f;
        public float explosionRadius = 1.5f;
        public int explosionDamage = 40;
        public int knockbackDistance = 1;
        public DamageDef explosionDamageDef;

        public CompProperties_AbilityGodTerminate()
        {
            compClass = typeof(CompAbilityEffect_GodTerminate);
        }
    }
}
