using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace CEOOCPlan
{
    public static class HarHeadOverrideUtility
    {
        public const string PresidentHeadPath = "Wolfein/Heads/WolfeinHead11";

        private static readonly Type AlienCompType = AccessTools.TypeByName("AlienRace.AlienPartGenerator+AlienComp");

        private static readonly Type AlienRenderTreePatchesType = AccessTools.TypeByName("AlienRace.AlienRenderTreePatches");

        private static readonly MethodInfo AlienRenderTreeRegenerateResolveDataMethod = AlienRenderTreePatchesType == null ? null : AccessTools.Method(AlienRenderTreePatchesType, "RegenerateResolveData");

        private static readonly FieldInfo AlienResolveDataAlienPropsField = AlienRenderTreePatchesType == null ? null : AccessTools.Field(AccessTools.Inner(AlienRenderTreePatchesType, "PawnRenderResolveData"), "alienProps");

        private static readonly Type AlienThingDefAlienRaceType = AccessTools.TypeByName("AlienRace.ThingDef_AlienRace");

        private static readonly FieldInfo AlienThingDefAlienRaceField = AlienThingDefAlienRaceType == null ? null : AccessTools.Field(AlienThingDefAlienRaceType, "alienRace");

        private static readonly Type AlienSettingsType = AccessTools.TypeByName("AlienRace.ThingDef_AlienRace+AlienSettings");

        private static readonly FieldInfo AlienSettingsGraphicPathsField = AlienSettingsType == null ? null : AccessTools.Field(AlienSettingsType, "graphicPaths");

        private static readonly Type GraphicPathsType = AccessTools.TypeByName("AlienRace.GraphicPaths");

        private static readonly FieldInfo GraphicPathsHeadField = GraphicPathsType == null ? null : AccessTools.Field(GraphicPathsType, "head");

        private static readonly MethodInfo ExtendedGraphicTopGetPathMethod = AccessTools.Method("AlienRace.AlienPartGenerator+ExtendedGraphicTop:GetPath", new[] { typeof(Pawn), typeof(int).MakeByRefType(), typeof(int?), typeof(string) });

        private static readonly FieldInfo AlienCompHeadVariantField = AlienCompType == null ? null : AccessTools.Field(AlienCompType, "headVariant");

        private static readonly FieldInfo AlienCompHeadMaskVariantField = AlienCompType == null ? null : AccessTools.Field(AlienCompType, "headMaskVariant");

        private static readonly MethodInfo AlienCompRegenerateAddonsForcedMethod = AccessTools.Method("AlienRace.AlienPartGenerator+AlienComp:RegenerateAddonsForced", new[] { typeof(Pawn) });

        public static bool IsPresidentPawn(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            if (pawn.story?.Adulthood?.defName == "CEO_BackstoryAdult_President")
            {
                return true;
            }

            return pawn.kindDef?.defName == "CEO_President" || pawn.kindDef?.defName == "CEOOCPlan_President";
        }

        public static void TryLockPresidentHead(Pawn pawn)
        {
            if (!IsPresidentPawn(pawn))
            {
                return;
            }

            object alienComp = GetAlienComp(pawn);
            if (alienComp == null)
            {
                return;
            }

            List<HeadVariantCandidate> candidates = CollectHeadCandidates(pawn);
            if (candidates.Count == 0)
            {
                return;
            }

            HeadVariantCandidate? target = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (string.Equals(candidates[i].Path, PresidentHeadPath, StringComparison.OrdinalIgnoreCase))
                {
                    target = candidates[i];
                    break;
                }
            }

            if (!target.HasValue)
            {
                return;
            }

            int currentVariant = (int)(AlienCompHeadVariantField?.GetValue(alienComp) ?? -1);
            if (currentVariant == target.Value.SavedIndex)
            {
                return;
            }

            ApplyHeadVariant(alienComp, pawn, target.Value.SavedIndex);
        }

        private static string GetHeadPathForSavedIndex(Pawn pawn, int savedIndex)
        {
            object headGraphicTop = GetHeadGraphicTop(pawn);
            if (headGraphicTop == null || ExtendedGraphicTopGetPathMethod == null)
            {
                return null;
            }

            int sharedIndex = 0;
            return (string)ExtendedGraphicTopGetPathMethod.Invoke(headGraphicTop, new object[] { pawn, sharedIndex, (int?)savedIndex, null });
        }

        public static List<HeadVariantCandidate> CollectHeadCandidates(Pawn pawn)
        {
            List<HeadVariantCandidate> results = new List<HeadVariantCandidate>();
            object headGraphicTop = GetHeadGraphicTop(pawn);
            if (headGraphicTop == null || ExtendedGraphicTopGetPathMethod == null)
            {
                return results;
            }

            HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int savedIndex = 0; savedIndex < 32; savedIndex++)
            {
                string path = GetHeadPathForSavedIndex(pawn, savedIndex);
                if (string.IsNullOrEmpty(path) || !seenPaths.Add(path))
                {
                    continue;
                }

                results.Add(new HeadVariantCandidate(savedIndex, path));
            }

            return results;
        }

        private static object GetAlienComp(Pawn pawn)
        {
            if (AlienCompType == null)
            {
                return null;
            }

            List<ThingComp> comps = pawn.AllComps;
            if (comps == null)
            {
                return null;
            }

            for (int i = 0; i < comps.Count; i++)
            {
                if (AlienCompType.IsInstanceOfType(comps[i]))
                {
                    return comps[i];
                }
            }

            return null;
        }

        private static void ApplyHeadVariant(object alienComp, Pawn pawn, int savedIndex)
        {
            AlienCompHeadVariantField?.SetValue(alienComp, savedIndex);
            AlienCompHeadMaskVariantField?.SetValue(alienComp, savedIndex);
            AlienCompRegenerateAddonsForcedMethod?.Invoke(null, new object[] { pawn });
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        private static object GetHeadGraphicTop(Pawn pawn)
        {
            if (AlienRenderTreeRegenerateResolveDataMethod == null)
            {
                return null;
            }

            object resolveData = AlienRenderTreeRegenerateResolveDataMethod.Invoke(null, new object[] { pawn });
            object alienProps = AlienResolveDataAlienPropsField?.GetValue(resolveData);
            object alienRace = AlienThingDefAlienRaceField?.GetValue(alienProps);
            object graphicPaths = AlienSettingsGraphicPathsField?.GetValue(alienRace);
            return GraphicPathsHeadField?.GetValue(graphicPaths);
        }

        public readonly struct HeadVariantCandidate
        {
            public readonly int SavedIndex;

            public readonly string Path;

            public HeadVariantCandidate(int savedIndex, string path)
            {
                SavedIndex = savedIndex;
                Path = path;
            }
        }
    }
}
