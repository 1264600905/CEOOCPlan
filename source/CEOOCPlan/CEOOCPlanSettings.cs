using Verse;

namespace CEOOCPlan
{
    public class CEOOCPlanSettings : ModSettings
    {
        public bool enableLog = false;

        public void Reset()
        {
            enableLog = false;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref enableLog, nameof(enableLog), false);
        }
    }
}
