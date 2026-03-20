using Verse;

namespace TempProject
{
    public class HediffCompProperties_ReflectShield : HediffCompProperties
    {
        public float bubbleMinSize = 1.7f;
        public float bubbleMaxSize = 1.95f;
        public float hitJitterDistance = 0.06f;
        public int hitJitterTicks = 8;
        public float reflectionMissRadius = 1.9f;

        public HediffCompProperties_ReflectShield()
        {
            compClass = typeof(HediffComp_ReflectShield);
        }
    }
}
