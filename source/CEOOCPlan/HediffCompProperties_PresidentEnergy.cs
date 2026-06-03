using Verse;

namespace CEOOCPlan
{
    public class HediffCompProperties_PresidentEnergy : HediffCompProperties
    {
        public int maxEnergy = 1000;
        public int regenIntervalTicks = 6;
        public int regenAmount = 1;

        public HediffCompProperties_PresidentEnergy()
        {
            compClass = typeof(HediffComp_PresidentEnergy);
        }
    }
}
