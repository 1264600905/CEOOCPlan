using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public static class InfoCardGeneStatUtility
    {
        private const string BodyPartHealthStatDefName = "CEO_BodyPartMaxHealthFactor";

        public static void AddPresidentGeneStats(Thing thing, List<StatDrawEntry> stats)
        {
            if (!(thing is Pawn pawn) || stats == null)
            {
                return;
            }

            float bodyPartFactor = PresidentGeneFactorCache.GetBodyPartMaxHealthFactor(pawn);
            if (bodyPartFactor == 1f)
            {
                return;
            }

            StatDef statDef = DefDatabase<StatDef>.GetNamedSilentFail(BodyPartHealthStatDefName);
            if (statDef == null)
            {
                return;
            }

            for (int i = 0; i < stats.Count; i++)
            {
                if (stats[i].LabelCap == statDef.LabelCap)
                {
                    return;
                }
            }

            string valueText = "x" + bodyPartFactor.ToStringPercent();
            string reportText = BuildBodyPartHealthReport(pawn, statDef.description);
            stats.Add(new StatDrawEntry(statDef.category, statDef.LabelCap, valueText, reportText, statDef.displayPriorityInCategory));
        }

        private static string BuildBodyPartHealthReport(Pawn pawn, string description)
        {
            StringBuilder sb = new StringBuilder();
            if (!description.NullOrEmpty())
            {
                sb.AppendLine(description);
                sb.AppendLine();
            }

            sb.AppendLine("当前各部位生命值:");
            foreach (BodyPartRecord part in pawn.health.hediffSet.GetNotMissingParts())
            {
                float currentHealth = pawn.health.hediffSet.GetPartHealth(part);
                float maxHealth = part.def.GetMaxHealth(pawn);
                sb.AppendLine("  - " + part.LabelCap + ": " + currentHealth.ToString("0.#") + " / " + maxHealth.ToString("0.#"));
            }

            return sb.ToString().TrimEndNewlines();
        }
    }
}
