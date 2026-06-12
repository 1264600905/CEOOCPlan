using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    [StaticConstructorOnStartup]
    public class Mote_CEOAnimated : MoteAttached
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Vector2> TextureSizeCache = new Dictionary<string, Vector2>();

        public int frameOffset;
        public bool flipHorizontal;

        private CEOAnimatedMoteExtension Ext => def.GetModExtension<CEOAnimatedMoteExtension>();

        protected override bool EndOfLife
        {
            get
            {
                CEOAnimatedMoteExtension ext = Ext;
                if (ext == null || ext.framePaths.NullOrEmpty() || ext.fps <= 0f)
                {
                    return base.EndOfLife;
                }

                if (ext.loop)
                {
                    return base.EndOfLife;
                }

                return base.EndOfLife && CurrentFrameIndex() >= ext.framePaths.Count;
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (paused || Find.UIRoot.HideMotes)
            {
                return;
            }

            CEOAnimatedMoteExtension ext = Ext;
            if (ext == null || ext.framePaths.NullOrEmpty())
            {
                base.DrawAt(drawLoc, flip);
                return;
            }

            int frameIndex = CurrentFrameIndex();
            if (ext.loop)
            {
                frameIndex %= ext.framePaths.Count;
            }
            else if (frameIndex >= ext.framePaths.Count)
            {
                frameIndex = ext.framePaths.Count - 1;
            }

            if (frameIndex < 0 || frameIndex >= ext.framePaths.Count)
            {
                return;
            }

            string framePath = ext.framePaths[frameIndex];
            if (!TryGetMaterial(framePath, out Material mat))
            {
                return;
            }

            float alpha = Alpha;
            if (alpha <= 0f)
            {
                return;
            }

            Vector3 pos = drawLoc;
            pos.y = def.altitudeLayer.AltitudeFor() + yOffset;
            Vector2 textureSize = GetTextureSize(framePath);
            float aspect = textureSize.y > 0.01f ? textureSize.x / textureSize.y : 1f;
            float drawHeight = ext.drawSize * ExactScale.x;
            Vector3 scale = new Vector3(drawHeight * aspect, 1f, drawHeight);
            Matrix4x4 matrix = default;
            matrix.SetTRS(pos, Quaternion.AngleAxis(exactRotation, Vector3.up), scale);
            Graphics.DrawMesh(flipHorizontal ? MeshPool.plane10Flip : MeshPool.plane10, matrix, FadedMaterialPool.FadedVersionOf(mat, alpha), 0);
        }

        private int CurrentFrameIndex()
        {
            CEOAnimatedMoteExtension ext = Ext;
            if (ext == null || ext.fps <= 0f)
            {
                return 0;
            }

            return frameOffset + Mathf.FloorToInt(AgeSecsPausable * ext.fps);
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
