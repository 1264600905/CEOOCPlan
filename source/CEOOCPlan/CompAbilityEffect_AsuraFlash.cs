using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CompAbilityEffect_AsuraFlash : CompAbilityEffect
    {
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (caster == null || map == null || !target.IsValid)
            {
                return;
            }

            IntVec3 destination = target.Cell;
            if (!destination.InBounds(map) || !destination.Walkable(map))
            {
                destination = CellFinder.RandomClosewalkCellNear(target.Cell, map, 2);
            }

            CEOAbilitySequenceGameComponent controller = Current.Game?.GetComponent<CEOAbilitySequenceGameComponent>();
            if (controller != null)
            {
                controller.StartAsuraFlash(caster, destination);
            }
            else
            {
                PerformFallbackFlash(caster, map, destination);
            }

            base.Apply(target, dest);
        }

        private static void PerformFallbackFlash(Pawn caster, Map map, IntVec3 destination)
        {
            caster.Position = destination;
            caster.Notify_Teleported(endCurrentJob: false);
        }

        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn caster = parent.pawn;
            Map map = caster?.MapHeld;
            if (map == null || !target.IsValid || !target.Cell.IsValid || !target.Cell.InBounds(map))
            {
                return Reject(showMessages, "CEO_AsuraFlashInvalidTarget");
            }

            if (caster.Position.DistanceTo(target.Cell) > parent.def.verbProperties.range)
            {
                return Reject(showMessages, "CEO_AsuraFlashOutOfRange");
            }

            return base.Valid(target, showMessages);
        }

        internal static void SpawnFlashEffects(Map map, Vector3 start, Vector3 end)
        {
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
