using RimWorld;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CompAbilityEffect_AstonishingDeathEnd : CompAbilityEffect
    {
        private const string HitSoundDefName = "Explosion_Bomb";
        private const float ShockwaveRadiusCells = 1.5f;
        private const float ShockwaveFlashScale = 0.45f;
        // ShockwaveFast grows extremely aggressively, so it needs a tiny scale value.
        private const float ShockwaveVisualScale = 0.01f;

        private new CompProperties_AbilityAstonishingDeathEnd Props => (CompProperties_AbilityAstonishingDeathEnd)props;

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return false;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            Pawn victim = target.Pawn;
            if (caster == null || map == null || victim == null)
            {
                return;
            }

            CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
            if (controller == null)
            {
                return;
            }

            if (!CompAbilityEffectUtility.TryConsumeEnergy(this))
            {
                return;
            }

            controller.QueueAstonishingDeathEnd(caster, victim, this);
            base.Apply(target, dest);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            if (!(target.Thing is Pawn pawn) || pawn == parent.pawn)
            {
                if (showMessages)
                {
                    Messages.Message("CEO_AstonishingDeathEndInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

            if (!CompAbilityEffect_ExterminationSlash.CanDamage(parent.pawn, pawn))
            {
                if (showMessages)
                {
                    Messages.Message("CEO_AstonishingDeathEndInvalidTarget".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                }

                return false;
            }

            return base.Valid(target, showMessages);
        }

        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            Map map = parent.pawn?.MapHeld;
            if (map == null || !target.IsValid)
            {
                return;
            }

            GenDraw.DrawFieldEdges(CompAbilityEffectUtility.RadialCells(map, target.Cell, Props.hitRadius));
            GenDraw.DrawRadiusRing(target.Cell, ShockwaveRadius);
        }

        public int HitCount => Props.hitCount;

        public int HitIntervalTicks => Props.hitIntervalTicks;

        public int StunTicks => Props.stunTicks;

        public int InvulnerableExtraTicks => Props.invulnerableExtraTicks;

        public DamageDef DamageDef => Props.damageDef;

        public float DamageMultiplier => Props.damageMultiplier;

        public float ArmorPenetration => Props.armorPenetration;

        public float ShockwaveRadius => ShockwaveRadiusCells;

        public float HitRadius => Props.hitRadius;

        public void ApplyHit(Pawn caster, Pawn victim, IntVec3 center)
        {
            Map map = caster?.MapHeld;
            if (caster == null || map == null)
            {
                return;
            }

            AbilityDamageProfile profile = CEOAbilityDamageUtility.Resolve(caster, Props.damageDef, Props.damageMultiplier, Props.armorPenetration);
            if (profile.DamageDef == null)
            {
                return;
            }

            DefDatabase<SoundDef>.GetNamedSilentFail(HitSoundDefName)?.PlayOneShot(new TargetInfo(center, map));
            Find.CameraDriver?.shaker.DoShake(0.08f);

            if (victim != null && !victim.Destroyed)
            {
                victim.stances?.stunner?.StunFor(Props.stunTicks, caster, addBattleLog: false, showMote: false);
            }

            CompAbilityEffectUtility.DoShockwaveDamage(caster, map, center, ShockwaveRadius, profile.DamageDef, profile.DamageAmount, profile.ArmorPenetration, launchDistance: 0,
                flashScale: ShockwaveFlashScale, shockwaveScale: ShockwaveVisualScale);
        }

        public void ApplyFinalStrike(Pawn caster, Pawn victim)
        {
            Map map = caster?.MapHeld;
            if (caster == null || map == null || victim == null || victim.Destroyed)
            {
                return;
            }

            Ability ability = caster.abilities?.GetAbility(DefDatabase<AbilityDef>.GetNamedSilentFail("CEO_ExterminationSlash"));
            CompAbilityEffect_ExterminationSlash slash = ability?.CompOfType<CompAbilityEffect_ExterminationSlash>();
            if (slash != null)
            {
                slash.Apply(victim, LocalTargetInfo.Invalid);
                return;
            }

            AbilityDamageProfile profile = CEOAbilityDamageUtility.Resolve(caster, DamageDefOf.Cut, 5f, 1.1f);
            victim.TakeDamage(new DamageInfo(profile.DamageDef, profile.DamageAmount, profile.ArmorPenetration, -1f, caster));
        }
    }
}
