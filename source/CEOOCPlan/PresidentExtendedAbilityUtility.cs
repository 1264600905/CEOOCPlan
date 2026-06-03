using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace CEOOCPlan
{
    public static class PresidentExtendedAbilityUtility
    {
        public const string PresidentPawnKindDefName = "CEO_President";
        public const string EnergyHediffDefName = "CEO_PresidentEnergy";

        private static readonly string[] ExtendedAbilityDefNames =
        {
            "CEO_ExterminationSlashEX",
            "CEO_ExtendedGiantCrush",
            "CEO_AsuraFlash",
            "CEO_CaesarWave",
            "CEO_AstonishingDeathEnd",
            "CEO_PurpleAid"
        };

        public static bool IsPresident(Pawn pawn)
        {
            return pawn?.kindDef?.defName == PresidentPawnKindDefName;
        }

        public static bool ShouldUseExtendedAbilities(Pawn pawn)
        {
            return IsPresident(pawn) && (CEOOCPlanMod.settings?.enableExtendedSkills ?? true);
        }

        public static IEnumerable<AbilityDef> ExtendedAbilityDefs
        {
            get
            {
                for (int i = 0; i < ExtendedAbilityDefNames.Length; i++)
                {
                    AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(ExtendedAbilityDefNames[i]);
                    if (def != null)
                    {
                        yield return def;
                    }
                }
            }
        }

        public static HediffDef EnergyHediffDef => DefDatabase<HediffDef>.GetNamedSilentFail(EnergyHediffDefName);

        public static HediffComp_PresidentEnergy GetEnergyComp(Pawn pawn)
        {
            HediffDef def = EnergyHediffDef;
            Hediff hediff = pawn?.health?.hediffSet?.GetFirstHediffOfDef(def);
            return hediff?.TryGetComp<HediffComp_PresidentEnergy>();
        }

        public static bool HasEnergy(Pawn pawn)
        {
            return GetEnergyComp(pawn) != null;
        }

        public static void EnsureExtendedState(Pawn pawn)
        {
            if (!IsPresident(pawn) || pawn.Destroyed)
            {
                return;
            }

            if (ShouldUseExtendedAbilities(pawn))
            {
                EnsureEnergyHediff(pawn);
                EnsureExtendedAbilities(pawn);
            }
            else
            {
                RemoveExtendedState(pawn, force: false);
            }
        }

        public static void EnsureExtendedStateForAll()
        {
            if (Current.Game == null)
            {
                return;
            }

            List<Pawn> pawns = PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead;
            for (int i = 0; i < pawns.Count; i++)
            {
                EnsureExtendedState(pawns[i]);
            }
        }

        public static void RemoveExtendedState(Pawn pawn, bool force)
        {
            if (!IsPresident(pawn) || pawn.Destroyed)
            {
                return;
            }

            CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
            if (!force && controller != null && controller.HasPendingExtendedSequence(pawn))
            {
                controller.MarkExtendedStateRemovalPending(pawn);
                return;
            }

            RemoveExtendedAbilities(pawn);
            RemoveEnergyHediff(pawn);
        }

        public static void CompletePendingRemoval(Pawn pawn)
        {
            RemoveExtendedState(pawn, force: true);
        }

        public static void EnsureEnergyHediff(Pawn pawn)
        {
            if (pawn?.health == null)
            {
                return;
            }

            HediffDef def = EnergyHediffDef;
            if (def == null)
            {
                return;
            }

            if (pawn.health.hediffSet.GetFirstHediffOfDef(def) != null)
            {
                return;
            }

            Hediff hediff = HediffMaker.MakeHediff(def, pawn);
            pawn.health.AddHediff(hediff);
            Current.Game?.GetComponent<PresidentExtendedAbilityGameComponent>()?.RestoreEnergyState(pawn, hediff.TryGetComp<HediffComp_PresidentEnergy>());
        }

        public static void RemoveEnergyHediff(Pawn pawn)
        {
            HediffDef def = EnergyHediffDef;
            Hediff hediff = pawn?.health?.hediffSet?.GetFirstHediffOfDef(def);
            if (hediff != null)
            {
                Current.Game?.GetComponent<PresidentExtendedAbilityGameComponent>()?.CaptureEnergyState(pawn, hediff.TryGetComp<HediffComp_PresidentEnergy>());
                pawn.health.RemoveHediff(hediff);
            }
        }

        public static void EnsureExtendedAbilities(Pawn pawn)
        {
            if (pawn?.abilities == null)
            {
                return;
            }

            foreach (AbilityDef def in ExtendedAbilityDefs)
            {
                if (pawn.abilities.GetAbility(def) == null)
                {
                    pawn.abilities.GainAbility(def);
                }
            }
        }

        public static void RemoveExtendedAbilities(Pawn pawn)
        {
            if (pawn?.abilities == null)
            {
                return;
            }

            foreach (AbilityDef def in ExtendedAbilityDefs.ToList())
            {
                pawn.abilities.RemoveAbility(def);
            }
        }

        public static bool TryConsumeEnergy(Pawn pawn, int amount)
        {
            HediffComp_PresidentEnergy comp = GetEnergyComp(pawn);
            return comp != null && comp.TryConsume(amount);
        }

        public static int CurrentEnergy(Pawn pawn)
        {
            return GetEnergyComp(pawn)?.CurrentEnergy ?? 0;
        }

        public static int MaxEnergy(Pawn pawn)
        {
            return GetEnergyComp(pawn)?.MaxEnergy ?? 0;
        }
    }
}
