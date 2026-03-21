using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    public class CEOAbilitySequenceGameComponent : GameComponent
    {
        private const string ExterminationSlashMoteDefName = "CEO_Mote_ExterminationSlash";

        private readonly List<PendingExterminationSlash> pendingSlashes = new List<PendingExterminationSlash>();

        public CEOAbilitySequenceGameComponent(Game game)
        {
        }

        public override void GameComponentTick()
        {
            if (pendingSlashes.Count == 0)
            {
                return;
            }

            int currentTick = Find.TickManager.TicksGame;
            for (int i = pendingSlashes.Count - 1; i >= 0; i--)
            {
                PendingExterminationSlash slash = pendingSlashes[i];
                if (slash.Caster == null || slash.Caster.Destroyed || slash.Caster.MapHeld == null)
                {
                    pendingSlashes.RemoveAt(i);
                    continue;
                }

                if (!slash.DamageApplied && currentTick >= slash.DamageTick)
                {
                    LogUtils.RuntimeMessage($"[ExterminationSlash.Damage] trigger caster={slash.Caster.LabelShortCap} tick={currentTick} releaseTick={slash.ReleaseTick} queuedTargets={slash.Targets?.Count ?? 0}");
                    CompAbilityEffect_ExterminationSlash.ApplyDamage(slash.Caster, slash.Cells, slash.Targets, slash.DamageDef, slash.DamageAmount, slash.ArmorPenetration);
                    slash.DamageApplied = true;
                }

                if (slash.DamageApplied && currentTick >= slash.ReleaseTick)
                {
                    pendingSlashes.RemoveAt(i);
                }
            }
        }

        public bool IsExterminationSlashActive(Pawn pawn)
        {
            if (pawn == null || pendingSlashes.Count == 0)
            {
                return false;
            }

            int currentTick = Find.TickManager.TicksGame;
            for (int i = 0; i < pendingSlashes.Count; i++)
            {
                PendingExterminationSlash slash = pendingSlashes[i];
                if (slash.Caster == pawn && currentTick < slash.ReleaseTick)
                {
                    return true;
                }
            }

            return false;
        }

        public void QueueExterminationSlash(Pawn caster, List<IntVec3> cells, List<Thing> targets, DamageDef damageDef, int damageAmount, float armorPenetration, int damageFrameIndex)
        {
            if (caster?.MapHeld == null || cells.NullOrEmpty())
            {
                return;
            }

            int currentTick = Find.TickManager.TicksGame;
            GetSlashTiming(damageFrameIndex, out int damageDelayTicks, out int releaseTicks);

            pendingSlashes.Add(new PendingExterminationSlash
            {
                Caster = caster,
                Cells = new List<IntVec3>(cells),
                Targets = targets != null ? new List<Thing>(targets) : null,
                DamageDef = damageDef,
                DamageAmount = damageAmount,
                ArmorPenetration = armorPenetration,
                DamageTick = currentTick + damageDelayTicks,
                ReleaseTick = currentTick + releaseTicks
            });
        }

        public static int GetExterminationSlashReleaseTicks()
        {
            GetSlashTiming(0, out _, out int releaseTicks);
            return releaseTicks;
        }

        public static void GetSlashTiming(int damageFrameIndex, out int damageDelayTicks, out int releaseTicks)
        {
            ThingDef moteDef = DefDatabase<ThingDef>.GetNamedSilentFail(ExterminationSlashMoteDefName);
            CEOAnimatedMoteExtension ext = moteDef?.GetModExtension<CEOAnimatedMoteExtension>();
            int frameCount = ext?.framePaths?.Count ?? 0;
            float fps = ext?.fps ?? 0f;
            int moteLifetimeTicks = Mathf.CeilToInt(((moteDef?.mote?.fadeInTime ?? 0f) + (moteDef?.mote?.solidTime ?? 0f) + (moteDef?.mote?.fadeOutTime ?? 0f)) * 60f);

            if (frameCount <= 0 || fps <= 0f)
            {
                damageDelayTicks = 4;
                releaseTicks = Mathf.Max(9, moteLifetimeTicks + 1);
                return;
            }

            int clampedFrameIndex = Mathf.Clamp(damageFrameIndex, 0, Mathf.Max(frameCount - 1, 0));
            damageDelayTicks = Mathf.Max(1, Mathf.CeilToInt((clampedFrameIndex / fps) * 60f));
            int animationTicks = Mathf.CeilToInt((frameCount / fps) * 60f);
            releaseTicks = Mathf.Max(damageDelayTicks + 1, Mathf.Max(animationTicks, moteLifetimeTicks) + 1);
        }

        private class PendingExterminationSlash
        {
            public Pawn Caster;
            public List<IntVec3> Cells;
            public List<Thing> Targets;
            public DamageDef DamageDef;
            public int DamageAmount;
            public float ArmorPenetration;
            public int DamageTick;
            public int ReleaseTick;
            public bool DamageApplied;
        }
    }
}
