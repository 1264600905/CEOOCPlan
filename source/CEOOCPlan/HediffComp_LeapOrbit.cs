using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public class HediffComp_LeapOrbit : HediffComp
    {
        private static readonly string[] FlickerMoteDefNames =
        {
            "CEO_Mote_LeapFlickerA",
            "CEO_Mote_LeapFlickerB",
            "CEO_Mote_LeapFlickerC"
        };

        public HediffCompProperties_LeapOrbit Props => (HediffCompProperties_LeapOrbit)props;

        public new Pawn Pawn => parent?.pawn;

        public bool ShouldDraw => Pawn != null && Pawn.Spawned && !Pawn.Dead;

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (!ShouldDraw || Pawn.IsHashIntervalTick(60) == false)
            {
                return;
            }

            string moteDefName = FlickerMoteDefNames[Rand.Range(0, FlickerMoteDefNames.Length)];
            Vector3 offset = new Vector3(Rand.Range(-0.45f, 0.45f), Rand.Range(0.02f, 0.32f), Rand.Range(-0.32f, 0.38f));
            float scale = Rand.Range(0.6f, 1.3f);
            float rotation = Rand.Range(0f, 360f);
            CEOEffectUtility.SpawnAttachedMote(moteDefName, Pawn, offset, scale, frameOffset: 0, rotation: rotation);
        }
    }
}
