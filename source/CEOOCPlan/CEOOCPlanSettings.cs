using Verse;

namespace CEOOCPlan
{
    public class CEOOCPlanSettings : ModSettings
    {
        public bool enableLog = false;
        public bool enableExtendedSkills = true;

        public void Reset()
        {
            enableLog = false;
            enableExtendedSkills = true;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref enableLog, nameof(enableLog), false);
            Scribe_Values.Look(ref enableExtendedSkills, nameof(enableExtendedSkills), true);
        }
    }
}
