using RimWorld;
using UnityEngine;
using Verse;

namespace CEOOCPlan
{
    public static class CEOEffectUtility
    {
        public static void SpawnStaticMote(string moteDefName, Map map, Vector3 pos, float scale = 1f, float rotation = 0f, int frameOffset = 0)
        {
            if (map == null)
            {
                return;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(moteDefName);
            if (def == null || !pos.ShouldSpawnMotesAt(map))
            {
                return;
            }

            Mote_CEOAnimated mote = (Mote_CEOAnimated)ThingMaker.MakeThing(def);
            mote.exactPosition = pos;
            mote.Scale = scale;
            mote.exactRotation = rotation;
            mote.frameOffset = frameOffset;
            GenSpawn.Spawn(mote, pos.ToIntVec3(), map);
        }

        public static Mote_CEOAnimated SpawnAttachedMote(string moteDefName, Thing thing, Vector3 offset, float scale = 1f, bool rotateWithTarget = false, int frameOffset = 0, float rotation = 0f)
        {
            if (thing?.Map == null)
            {
                return null;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(moteDefName);
            if (def == null)
            {
                return null;
            }

            Mote_CEOAnimated mote = (Mote_CEOAnimated)ThingMaker.MakeThing(def);
            mote.Attach(thing, offset, rotateWithTarget);
            mote.Scale = scale;
            mote.frameOffset = frameOffset;
            mote.exactRotation = rotation;
            GenSpawn.Spawn(mote, thing.Position, thing.Map);
            return mote;
        }

        public static void SpawnTrail(string moteDefName, Map map, Vector3 start, Vector3 end, int steps, float scale = 1f)
        {
            if (map == null || steps <= 0)
            {
                return;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(moteDefName);
            CEOAnimatedMoteExtension ext = def?.GetModExtension<CEOAnimatedMoteExtension>();
            int frameCount = ext?.framePaths?.Count ?? 0;

            for (int i = 0; i < steps; i++)
            {
                float t = steps == 1 ? 1f : (float)i / (steps - 1);
                Vector3 pos = Vector3.Lerp(start, end, t);
                int frameOffset = frameCount > 0 ? Mathf.FloorToInt((frameCount - 1) * t) : 0;
                SpawnStaticMote(moteDefName, map, pos, scale, rotation: start.AngleToFlat(end), frameOffset: frameOffset);
            }
        }
    }
}
