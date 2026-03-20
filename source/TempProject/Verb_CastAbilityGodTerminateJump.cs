using RimWorld;
using Verse;

namespace TempProject
{
    public class Verb_CastAbilityGodTerminateJump : Verb_CastAbilityJump
    {
        public override ThingDef JumpFlyerDef => DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GodTerminateFlyer") ?? ThingDefOf.PawnFlyer;
    }
}
