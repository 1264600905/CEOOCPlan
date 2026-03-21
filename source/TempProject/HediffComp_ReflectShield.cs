using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace TempProject
{
    public class HediffComp_ReflectShield : HediffComp
    {
        private int lastAbsorbTick = -9999;
        private Vector3 impactAngleVect;

        public HediffCompProperties_ReflectShield Props => (HediffCompProperties_ReflectShield)props;

        public bool ShouldDraw => Pawn != null && Pawn.Spawned && !Pawn.Dead && !Pawn.Downed;

        public new Pawn Pawn => parent?.pawn;

        public float BubbleSize
        {
            get
            {
                float remaining = 1f;
                HediffComp_Disappears disappears = parent?.TryGetComp<HediffComp_Disappears>();
                if (disappears != null && disappears.ticksToDisappear > 0)
                {
                    remaining = Mathf.Clamp01((float)disappears.ticksToDisappear / 540f);
                }

                return Mathf.Lerp(Props.bubbleMinSize, Props.bubbleMaxSize, remaining);
            }
        }

        public Vector3 DrawPos
        {
            get
            {
                Vector3 drawPos = Pawn.Drawer.DrawPos;
                drawPos.y = AltitudeLayer.MoteOverhead.AltitudeFor();
                int ticksSinceHit = Find.TickManager.TicksGame - lastAbsorbTick;
                if (ticksSinceHit < Props.hitJitterTicks)
                {
                    float jitter = (float)(Props.hitJitterTicks - ticksSinceHit) / Props.hitJitterTicks * Props.hitJitterDistance;
                    drawPos += impactAngleVect * jitter;
                }

                return drawPos;
            }
        }

        public bool HasRecentImpact => Find.TickManager.TicksGame - lastAbsorbTick < 12;

        public Vector3 ImpactAngleVect => impactAngleVect;

        public float InterceptRadius => Mathf.Max(0.9f, BubbleSize * 0.5f);

        public void NotifyActivated()
        {
            if (Pawn?.MapHeld == null)
            {
                return;
            }

            SoundDefOf.EnergyShield_Reset.PlayOneShot(new TargetInfo(Pawn.Position, Pawn.MapHeld));
            FleckMaker.ThrowLightningGlow(Pawn.TrueCenter(), Pawn.MapHeld, 1.8f);
        }

        public void NotifyAbsorbed(Vector3 source, float damageAmount = 0f)
        {
            if (Pawn?.MapHeld == null)
            {
                return;
            }

            Vector3 delta = (Pawn.TrueCenter() - source).Yto0();
            if (delta.sqrMagnitude < 0.001f)
            {
                delta = Vector3.forward;
            }

            impactAngleVect = delta.normalized;
            lastAbsorbTick = Find.TickManager.TicksGame;

            SoundDefOf.EnergyShield_AbsorbDamage.PlayOneShot(new TargetInfo(Pawn.Position, Pawn.MapHeld));
            Vector3 flashPos = Pawn.TrueCenter() + impactAngleVect * 0.45f;
            FleckMaker.Static(flashPos, Pawn.MapHeld, FleckDefOf.ExplosionFlash, 4f);
            FleckMaker.AttachedOverlay(Pawn, FleckDefOf.PsycastSkipFlashEntry, impactAngleVect * 0.25f, 1.3f);
            SpawnInterceptMote(flashPos, damageAmount);
            for (int i = 0; i < 3; i++)
            {
                FleckMaker.ThrowDustPuff(flashPos + Gen.RandomHorizontalVector(0.2f), Pawn.MapHeld, Rand.Range(0.8f, 1.1f));
            }
        }

        private void SpawnInterceptMote(Vector3 flashPos, float damageAmount)
        {
            ThingDef moteDef = DefDatabase<ThingDef>.GetNamedSilentFail(Props.interceptMoteDefName);
            if (moteDef == null)
            {
                return;
            }

            float scale = Props.interceptScaleBase;
            if (Props.interceptScaleFactor > 0.01f)
            {
                scale += damageAmount / Props.interceptScaleFactor;
            }

            scale = Mathf.Clamp(scale, Props.interceptScaleBase, Props.interceptScaleMax);
            CEOEffectUtility.SpawnStaticMote(moteDef.defName, Pawn.MapHeld, flashPos, scale, impactAngleVect.AngleFlat() + 90f);
        }
    }
}
