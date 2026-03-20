using RimWorld;
using Verse;

namespace TempProject
{
    public class Verb_CastAbilityGiantCrushJump : Verb_CastAbilityJump
    {
        public override ThingDef JumpFlyerDef => DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GiantCrushFlyer") ?? ThingDefOf.PawnFlyer;
    }
}
