using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace TempProject
{
    public class CEOGiantCrushFlyer : PawnFlyer
    {
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo DestCellField = typeof(PawnFlyer).GetField("destCell", Flags);
        private static readonly FieldInfo TriggeringAbilityField = typeof(PawnFlyer).GetField("triggeringAbility", Flags);

        private readonly HashSet<int> launchedVictimIds = new HashSet<int>();
        private List<IntVec3> reservedLandingCells;
        private IntVec3 lastCollisionCenter = IntVec3.Invalid;

        protected override void TickInterval(int delta)
        {
            base.TickInterval(delta);
            if (Destroyed || Map == null || FlyingPawn == null)
            {
                return;
            }

            _ = DrawPos;
            IntVec3 currentCenter = Position;
            if (!currentCenter.IsValid)
            {
                return;
            }

            if (!lastCollisionCenter.IsValid)
            {
                lastCollisionCenter = startVec.ToIntVec3();
            }

            if (currentCenter == lastCollisionCenter)
            {
                return;
            }

            CompAbilityEffect_GiantCrush comp = GetGiantCrushComp();
            if (comp == null)
            {
                lastCollisionCenter = currentCenter;
                return;
            }

            Rot4 facing = CompAbilityEffect_GiantCrush.ResolveFacing(GetDestinationCell() - startVec.ToIntVec3(), FlyingPawn.Rotation);
            foreach (IntVec3 step in GenSight.PointsOnLineOfSight(lastCollisionCenter, currentCenter))
            {
                foreach (Pawn pawn in CompAbilityEffect_GiantCrush.PawnsInDashCollisionBand(Map, step, facing))
                {
                    if (pawn == null || pawn == FlyingPawn || pawn.Destroyed || !pawn.Spawned || launchedVictimIds.Contains(pawn.thingIDNumber))
                    {
                        continue;
                    }

                    if (!CompAbilityEffect_ExterminationSlash.CanDamage(FlyingPawn, pawn))
                    {
                        continue;
                    }

                    launchedVictimIds.Add(pawn.thingIDNumber);
                    comp.LaunchDraggedVictim(pawn, startVec.ToIntVec3(), GetDestinationCell(), GetReservedLandingCells());
                }
            }

            lastCollisionCenter = currentCenter;
        }

        private CompAbilityEffect_GiantCrush GetGiantCrushComp()
        {
            AbilityDef abilityDef = TriggeringAbilityField?.GetValue(this) as AbilityDef;
            Ability ability = FlyingPawn?.abilities?.GetAbility(abilityDef);
            return ability?.CompOfType<CompAbilityEffect_GiantCrush>();
        }

        private IntVec3 GetDestinationCell()
        {
            return DestCellField != null ? (IntVec3)DestCellField.GetValue(this) : startVec.ToIntVec3();
        }

        private List<IntVec3> GetReservedLandingCells()
        {
            if (reservedLandingCells == null)
            {
                reservedLandingCells = GetGiantCrushComp()?.GetLandingDamageCells(GetDestinationCell()) ?? new List<IntVec3>();
                reservedLandingCells.Remove(GetDestinationCell());
            }

            return reservedLandingCells;
        }
    }
}
