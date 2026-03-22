using RimWorld;
using Verse;

namespace TempProject
{
    public class CompProperties_AbilityExterminationSlash : CompProperties_AbilityEffect
    {
        public int width = 3;
        public int depth = 2;
        public float damageMultiplier = 2.2f;
        public int damageFrameIndex = 2;
        public float armorPenetrationMultiplier = 1.1f;
        public DamageDef damageDef;

        public CompProperties_AbilityExterminationSlash()
        {
            compClass = typeof(CompAbilityEffect_ExterminationSlash);
        }
    }
}
