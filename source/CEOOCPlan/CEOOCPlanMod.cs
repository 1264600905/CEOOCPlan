using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public class CEOOCPlanMod : Mod
    {
        public static CEOOCPlanSettings settings;
        private bool lastEnableExtendedSkills;
        private bool lastEnableLog;

        public CEOOCPlanMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<CEOOCPlanSettings>();
            lastEnableExtendedSkills = settings.enableExtendedSkills;
            lastEnableLog = settings.enableLog;
        }

        public override string SettingsCategory()
        {
            return "社长 OC 计划";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("CEO_EnableExtendedSkills".Translate(), ref settings.enableExtendedSkills, "CEO_EnableExtendedSkillsDesc".Translate());
            listing.CheckboxLabeled("ShowDebugLog".Translate(), ref settings.enableLog, "ShowDebugLogDesc".Translate());
            listing.End();

            bool settingsChanged = false;
            if (lastEnableExtendedSkills != settings.enableExtendedSkills)
            {
                Current.Game?.GetComponent<PresidentExtendedAbilityGameComponent>()?.ForceRefreshAll();
                lastEnableExtendedSkills = settings.enableExtendedSkills;
                settingsChanged = true;
            }

            if (lastEnableLog != settings.enableLog)
            {
                lastEnableLog = settings.enableLog;
                settingsChanged = true;
            }

            if (settingsChanged)
            {
                settings.Write();
            }
        }
    }
}
