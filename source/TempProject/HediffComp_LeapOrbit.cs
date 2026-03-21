using UnityEngine;
using Verse;

namespace TempProject
{
    public class HediffComp_LeapOrbit : HediffComp
    {
        private Mote_CEOAnimated currentMote;

        private HediffCompProperties_LeapOrbit Props => (HediffCompProperties_LeapOrbit)props;

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

            Pawn pawn = Pawn;
            Map map = pawn?.MapHeld;
            if (pawn == null || map == null)
            {
                return;
            }

            if (currentMote != null && !currentMote.Destroyed)
            {
                return;
            }

            int interval = Mathf.Max(1, Props.spawnIntervalTicks);
            if (!pawn.IsHashIntervalTick(interval))
            {
                return;
            }

            currentMote = CEOEffectUtility.SpawnAttachedMote(Props.moteDefName, pawn, Props.offset, Props.scale, Props.rotateWithTarget);
        }

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();
            if (currentMote != null && !currentMote.Destroyed)
            {
                currentMote.Destroy();
            }

            currentMote = null;
        }
    }
}
