using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class Building_PurpleAidMine : Building_TrapExplosive
    {
        private Pawn ownerPawn;

        public void SetOwner(Pawn pawn)
        {
            ownerPawn = pawn;
            if (pawn?.Faction != null)
            {
                SetFaction(pawn.Faction);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref ownerPawn, "ownerPawn");
        }

        protected override float SpringChance(Pawn p)
        {
            if (p == null || ownerPawn == null)
            {
                return 0f;
            }

            if (!p.HostileTo(ownerPawn))
            {
                return 0f;
            }

            return 1f;
        }
    }
}
