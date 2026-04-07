using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CEOImpactPawnFlyer : PawnFlyer
    {
        private const int EarlyRespawnTicks = 3;
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo DestCellField = typeof(PawnFlyer).GetField("destCell", Flags);
        private static readonly FieldInfo FlightDistanceField = typeof(PawnFlyer).GetField("flightDistance", Flags);
        private static readonly FieldInfo PawnWasDraftedField = typeof(PawnFlyer).GetField("pawnWasDrafted", Flags);
        private static readonly FieldInfo PawnCanFireAtWillField = typeof(PawnFlyer).GetField("pawnCanFireAtWill", Flags);
        private static readonly FieldInfo SoundLandingField = typeof(PawnFlyer).GetField("soundLanding", Flags);
        private static readonly FieldInfo JobQueueField = typeof(PawnFlyer).GetField("jobQueue", Flags);

        public static CEOImpactPawnFlyer MakeFlyer(ThingDef flyingDef, Pawn pawn, IntVec3 destination, SoundDef landingSound)
        {
            if (flyingDef == null || pawn == null)
            {
                return null;
            }

            if (!(ThingMaker.MakeThing(flyingDef) is CEOImpactPawnFlyer flyer))
            {
                return null;
            }

            flyer.startVec = pawn.TrueCenter();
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
    }
}
