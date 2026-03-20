using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TempProject
{
    public class PresidentArrivalChoiceLetter : ChoiceLetter
    {
        public Map map;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                DiaOption accept = new DiaOption("CEO_ArrivalLetterAccept".Translate());
                accept.action = delegate
                {
                    Find.LetterStack.RemoveLetter(this);
                    Current.Game?.GetComponent<PresidentArrivalGameComponent>()?.Accept(map);
                };
                accept.resolveTree = true;
                if (map == null || !Find.Maps.Contains(map))
                {
                    accept.Disable("CEO_ArrivalLetterNoMap".Translate());
                }

                yield return accept;

                DiaOption reject = new DiaOption("CEO_ArrivalLetterReject".Translate());
                reject.action = delegate
                {
                    Find.LetterStack.RemoveLetter(this);
                    Current.Game?.GetComponent<PresidentArrivalGameComponent>()?.Reject();
                };
                reject.resolveTree = true;
                yield return reject;

                yield return Option_Postpone;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
        }
    }
}
