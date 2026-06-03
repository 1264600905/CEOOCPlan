using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace CEOOCPlan
{
    public class CEOExtendedCrushFlyer : PawnFlyer
    {
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo DestCellField = typeof(PawnFlyer).GetField("destCell", Flags);
        private static readonly FieldInfo FlightDistanceField = typeof(PawnFlyer).GetField("flightDistance", Flags);
        private static readonly FieldInfo TweenedPosField = typeof(PawnTweener).GetField("tweenedPos", Flags);
        private static readonly FieldInfo LastDrawFrameField = typeof(PawnTweener).GetField("lastDrawFrame", Flags);
        private static readonly FieldInfo LastDrawTickField = typeof(PawnTweener).GetField("lastDrawTick", Flags);
        private static readonly FieldInfo LastTickSpringPosField = typeof(PawnTweener).GetField("lastTickSpringPos", Flags);

        public Pawn Victim;
        public CompAbilityEffect_ExtendedGiantCrush Comp;

        private List<FlightLeg> legs = new List<FlightLeg>();
        private int currentLegIndex;
        private int[] legEndTicks;
        private int legStartTick;

        private int positionComputedTick = -1;
        private bool cachedWasDrafted;
        private bool cachedFireAtWill = true;
        private int pendingTicksFlightTime;
        private Vector3 effectivePos;
        private Vector3 groundPos;
        private float effectiveHeight;
        private bool pawnRespawned;

        public struct FlightLeg
        {
            public Vector3 start;
            public Vector3 end;
            public bool carryVictim;
            public Action<CEOExtendedCrushFlyer> onComplete;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!respawningAfterLoad && pendingTicksFlightTime > 0)
            {
                ticksFlightTime = pendingTicksFlightTime;
                ticksFlying = 0;
            }
        }

        public override Vector3 DrawPos
        {
            get
            {
                RecomputePosition();
                return effectivePos;
            }
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            RecomputePosition();
            if (FlyingPawn != null)
            {
                FlyingPawn.DynamicDrawPhaseAt(phase, effectivePos);
            }

            if (phase == DrawPhase.Draw)
            {
                DrawShadowAtCurrentPosition();
            }
        }

        private void RecomputePosition()
        {
            if (positionComputedTick == ticksFlying)
            {
                return;
            }

            positionComputedTick = ticksFlying;

            if (currentLegIndex >= legs.Count)
            {
                if (legs.Count > 0)
                {
                    ApplyFlightFacing(legs[legs.Count - 1]);
                }

                effectivePos = legs.Count > 0 ? legs[legs.Count - 1].end : startVec;
                groundPos = effectivePos;
                effectiveHeight = 0f;
                return;
            }

            FlightLeg leg = legs[currentLegIndex];
            int elapsed = ticksFlying - legStartTick;
            int duration = legEndTicks[currentLegIndex] - legStartTick;
            float t = duration > 0 ? Mathf.Clamp01((float)elapsed / duration) : 1f;
            ApplyFlightFacing(leg);
            effectiveHeight = def.pawnFlyer.Worker.GetHeight(t);
            groundPos = Vector3.Lerp(leg.start, leg.end, t);
            effectivePos = groundPos + Altitudes.AltIncVect * effectiveHeight;
            Position = groundPos.ToIntVec3();
        }

        private void ApplyFlightFacing(FlightLeg leg)
        {
            Rot4 facing = ResolveLegFacing(leg);
            Rotation = facing;
            if (FlyingPawn != null)
            {
                FlyingPawn.Rotation = facing;
            }
        }

        private Rot4 ResolveLegFacing(FlightLeg leg)
        {
            Vector3 delta = leg.end - leg.start;
            delta.y = 0f;
            Rot4 fallback = FlyingPawn?.Rotation ?? Rotation;
            if (delta.sqrMagnitude < 0.0001f)
            {
                return fallback;
            }

            return CompAbilityEffect_GiantCrush.ResolveFacing(
                CompAbilityEffect_ExtendedGiantCrush.ResolveDirectionCell(delta),
                fallback);
        }

        private void InvalidatePositionCache()
        {
            positionComputedTick = -1;
        }

        protected override void TickInterval(int delta)
        {
            ticksFlying += delta;
            InvalidatePositionCache();
            RecomputePosition();

            if (currentLegIndex < legs.Count && legs[currentLegIndex].carryVictim)
            {
                UpdateVictimPosition();
            }

            while (currentLegIndex < legs.Count && ticksFlying >= legEndTicks[currentLegIndex])
            {
                if (currentLegIndex < legs.Count && legs[currentLegIndex].carryVictim)
                {
                    SnapVictimToPosition(legs[currentLegIndex].end, preserveOffset: false);
                }

                legs[currentLegIndex].onComplete?.Invoke(this);
                currentLegIndex++;

                if (currentLegIndex >= legs.Count)
                {
                    RecomputePosition();
                    RespawnPawn();
                    Destroy();
                    return;
                }

                legStartTick = legEndTicks[currentLegIndex - 1];
                InvalidatePositionCache();
                RecomputePosition();
            }
        }

        private void UpdateVictimPosition()
        {
            if (Victim == null || Victim.Destroyed || !Victim.Spawned)
            {
                return;
            }

            RecomputePosition();
            Vector3 dir = (legs[currentLegIndex].end - legs[currentLegIndex].start).normalized;
            Vector3 offset = dir.sqrMagnitude > 0.0001f ? dir * 0.82f : Vector3.zero;
            Vector3 anchor = groundPos - offset;
            SnapVictimToPosition(anchor, preserveOffset: true);
            Victim.stances?.stunner?.StunFor(15, FlyingPawn, addBattleLog: false, showMote: false);
        }

        private void SnapVictimToPosition(Vector3 worldPos, bool preserveOffset)
        {
            if (Victim == null || Victim.Destroyed || !Victim.Spawned || Victim.Map != Map)
            {
                return;
            }

            IntVec3 cell = worldPos.ToIntVec3();
            if (!cell.InBounds(Map))
            {
                return;
            }

            if (Victim.Position != cell)
            {
                Victim.Position = cell;
                Victim.Notify_Teleported(endCurrentJob: false, resetTweenedPos: false);
            }

            ApplyTweenerPosition(Victim, worldPos, preserveOffset);
        }

        private static void ApplyTweenerPosition(Pawn pawn, Vector3 worldPos, bool preserveOffset)
        {
            PawnTweener tweener = pawn?.Drawer?.tweener;
            if (tweener == null || TweenedPosField == null)
            {
                pawn?.Notify_Teleported(endCurrentJob: false);
                return;
            }

            Vector3 target = worldPos;
            target.y = Altitudes.AltitudeFor(pawn.def.altitudeLayer);
            TweenedPosField.SetValue(tweener, target);
            LastTickSpringPosField?.SetValue(tweener, target);
            if (!preserveOffset)
            {
                LastDrawFrameField?.SetValue(tweener, -1);
                LastDrawTickField?.SetValue(tweener, -1);
            }
        }

        protected override void RespawnPawn()
        {
            if (pawnRespawned)
            {
                return;
            }

            Pawn caster = FlyingPawn;
            if (caster == null)
            {
                Destroy();
                return;
            }

            RecomputePosition();
            IntVec3 landingCell = ResolveCasterLandingCell();
            ThingOwner innerContainer = GetDirectlyHeldThings();

            if (Map == null)
            {
                Log.Error("CEOExtendedCrushFlyer: Could not respawn caster because flyer has no map: " + caster.ToStringSafe());
                return;
            }

            FleckMaker.ThrowDustPuff(landingCell.ToVector3Shifted(), Map, 2f);
            if (!innerContainer.TryDrop(caster, landingCell, Map, ThingPlaceMode.Direct, out _) &&
                !innerContainer.TryDrop(caster, landingCell, Map, ThingPlaceMode.Near, out _))
            {
                Log.Error("CEOExtendedCrushFlyer: Could not drop caster from flyer: " + caster.ToStringSafe());
                return;
            }

            pawnRespawned = true;
            if (caster.Spawned)
            {
                if (caster.drafter != null)
                {
                    caster.drafter.Drafted = cachedWasDrafted;
                    caster.drafter.FireAtWill = cachedFireAtWill;
                }

                caster.Notify_Teleported();
                caster.rotationTracker.FaceCell(caster.Position + CompAbilityEffect_GiantCrush.ResolveFacing(
                    legs.Count > 0 ? CompAbilityEffect_ExtendedGiantCrush.ResolveDirectionCell(legs[legs.Count - 1].end - legs[legs.Count - 1].start) : IntVec3.South,
                    caster.Rotation).FacingCell);
            }

            if (Victim != null && Victim.Spawned)
            {
                Vector3 finalPos = ResolveVictimFinalWorldPos(caster.Position.ToVector3Shifted());
                SnapVictimToPosition(finalPos, preserveOffset: false);
                Victim.Notify_Teleported(endCurrentJob: false);
            }
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            if (!pawnRespawned && FlyingPawn != null && Map != null)
            {
                RespawnPawn();
            }

            base.Destroy(mode);
        }

        private IntVec3 ResolveCasterLandingCell()
        {
            IntVec3 preferred = groundPos.ToIntVec3();
            if (IsValidLandingCell(preferred, allowVictim: false))
            {
                return preferred;
            }

            Vector3 finalPos = ResolveVictimFinalWorldPos(preferred.ToVector3Shifted());
            IntVec3 victimCell = finalPos.ToIntVec3();
            if (victimCell == preferred)
            {
                IntVec3 offsetCell = FindNearbyLandingCell(preferred, victimCell);
                if (offsetCell.IsValid)
                {
                    return offsetCell;
                }
            }

            IntVec3 fallback = FindNearbyLandingCell(preferred, victimCell);
            return fallback.IsValid ? fallback : preferred;
        }

        private Vector3 ResolveVictimFinalWorldPos(Vector3 casterWorldPos)
        {
            Vector3 finalPos = casterWorldPos;
            if (legs.Count > 0 && legs[legs.Count - 1].carryVictim)
            {
                Vector3 lastDir = (legs[legs.Count - 1].end - legs[legs.Count - 1].start).normalized;
                if (lastDir.sqrMagnitude > 0.0001f)
                {
                    finalPos -= lastDir * 0.82f;
                }
            }

            return finalPos;
        }

        private IntVec3 FindNearbyLandingCell(IntVec3 center, IntVec3 avoid)
        {
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, 2.9f, useCenter: true))
            {
                if (cell == avoid)
                {
                    continue;
                }

                if (IsValidLandingCell(cell, allowVictim: false))
                {
                    return cell;
                }
            }

            return IntVec3.Invalid;
        }

        private bool IsValidLandingCell(IntVec3 cell, bool allowVictim)
        {
            if (Map == null || !cell.InBounds(Map) || !cell.Walkable(Map) || cell.Impassable(Map))
            {
                return false;
            }

            Pawn occupant = cell.GetFirstPawn(Map);
            if (occupant == null)
            {
                return true;
            }

            return allowVictim && occupant == Victim;
        }

        private void DrawShadowAtCurrentPosition()
        {
            Material shadowMaterial = def.pawnFlyer.ShadowMaterial;
            if (shadowMaterial == null)
            {
                return;
            }

            float size = Mathf.Lerp(1f, 0.6f, effectiveHeight);
            Vector3 scale = new Vector3(size, 1f, size);
            Matrix4x4 matrix = default;
            matrix.SetTRS(groundPos, Quaternion.identity, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, shadowMaterial, 0);
        }

        public static CEOExtendedCrushFlyer Create(
            Pawn caster,
            Pawn victim,
            CompAbilityEffect_ExtendedGiantCrush comp,
            Map map,
            List<FlightLeg> legs,
            Rot4 rotation)
        {
            ThingDef flyerDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_ExtendedCrushFlyer");
            if (flyerDef == null || legs == null || legs.Count == 0)
            {
                return null;
            }

            CEOExtendedCrushFlyer flyer = (CEOExtendedCrushFlyer)ThingMaker.MakeThing(flyerDef);
            flyer.Rotation = rotation;
            flyer.startVec = legs[0].start;
            flyer.Victim = victim;
            flyer.Comp = comp;
            flyer.legs = new List<FlightLeg>(legs);
            flyer.currentLegIndex = 0;
            flyer.legStartTick = 0;

            float totalDistance = 0f;
            flyer.legEndTicks = new int[legs.Count];
            for (int i = 0; i < legs.Count; i++)
            {
                float dist = Vector3.Distance(legs[i].start, legs[i].end);
                totalDistance += dist;
                float legDurationSecs = Mathf.Max(dist / flyerDef.pawnFlyer.flightSpeed, flyerDef.pawnFlyer.flightDurationMin);
                int legTicks = legDurationSecs.SecondsToTicks();
                flyer.legEndTicks[i] = (i > 0 ? flyer.legEndTicks[i - 1] : 0) + legTicks;
            }

            DestCellField?.SetValue(flyer, legs[legs.Count - 1].end.ToIntVec3());
            FlightDistanceField?.SetValue(flyer, totalDistance);

            float totalDuration = Mathf.Max(totalDistance / flyerDef.pawnFlyer.flightSpeed, flyerDef.pawnFlyer.flightDurationMin);
            flyer.pendingTicksFlightTime = totalDuration.SecondsToTicks();

            flyer.cachedWasDrafted = caster.Drafted;
            if (caster.drafter != null)
            {
                flyer.cachedFireAtWill = caster.drafter.FireAtWill;
            }

            if (caster.CurJob != null)
            {
                caster.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }

            if (caster.Spawned)
            {
                caster.DeSpawn(DestroyMode.WillReplace);
            }

            if (!flyer.GetDirectlyHeldThings().TryAdd(caster))
            {
                Log.Error("CEOExtendedCrushFlyer: Could not add caster " + caster.ToStringSafe());
                caster.Destroy();
                return null;
            }

            return flyer;
        }
    }
}
