using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public static class ProductionQualityOffsetUtility
    {
        public static void ApplyBackstoryQualityOffset(Pawn pawn, ref QualityCategory quality)
        {
            if (pawn?.story?.Adulthood == null)
            {
                return;
            }

            ProductionQualityOffsetBackstoryExtension extension = pawn.story.Adulthood.GetModExtension<ProductionQualityOffsetBackstoryExtension>();
            if (extension == null || extension.offset == 0)
            {
                return;
            }

            quality = (QualityCategory)Mathf.Clamp((int)quality + extension.offset, 0, 6);
        }
    }
}
