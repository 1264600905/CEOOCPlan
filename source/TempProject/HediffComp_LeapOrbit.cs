using Verse;

namespace TempProject
{
    public class HediffComp_LeapOrbit : HediffComp
    {
        public HediffCompProperties_LeapOrbit Props => (HediffCompProperties_LeapOrbit)props;

        public new Pawn Pawn => parent?.pawn;

        public bool ShouldDraw => Pawn != null && Pawn.Spawned && !Pawn.Dead;
    }
}
