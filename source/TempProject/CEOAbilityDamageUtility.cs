using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TempProject
{
    public static class CEOAbilityDamageUtility
    {
        private const float FallbackDamage = 8f;

        public static AbilityDamageProfile Resolve(Pawn caster, DamageDef damageDef, float damageMultiplier, float armorPenetrationMultiplier = 1f)
        {
            float baseDamage = FallbackDamage;
            float baseArmorPenetration = FallbackDamage * 0.015f;

            if (caster?.meleeVerbs != null)
            {
                List<VerbEntry> verbs = caster.meleeVerbs.GetUpdatedAvailableVerbsList(terrainTools: false);
                float bestDamage = 0f;
                float bestArmorPenetration = 0f;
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
                    bestArmorPenetration = verb.verbProps.AdjustedArmorPenetration(verb, caster);
                }

                if (bestDamage > 0f)
                {
                    baseDamage = bestDamage;
                    baseArmorPenetration = bestArmorPenetration;
                }
            }

            return new AbilityDamageProfile
            {
                DamageDef = damageDef,
                DamageAmount = System.Math.Max(1, GenMath.RoundRandom(baseDamage * damageMultiplier)),
                ArmorPenetration = baseArmorPenetration * armorPenetrationMultiplier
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
