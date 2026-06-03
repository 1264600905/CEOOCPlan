using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public class CompAbilityEffect_CaesarWave : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (caster == null || map == null || !target.IsValid)
            {
                return;
            }

            ThingDef projectileDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_Bullet_CaesarWave");
            if (projectileDef == null)
            {
                return;
            }

            Projectile projectile = ThingMaker.MakeThing(projectileDef) as Projectile;
            if (projectile == null)
            {
                return;
            }

            if (!CompAbilityEffectUtility.TryConsumeEnergy(this))
            {
                return;
            }

            GenSpawn.Spawn(projectile, caster.Position, map);
            projectile.Launch(caster, caster.DrawPos, target, target, ProjectileHitFlags.All);
            base.Apply(target, dest);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (map == null || !target.IsValid || !target.Cell.IsValid || !target.Cell.InBounds(map))
            {
                return Reject(showMessages, "CEO_CaesarWaveInvalidTarget");
            }

            if (caster.Position.DistanceTo(target.Cell) > parent.def.verbProperties.range)
            {
                return Reject(showMessages, "CEO_CaesarWaveOutOfRange");
            }

            return base.Valid(target, showMessages);
        }

        private static bool Reject(bool showMessages, string key)
        {
            if (showMessages)
            {
                Messages.Message(key.Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }

            return false;
        }
    }
}
