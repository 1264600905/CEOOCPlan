using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace TempProject
{
    [StaticConstructorOnStartup]
    public static class LeapBoostEffectUtility
    {
        private static readonly float[] RingScaleFactors = { 1f, 0.72f, 0.46f };

        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Vector2> TextureSizeCache = new Dictionary<string, Vector2>();

        public static void DrawUnderPawn(Pawn pawn, Vector3 drawLoc)
        {
            if (pawn == null || pawn.health?.hediffSet == null)
            {
                return;
            }

            HediffComp_LeapOrbit comp = null;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                comp = hediffs[i].TryGetComp<HediffComp_LeapOrbit>();
                if (comp != null)
                {
                    break;
                }
            }

            if (comp == null || !comp.ShouldDraw)
            {
                return;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(comp.Props.moteDefName);
            CEOAnimatedMoteExtension ext = def?.GetModExtension<CEOAnimatedMoteExtension>();
            if (def == null || ext == null || ext.framePaths.NullOrEmpty())
            {
                return;
            }

            int frameIndex = Mathf.FloorToInt((Find.TickManager.TicksGame / 8f) % ext.framePaths.Count);
            string framePath = ext.framePaths[frameIndex];
            if (!TryGetMaterial(framePath, out Material mat))
            {
                return;
            }

            Vector3 pos = drawLoc + comp.Props.offset;
            pos.y = AltitudeLayer.FloorEmplacement.AltitudeFor();
            Vector2 textureSize = GetTextureSize(framePath);
            float aspect = textureSize.y > 0.01f ? textureSize.x / textureSize.y : 1f;
            for (int i = 0; i < RingScaleFactors.Length; i++)
            {
                float drawHeight = ext.drawSize * comp.Props.scale * RingScaleFactors[i];
                Vector3 scale = new Vector3(drawHeight * aspect, 1f, drawHeight);
                Matrix4x4 matrix = default;
                matrix.SetTRS(pos, Quaternion.identity, scale);
                Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
            }
        }

        private static bool TryGetMaterial(string path, out Material mat)
        {
            if (!MaterialCache.TryGetValue(path, out mat))
            {
                mat = MaterialPool.MatFrom(path, ShaderDatabase.Mote);
                MaterialCache[path] = mat;
            }

            return mat != null;
        }

        private static Vector2 GetTextureSize(string path)
        {
            if (!TextureSizeCache.TryGetValue(path, out Vector2 size))
            {
                Texture2D texture = ContentFinder<Texture2D>.Get(path, reportFailure: false);
                size = texture != null ? new Vector2(texture.width, texture.height) : Vector2.one;
                TextureSizeCache[path] = size;
            }

            return size;
        }
    }
}
