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
        public float reflectionKnownSourceAccuracyFactor = 0.3f;
        public float reflectionScatterFactor = 0.25f;
        public float reflectionFallbackDistance = 60f;
        public float reflectionFallbackMissRadius = 0.5f;
        public string interceptMoteDefName = "CEO_Mote_ReflectShieldImpact";
        public float interceptScaleBase = 0.55f;
        public float interceptScaleFactor = 50f;
        public float interceptScaleMax = 1.35f;

        public HediffCompProperties_ReflectShield()
        {
            compClass = typeof(HediffComp_ReflectShield);
        }
    }
}
