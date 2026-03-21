using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    [StaticConstructorOnStartup]
    public class CEOGodTerminateFlyer : PawnFlyer
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Vector2> TextureSizeCache = new Dictionary<string, Vector2>();

        private int positionLastComputedTick = -1;
        private Vector3 customGroundPos;
        private Vector3 customEffectivePos;
        private float customEffectiveHeight;

        private CEOGodTerminateFlightExtension Ext => def.GetModExtension<CEOGodTerminateFlightExtension>();

        public override Vector3 DrawPos
        {
            get
            {
                RecomputePosition();
                return customEffectivePos;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            RecomputePosition();
            if (FlyingPawn != null)
            {
                FlyingPawn.DynamicDrawPhaseAt(phase, customEffectivePos);
            }
            else
            {
                FlyingThing?.DynamicDrawPhaseAt(phase, customEffectivePos);
            }

            if (phase == DrawPhase.Draw)
            {
                DrawShadow(customGroundPos, customEffectiveHeight);
                DrawFlightEffect();
                if (CarriedThing != null && FlyingPawn != null)
                {
                    PawnRenderUtility.DrawCarriedThing(FlyingPawn, customEffectivePos, CarriedThing);
                }
            }
        }

        private void RecomputePosition()
        {
            if (positionLastComputedTick == ticksFlying)
            {
                return;
            }

            positionLastComputedTick = ticksFlying;
            float t = Mathf.Clamp01((float)ticksFlying / Mathf.Max(1, ticksFlightTime));
            customGroundPos = Vector3.Lerp(startVec, DestinationPos, t);
            customEffectiveHeight = EvaluateHeight(t) * Mathf.Max(0.1f, Ext?.apexHeight ?? 2.8f);
            Vector3 altitudeOffset = Altitudes.AltIncVect * customEffectiveHeight;
            Vector3 perspectiveOffset = Vector3.forward * (def.pawnFlyer.heightFactor * customEffectiveHeight);
            customEffectivePos = customGroundPos + altitudeOffset + perspectiveOffset;
            Position = customGroundPos.ToIntVec3();
        }

        private float EvaluateHeight(float t)
        {
            float apex = Mathf.Clamp(Ext?.apexPositionPercent ?? 0.55f, 0.1f, 0.9f);
            if (t <= apex)
            {
                float u = t / apex;
                return 1f - Mathf.Pow(1f - u, 2f);
            }

            float v = (t - apex) / (1f - apex);
            return 1f - v * v;
        }

        private void DrawFlightEffect()
        {
            CEOGodTerminateFlightExtension ext = Ext;
            if (ext == null)
            {
                return;
            }

            float t = Mathf.Clamp01((float)ticksFlying / Mathf.Max(1, ticksFlightTime));
            float apex = Mathf.Clamp(ext.apexPositionPercent, 0.1f, 0.9f);
            bool ascending = t <= apex;
            List<string> frames = ascending ? ext.ascentFramePaths : ext.descentFramePaths;
            if (frames.NullOrEmpty())
            {
                return;
            }

            float local = ascending ? (t / apex) : ((t - apex) / (1f - apex));
            int index = Mathf.Clamp(Mathf.FloorToInt(local * frames.Count), 0, frames.Count - 1);
            string framePath = frames[index];
            if (!TryGetMaterial(framePath, out Material mat))
            {
                return;
            }

            float drawSize = ascending ? ext.ascentDrawSize : ext.descentDrawSize;
            float rotation = startVec.AngleToFlat(DestinationPos) + (ascending ? ext.ascentRotationOffset : ext.descentRotationOffset);
            Vector2 textureSize = GetTextureSize(framePath);
            float aspect = textureSize.y > 0.01f ? textureSize.x / textureSize.y : 1f;
            Vector3 scale = new Vector3(drawSize * aspect, 1f, drawSize);
            Matrix4x4 matrix = default;
            matrix.SetTRS(customEffectivePos, Quaternion.AngleAxis(rotation, Vector3.up), scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
        }

        private void DrawShadow(Vector3 drawLoc, float height)
        {
            Material shadowMaterial = def.pawnFlyer.ShadowMaterial;
            if (shadowMaterial == null)
            {
                return;
            }

            float size = Mathf.Lerp(1f, 0.6f, height);
            Vector3 scale = new Vector3(size, 1f, size);
            Matrix4x4 matrix = default;
            matrix.SetTRS(drawLoc, Quaternion.identity, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, shadowMaterial, 0);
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
