using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompProperties_AbilityExterminationSlashEX : CompProperties_AbilityEffect
    {
        public int stageOneWidth = 3;
        public int stageOneDepth = 2;
        public int stageTwoWidth = 3;
        public int stageTwoDepth = 4;
        public int stageTwoForwardOffset = 1;
        public int stageThreeWidth = 5;
        public int stageThreeDepth = 3;
        public float stageOneDamageMultiplier = 2f;
        public float stageTwoDamageMultiplier = 2f;
        public float stageThreeDamageMultiplier = 2.8f;
        public float armorPenetration = 1.15f;
        public DamageDef damageDef;
        public int stageOneTickOffset = 15;
        public int stageTwoTickOffset = 30;
        public int stageThreeTickOffset = 55;
        public int releaseTickOffset = 79;

        public CompProperties_AbilityExterminationSlashEX()
        {
            compClass = typeof(CompAbilityEffect_ExterminationSlashEX);
        }
    }
}
