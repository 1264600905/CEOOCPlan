using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public class CEOOCPlanMod : Mod
    {
        public static CEOOCPlanSettings settings;

        public CEOOCPlanMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<CEOOCPlanSettings>();
        }

        public override string SettingsCategory()
        {
            return "社长 OC 计划";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("ShowDebugLog".Translate(), ref settings.enableLog, "ShowDebugLogDesc".Translate());
            listing.End();

            settings.Write();
        }
    }
}
