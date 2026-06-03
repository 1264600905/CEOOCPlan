using System.Collections.Generic;
using Verse;

namespace CEOOCPlan
{
    public class PresidentExtendedAbilityGameComponent : GameComponent
    {
        private int lastSettingsSyncTick = -1;
        private Dictionary<int, int> storedEnergyByPawnId = new Dictionary<int, int>();
        private Dictionary<int, int> storedRegenTicksByPawnId = new Dictionary<int, int>();

        public PresidentExtendedAbilityGameComponent(Game game)
        {
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref storedEnergyByPawnId, "storedEnergyByPawnId", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref storedRegenTicksByPawnId, "storedRegenTicksByPawnId", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (storedEnergyByPawnId == null)
                {
                    storedEnergyByPawnId = new Dictionary<int, int>();
                }

                if (storedRegenTicksByPawnId == null)
                {
                    storedRegenTicksByPawnId = new Dictionary<int, int>();
                }
            }
        }

        public override void GameComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (tick == lastSettingsSyncTick)
            {
                return;
            }

            if (tick % 120 == 0)
            {
                PresidentExtendedAbilityUtility.EnsureExtendedStateForAll();
                lastSettingsSyncTick = tick;
            }
        }

        public void ForceRefreshAll()
        {
            PresidentExtendedAbilityUtility.EnsureExtendedStateForAll();
            lastSettingsSyncTick = Find.TickManager?.TicksGame ?? -1;
        }

        public void CaptureEnergyState(Pawn pawn, HediffComp_PresidentEnergy comp)
        {
            if (pawn == null || comp == null)
            {
                return;
            }

            storedEnergyByPawnId[pawn.thingIDNumber] = comp.CurrentEnergy;
            storedRegenTicksByPawnId[pawn.thingIDNumber] = comp.TicksUntilRegen;
        }

        public void RestoreEnergyState(Pawn pawn, HediffComp_PresidentEnergy comp)
        {
            if (pawn == null || comp == null || storedEnergyByPawnId == null)
            {
                return;
            }

            if (!storedEnergyByPawnId.TryGetValue(pawn.thingIDNumber, out int energy))
            {
                return;
            }

            int ticksUntilRegen = 0;
            storedRegenTicksByPawnId?.TryGetValue(pawn.thingIDNumber, out ticksUntilRegen);
            comp.RestoreSnapshot(energy, ticksUntilRegen);
            storedEnergyByPawnId.Remove(pawn.thingIDNumber);
            storedRegenTicksByPawnId?.Remove(pawn.thingIDNumber);
        }
    }
}
