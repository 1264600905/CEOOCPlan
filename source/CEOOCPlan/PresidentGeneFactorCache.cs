using System.Collections.Generic;
using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public static class PresidentGeneFactorCache
    {
        private const string PresidentGeneDefName = "CEO_PresidentGeneticPower";
        private const string RemovedPresidentGeneDefName = "AptitudePoor_Artistic";

        private static readonly Dictionary<Pawn, FactorSet> CachedFactors = new Dictionary<Pawn, FactorSet>();

        public struct FactorSet
        {
            public float BodyPartMaxHealthFactor;
            public float BodySizeFactor;
        }

        public static bool TryGetFactors(Pawn pawn, out FactorSet factors)
        {
            factors = default;
            if (pawn == null || pawn.Destroyed)
            {
                return false;
            }

            if (!CachedFactors.TryGetValue(pawn, out factors))
            {
                factors = ResolveFactors(pawn);
                if (factors.BodyPartMaxHealthFactor == 1f && factors.BodySizeFactor == 1f)
                {
                    return false;
                }

                CachedFactors[pawn] = factors;
            }

            return true;
        }

        public static float GetBodyPartMaxHealthFactor(Pawn pawn)
        {
            return TryGetFactors(pawn, out FactorSet factors) ? factors.BodyPartMaxHealthFactor : 1f;
        }

        public static float GetBodySizeFactor(Pawn pawn)
        {
            return TryGetFactors(pawn, out FactorSet factors) ? factors.BodySizeFactor : 1f;
        }

        public static void Refresh(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed)
            {
                Clear(pawn);
                return;
            }

            FactorSet factors = ResolveFactors(pawn);
            if (factors.BodyPartMaxHealthFactor == 1f && factors.BodySizeFactor == 1f)
            {
                CachedFactors.Remove(pawn);
            }
            else
            {
                CachedFactors[pawn] = factors;
            }
        }

        public static void Clear(Pawn pawn)
        {
            if (pawn != null)
            {
                CachedFactors.Remove(pawn);
            }
        }

        public static void EnsurePresidentGene(Pawn pawn)
        {
            if (!ModsConfig.BiotechActive || pawn?.genes == null)
            {
                return;
            }

            RemoveUnwantedPresidentGene(pawn);

            GeneDef geneDef = DefDatabase<GeneDef>.GetNamedSilentFail(PresidentGeneDefName);
            if (geneDef == null)
            {
                LogUtil.Error("PresidentGene", $"Missing gene def {PresidentGeneDefName}.");
                return;
            }

            if (!pawn.genes.HasActiveGene(geneDef))
            {
                pawn.genes.AddGene(geneDef, xenogene: false);
                LogUtil.Message("[PresidentGene] Added president genetic power gene to generated president pawn.");
            }

            Refresh(pawn);
        }

        private static void RemoveUnwantedPresidentGene(Pawn pawn)
        {
            GeneDef removedGeneDef = DefDatabase<GeneDef>.GetNamedSilentFail(RemovedPresidentGeneDefName);
            if (removedGeneDef == null)
            {
                return;
            }

            Gene gene = pawn.genes.GetGene(removedGeneDef);
            if (gene == null)
            {
                return;
            }

            pawn.genes.RemoveGene(gene);
            LogUtil.Message("[PresidentGene] Removed AptitudePoor_Artistic from generated president pawn.");
        }

        public static void NotifyGenesChanged(Pawn pawn)
        {
            Refresh(pawn);
        }

        private static FactorSet ResolveFactors(Pawn pawn)
        {
            FactorSet factors = new FactorSet
            {
                BodyPartMaxHealthFactor = 1f,
                BodySizeFactor = 1f
            };

            if (!ModsConfig.BiotechActive || pawn?.genes == null)
            {
                return factors;
            }

            GeneDef geneDef = DefDatabase<GeneDef>.GetNamedSilentFail(PresidentGeneDefName);
            if (geneDef == null || !pawn.genes.HasActiveGene(geneDef))
            {
                return factors;
            }

            GeneExtension_PresidentGeneFactors extension = geneDef.GetModExtension<GeneExtension_PresidentGeneFactors>();
            if (extension == null)
            {
                return factors;
            }

            factors.BodyPartMaxHealthFactor = ClampFactor(extension.bodyPartMaxHealthFactor);
            factors.BodySizeFactor = ClampFactor(extension.bodySizeFactor);
            return factors;
        }

        private static float ClampFactor(float factor)
        {
            if (factor <= 0f)
            {
                return 1f;
            }

            if (factor < 0.05f)
            {
                return 0.05f;
            }

            if (factor > 100f)
            {
                return 100f;
            }

            return factor;
        }
    }
}
