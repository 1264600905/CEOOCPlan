using RimWorld;
using Verse;

namespace TempProject
{
    public class CompProperties_AbilityExterminationSlash : CompProperties_AbilityEffect
    {
        public int width = 3;
        public int depth = 2;
        public int damageAmount = 40;
        public int damageFrameIndex = 2;
        public float armorPenetration = 1.1f;
        public DamageDef damageDef;

        public CompProperties_AbilityExterminationSlash()
        {
            compClass = typeof(CompAbilityEffect_ExterminationSlash);
        }
    }
}
