using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TempProject
{
    public class CEOAbilitySequenceGameComponent : GameComponent
    {
        private const string ExterminationSlashMoteDefName = "CEO_Mote_ExterminationSlash";
        private const string GiantCrushStartMoteDefName = "CEO_Mote_GiantCrushStart";

        private readonly List<PendingExterminationSlash> pendingSlashes = new List<PendingExterminationSlash>();
        private readonly List<PendingGiantCrush> pendingGiantCrushes = new List<PendingGiantCrush>();
        private readonly List<PendingGodTerminate> pendingGodTerminates = new List<PendingGodTerminate>();

        public CEOAbilitySequenceGameComponent(Game game)
        {
        }

        public override void GameComponentTick()
        {
            if (pendingSlashes.Count == 0 && pendingGiantCrushes.Count == 0 && pendingGodTerminates.Count == 0)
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

            for (int i = pendingGiantCrushes.Count - 1; i >= 0; i--)
            {
                PendingGiantCrush crush = pendingGiantCrushes[i];
                if (crush.Caster == null || crush.Caster.Destroyed || crush.Caster.MapHeld == null)
                {
                    pendingGiantCrushes.RemoveAt(i);
                    continue;
                }

                if (currentTick < crush.LaunchTick)
                {
                    crush.Caster.pather?.StopDead();
                    crush.Caster.rotationTracker.FaceCell(crush.Target.Cell);
                    continue;
                }

                if (!crush.Launched)
                {
                    crush.Caster.rotationTracker.FaceCell(crush.Target.Cell);
                    crush.Comp?.ApplyStartDamage(crush.Target.Cell);
                    JumpUtility.DoJump(crush.Caster, crush.Target, null, crush.VerbProps, crush.Ability, crush.Target, crush.FlyerDef);
                    crush.Launched = true;
                }

                pendingGiantCrushes.RemoveAt(i);
            }

            for (int i = pendingGodTerminates.Count - 1; i >= 0; i--)
            {
                PendingGodTerminate godTerminate = pendingGodTerminates[i];
                if (godTerminate.Caster == null || godTerminate.Caster.Destroyed || godTerminate.Caster.MapHeld == null)
                {
                    pendingGodTerminates.RemoveAt(i);
                    continue;
                }

                if (currentTick < godTerminate.DetonationTick)
                {
                    continue;
                }

                godTerminate.Comp?.ExecuteDelayedExplosion(godTerminate.Caster, godTerminate.Caster.MapHeld, godTerminate.Origin, godTerminate.Center);
                pendingGodTerminates.RemoveAt(i);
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

        public bool IsGiantCrushPending(Pawn pawn)
        {
            if (pawn == null || pendingGiantCrushes.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < pendingGiantCrushes.Count; i++)
            {
                if (pendingGiantCrushes[i].Caster == pawn && !pendingGiantCrushes[i].Launched)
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

        public void QueueGiantCrush(Pawn caster, LocalTargetInfo target, Ability ability, VerbProperties verbProps, ThingDef flyerDef)
        {
            if (caster?.MapHeld == null || !target.IsValid)
            {
                return;
            }

            GetGiantCrushLaunchTiming(out int launchDelayTicks);
            pendingGiantCrushes.Add(new PendingGiantCrush
            {
                Caster = caster,
                Target = target,
                Ability = ability,
                VerbProps = verbProps,
                FlyerDef = flyerDef,
                Comp = ability?.CompOfType<CompAbilityEffect_GiantCrush>(),
                LaunchTick = Find.TickManager.TicksGame + launchDelayTicks
            });
        }

        public void QueueGodTerminate(Pawn caster, IntVec3 origin, IntVec3 center, CompAbilityEffect_GodTerminate comp)
        {
            if (caster?.MapHeld == null || comp == null)
            {
                return;
            }

            pendingGodTerminates.Add(new PendingGodTerminate
            {
                Caster = caster,
                Origin = origin,
                Center = center,
                Comp = comp,
                DetonationTick = Find.TickManager.TicksGame + comp.DelayTicks
            });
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

        private static void GetGiantCrushLaunchTiming(out int launchDelayTicks)
        {
            ThingDef moteDef = DefDatabase<ThingDef>.GetNamedSilentFail(GiantCrushStartMoteDefName);
            CEOAnimatedMoteExtension ext = moteDef?.GetModExtension<CEOAnimatedMoteExtension>();
            int frameCount = ext?.framePaths?.Count ?? 0;
            float fps = ext?.fps ?? 0f;
            if (frameCount <= 0 || fps <= 0f)
            {
                launchDelayTicks = 7;
                return;
            }

            int launchFrameIndex = Mathf.Clamp(1, 0, frameCount - 1);
            launchDelayTicks = Mathf.Max(1, Mathf.CeilToInt((launchFrameIndex / fps) * 60f));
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

        private class PendingGiantCrush
        {
            public Pawn Caster;
            public LocalTargetInfo Target;
            public Ability Ability;
            public VerbProperties VerbProps;
            public ThingDef FlyerDef;
            public CompAbilityEffect_GiantCrush Comp;
            public int LaunchTick;
            public bool Launched;
        }

        private class PendingGodTerminate
        {
            public Pawn Caster;
            public IntVec3 Origin;
            public IntVec3 Center;
            public CompAbilityEffect_GodTerminate Comp;
            public int DetonationTick;
        }
    }
}
