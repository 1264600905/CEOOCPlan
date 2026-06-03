using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CEOImpactPawnFlyer : PawnFlyer
    {
        private const int EarlyRespawnTicks = 3;
        private int jitterLastComputedTick = -1;
        private Vector3 jitteredDrawPos;
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo DestCellField = typeof(PawnFlyer).GetField("destCell", Flags);
        private static readonly FieldInfo FlightDistanceField = typeof(PawnFlyer).GetField("flightDistance", Flags);
        private static readonly FieldInfo PawnWasDraftedField = typeof(PawnFlyer).GetField("pawnWasDrafted", Flags);
        private static readonly FieldInfo PawnCanFireAtWillField = typeof(PawnFlyer).GetField("pawnCanFireAtWill", Flags);
        private static readonly FieldInfo SoundLandingField = typeof(PawnFlyer).GetField("soundLanding", Flags);
        private static readonly FieldInfo JobQueueField = typeof(PawnFlyer).GetField("jobQueue", Flags);

        public static CEOImpactPawnFlyer MakeFlyer(ThingDef flyingDef, Pawn pawn, IntVec3 destination, SoundDef landingSound)
        {
            return MakeFlyer(flyingDef, pawn, destination, landingSound, pawn?.TrueCenter() ?? default);
        }

        public static CEOImpactPawnFlyer MakeFlyer(ThingDef flyingDef, Pawn pawn, IntVec3 destination, SoundDef landingSound, UnityEngine.Vector3 startVecOverride)
        {
            if (flyingDef == null || pawn == null)
            {
                return null;
            }

            if (!(ThingMaker.MakeThing(flyingDef) is CEOImpactPawnFlyer flyer))
            {
                return null;
            }

            flyer.startVec = startVecOverride;
            flyer.Rotation = pawn.Rotation;
            DestCellField?.SetValue(flyer, destination);
            FlightDistanceField?.SetValue(flyer, pawn.Position.DistanceTo(destination));
            PawnWasDraftedField?.SetValue(flyer, pawn.Drafted);
            SoundLandingField?.SetValue(flyer, landingSound);

            if (pawn.drafter != null)
            {
                PawnCanFireAtWillField?.SetValue(flyer, pawn.drafter.FireAtWill);
            }

            if (pawn.jobs != null)
            {
                if (pawn.CurJob != null)
                {
                    pawn.jobs.SuspendCurrentJob(JobCondition.InterruptForced);
                }

                JobQueueField?.SetValue(flyer, pawn.jobs.CaptureAndClearJobQueue());
            }

            if (pawn.Spawned)
            {
                pawn.DeSpawn(DestroyMode.WillReplace);
            }

            if (!flyer.GetDirectlyHeldThings().TryAdd(pawn))
            {
                pawn.Destroy();
                flyer.Destroy();
                return null;
            }

            return flyer;
        }

        protected override void TickInterval(int delta)
        {
            int respawnThreshold = System.Math.Max(0, ticksFlightTime - 1 - EarlyRespawnTicks);
            if (ticksFlying >= respawnThreshold)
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
                RecomputeJitteredDrawPos();
                return jitteredDrawPos;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            RecomputeJitteredDrawPos();
            if (FlyingPawn != null)
            {
                FlyingPawn.DynamicDrawPhaseAt(phase, jitteredDrawPos);
            }
            else
            {
                FlyingThing?.DynamicDrawPhaseAt(phase, jitteredDrawPos);
            }
        }

        private void RecomputeJitteredDrawPos()
        {
            if (jitterLastComputedTick == ticksFlying)
            {
                return;
            }

            jitterLastComputedTick = ticksFlying;
            Vector3 basePos = base.DrawPos;
            float progress = Mathf.Clamp01((float)ticksFlying / Mathf.Max(1, ticksFlightTime));
            float jitterWindow = 1f - Mathf.Clamp01(progress / 0.45f);
            float lateral = Mathf.Sin(ticksFlying * 2.8f) * 0.06f * jitterWindow;
            float altitude = Mathf.Abs(Mathf.Sin(ticksFlying * 3.6f)) * 0.045f * jitterWindow;
            jitteredDrawPos = basePos + new Vector3(lateral, altitude, 0f);
        }
    }
}
