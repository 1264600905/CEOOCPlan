using RimWorld;
using Verse;

namespace TempProject
{
    public class CompProperties_AbilityGiantCrush : CompProperties_AbilityEffect
    {
        public int stunTicks = 45;
        public float jumpRange = 7.9f;
        public float explosionRadius = 1.5f;
        public int startDamage = 20;
        public int explosionDamage = 35;
        public DamageDef explosionDamageDef;

        public CompProperties_AbilityGiantCrush()
        {
            compClass = typeof(CompAbilityEffect_GiantCrush);
        }
    }
}
