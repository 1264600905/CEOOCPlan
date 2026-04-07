using System.Collections.Generic;
using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public static class CEOAbilityDamageUtility
    {
        private const float FallbackDamage = 8f;

        public static AbilityDamageProfile Resolve(Pawn caster, DamageDef damageDef, float damageMultiplier, float armorPenetration = 0f)
        {
            float baseDamage = FallbackDamage;

            if (caster?.meleeVerbs != null)
            {
                List<VerbEntry> verbs = caster.meleeVerbs.GetUpdatedAvailableVerbsList(terrainTools: false);
                float bestDamage = 0f;
                for (int i = 0; i < verbs.Count; i++)
                {
                    Verb verb = verbs[i].verb;
                    if (verb == null || !verb.IsMeleeAttack)
                    {
                        continue;
                    }

                    float verbDamage = verb.verbProps.AdjustedMeleeDamageAmount(verb, caster);
                    if (verbDamage <= bestDamage)
                    {
                        continue;
                    }

                    bestDamage = verbDamage;
                }

                if (bestDamage > 0f)
                {
                    baseDamage = bestDamage;
                }
            }

            return new AbilityDamageProfile
            {
                DamageDef = damageDef,
                DamageAmount = System.Math.Max(1, GenMath.RoundRandom(baseDamage * damageMultiplier)),
                ArmorPenetration = armorPenetration
            };
        }
    }

    public struct AbilityDamageProfile
    {
        public DamageDef DamageDef;
        public int DamageAmount;
        public float ArmorPenetration;
    }
}
