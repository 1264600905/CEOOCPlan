using Verse;
using UnityEngine;

namespace TempProject
{
    public class HediffCompProperties_LeapOrbit : HediffCompProperties
    {
        public string moteDefName = "CEO_Mote_LeapOrbit";
        public int spawnIntervalTicks = 24;
        public float scale = 1f;
        public Vector3 offset = Vector3.zero;
        public bool rotateWithTarget;

        public HediffCompProperties_LeapOrbit()
        {
            compClass = typeof(HediffComp_LeapOrbit);
        }
    }
}
