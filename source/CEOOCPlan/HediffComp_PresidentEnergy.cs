using Verse;

namespace CEOOCPlan
{
    public class HediffComp_PresidentEnergy : HediffComp
    {
        private int currentEnergy = -1;
        private int nextRegenTick = -1;

        public HediffCompProperties_PresidentEnergy Props => (HediffCompProperties_PresidentEnergy)props;

        public int CurrentEnergy
        {
            get
            {
                EnsureInitialized();
                return currentEnergy;
            }
        }

        public int MaxEnergy => Props.maxEnergy;

        public int TicksUntilRegen
        {
            get
            {
                EnsureInitialized();
                if (Find.TickManager == null)
                {
                    return Props.regenIntervalTicks;
                }

                return System.Math.Max(0, nextRegenTick - Find.TickManager.TicksGame);
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref currentEnergy, "currentEnergy", -1);
            Scribe_Values.Look(ref nextRegenTick, "nextRegenTick", -1);
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (!PresidentExtendedAbilityUtility.ShouldUseExtendedAbilities(Pawn))
            {
                return;
            }

            EnsureInitialized();
            int ticksGame = Find.TickManager.TicksGame;
            if (currentEnergy >= MaxEnergy)
            {
                if (nextRegenTick < ticksGame)
                {
                    nextRegenTick = ticksGame + Props.regenIntervalTicks;
                }

                return;
            }

            if (nextRegenTick < 0)
            {
                nextRegenTick = ticksGame + Props.regenIntervalTicks;
            }

            if (ticksGame >= nextRegenTick)
            {
                currentEnergy = System.Math.Min(MaxEnergy, currentEnergy + Props.regenAmount);
                nextRegenTick = ticksGame + Props.regenIntervalTicks;
            }
        }

        public bool TryConsume(int amount)
        {
            EnsureInitialized();
            if (amount <= 0)
            {
                return true;
            }

            if (currentEnergy < amount)
            {
                return false;
            }

            currentEnergy -= amount;
            nextRegenTick = Find.TickManager.TicksGame + Props.regenIntervalTicks;
            return true;
        }

        public void RestoreSnapshot(int energy, int ticksUntilRegen)
        {
            currentEnergy = System.Math.Max(0, System.Math.Min(MaxEnergy, energy));
            if (Find.TickManager != null)
            {
                nextRegenTick = Find.TickManager.TicksGame + System.Math.Max(0, ticksUntilRegen);
            }
            else
            {
                nextRegenTick = System.Math.Max(0, ticksUntilRegen);
            }
        }

        private new Pawn Pawn => parent?.pawn;

        private void EnsureInitialized()
        {
            if (currentEnergy < 0)
            {
                currentEnergy = MaxEnergy;
            }

            if (nextRegenTick < 0 && Find.TickManager != null)
            {
                nextRegenTick = Find.TickManager.TicksGame + Props.regenIntervalTicks;
            }
        }
    }
}
