using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public static class CEOPawnPoseController
    {
        public struct Pose
        {
            public Vector3 horizontalOffset;
            public float altitudeOffset;
            public float bodyAngle;
            public bool suppressShadow;
        }

        private sealed class PoseEntry
        {
            public Pose pose;
            public int expireTick;
        }

        private static readonly Dictionary<int, PoseEntry> ActivePoses = new Dictionary<int, PoseEntry>();

        public static void SetPose(Pawn pawn, Pose pose, int expireTick)
        {
            if (pawn == null)
            {
                return;
            }

            ActivePoses[pawn.thingIDNumber] = new PoseEntry
            {
                pose = pose,
                expireTick = expireTick
            };
        }

        public static void ClearPose(Pawn pawn)
        {
            if (pawn != null)
            {
                ActivePoses.Remove(pawn.thingIDNumber);
            }
        }

        public static bool TryGetPose(Pawn pawn, out Pose pose)
        {
            pose = default;
            if (pawn == null)
            {
                return false;
            }

            if (!ActivePoses.TryGetValue(pawn.thingIDNumber, out PoseEntry entry))
            {
                return false;
            }

            if (Find.TickManager != null && Find.TickManager.TicksGame > entry.expireTick)
            {
                ActivePoses.Remove(pawn.thingIDNumber);
                return false;
            }

            pose = entry.pose;
            return true;
        }

        public static Vector3 ResolveHorizontalOffset(Rot4 facing, float forward, float sideways = 0f)
        {
            Vector3 forwardVec = facing.FacingCell.ToVector3();
            IntVec3 rightCell = new IntVec3(facing.FacingCell.z, 0, -facing.FacingCell.x);
            Vector3 rightVec = rightCell.ToVector3();
            return (forwardVec * forward) + (rightVec * sideways);
        }

        public static Vector3 ApplyPose(Vector3 drawLoc, Pose pose)
        {
            return drawLoc + pose.horizontalOffset + (Vector3.up * pose.altitudeOffset);
        }
    }
}
