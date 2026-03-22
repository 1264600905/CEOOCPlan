using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    public class CEOGodTerminateFlyer : PawnFlyer
    {
        private int positionLastComputedTick = -1;
        private Vector3 customGroundPos;
        private Vector3 customEffectivePos;
        private float customEffectiveHeight;

        private CEOGodTerminateFlightExtension Ext => def.GetModExtension<CEOGodTerminateFlightExtension>();

        protected override void TickInterval(int delta)
        {
            if (ShouldLandNow())
            {
                RespawnPawn();
                Destroy();
                return;
            }

            base.TickInterval(delta);
        }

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
            float apex = Mathf.Clamp(Ext?.apexPositionPercent ?? 0.55f, 0.1f, 0.9f);
            float horizontalProgress = t <= apex ? t / apex : 1f;
            customGroundPos = Vector3.Lerp(startVec, DestinationPos, Mathf.Clamp01(horizontalProgress));
            customEffectiveHeight = EvaluateHeight(t, apex) * Mathf.Max(0.1f, Ext?.apexHeight ?? 2.8f);
            Vector3 altitudeOffset = Altitudes.AltIncVect * customEffectiveHeight;
            Vector3 perspectiveOffset = Vector3.forward * (def.pawnFlyer.heightFactor * customEffectiveHeight);
            customEffectivePos = customGroundPos + altitudeOffset + perspectiveOffset;
            Position = customGroundPos.ToIntVec3();
        }

        private float EvaluateHeight(float t, float apex)
        {
            if (t <= apex)
            {
                float u = t / apex;
                float ascentPower = Mathf.Max(0.01f, Ext?.ascentCurvePower ?? 2f);
                return 1f - Mathf.Pow(1f - u, ascentPower);
            }

            float descentSpeedFactor = Mathf.Max(0.01f, Ext?.descentSpeedFactor ?? 1f);
            float v = Mathf.Clamp01(((t - apex) / (1f - apex)) * descentSpeedFactor);
            float descentPower = Mathf.Max(0.01f, Ext?.descentCurvePower ?? 0.65f);
            return 1f - Mathf.Pow(v, descentPower);
        }

        private bool ShouldLandNow()
        {
            if (ticksFlightTime <= 0)
            {
                return false;
            }

            float t = Mathf.Clamp01((float)ticksFlying / Mathf.Max(1, ticksFlightTime));
            float apex = Mathf.Clamp(Ext?.apexPositionPercent ?? 0.55f, 0.1f, 0.9f);
            if (t <= apex)
            {
                return false;
            }

            float descentSpeedFactor = Mathf.Max(0.01f, Ext?.descentSpeedFactor ?? 1f);
            float descentProgress = ((t - apex) / (1f - apex)) * descentSpeedFactor;
            return descentProgress >= 1f;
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

    }
}
