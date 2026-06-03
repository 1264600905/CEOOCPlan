using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CEOOCPlan
{
    public class CEOAbilitySequenceGameComponent : GameComponent
    {
        private const int AsuraTrailMaxEmitTicks = 30;
        private const float AsuraAfterimageLifetimeBufferSeconds = 0.35f;
        private const string ExterminationSlashMoteDefName = "CEO_Mote_ExterminationSlash";
        private const string GiantCrushStartMoteDefName = "CEO_Mote_GiantCrushStart";
        private const string AsuraAfterimageMoteDefName = "CEO_Mote_AsuraAfterimage";
        private const string AstonishingInvulnerableHediffDefName = "CEO_AstonishingDeathEndInvulnerable";
        private const string SlashExHitSoundLight = "MeleeHit_BionicSlash";
        private const string SlashExHitSoundMedium = "Pawn_Melee_Punch_HitPawn";
        private const string SlashExHitSoundHeavy = "MeleeHit_BladelinkMonoSword";
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo TweenedPosField = typeof(PawnTweener).GetField("tweenedPos", Flags);
        private static readonly FieldInfo LastTickSpringPosField = typeof(PawnTweener).GetField("lastTickSpringPos", Flags);

        private readonly List<PendingExterminationSlash> pendingSlashes = new List<PendingExterminationSlash>();
        private readonly List<PendingExterminationSlashEX> pendingSlashExes = new List<PendingExterminationSlashEX>();
        private readonly List<PendingGiantCrush> pendingGiantCrushes = new List<PendingGiantCrush>();
        private readonly List<PendingGodTerminate> pendingGodTerminates = new List<PendingGodTerminate>();
        private readonly List<PendingExtendedGiantCrush> pendingExtendedGiantCrushes = new List<PendingExtendedGiantCrush>();
        private readonly List<PendingAstonishingDeathEnd> pendingAstonishingDeathEnds = new List<PendingAstonishingDeathEnd>();
        private readonly List<PendingAsuraFlash> pendingAsuraFlashes = new List<PendingAsuraFlash>();
        private readonly HashSet<int> pendingExtendedRemovalPawnIds = new HashSet<int>();

        public CEOAbilitySequenceGameComponent(Game game)
        {
        }

        public override void GameComponentTick()
        {
            int currentTick = Find.TickManager.TicksGame;
            TickExterminationSlashes(currentTick);
            TickExterminationSlashExes(currentTick);
            TickGiantCrushes(currentTick);
            TickGodTerminates(currentTick);
            TickExtendedGiantCrushes(currentTick);
            TickAstonishingDeathEnds(currentTick);
            TickAsuraFlashes(currentTick);
        }

        public bool IsExterminationSlashActive(Pawn pawn)
        {
            if (pawn == null)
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

            for (int i = 0; i < pendingSlashExes.Count; i++)
            {
                PendingExterminationSlashEX slash = pendingSlashExes[i];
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

        public void QueueExterminationSlashEX(Pawn caster, LocalTargetInfo target, CompAbilityEffect_ExterminationSlashEX comp)
        {
            if (caster?.MapHeld == null || comp == null || !target.IsValid)
            {
                return;
            }

            int currentTick = Find.TickManager.TicksGame;
            Rot4 facing = comp.ResolveFacing(target);
            pendingSlashExes.Add(new PendingExterminationSlashEX
            {
                Caster = caster,
                Comp = comp,
                PrimaryTarget = target.Pawn,
                Facing = facing,
                StartTick = currentTick,
                StageOne = BuildSlashExStage(comp, target, 0),
                StageTwo = BuildSlashExStage(comp, target, 1),
                StageThree = BuildSlashExStage(comp, target, 2),
                StageOneTick = currentTick + comp.StageOneTickOffset,
                StageTwoTick = currentTick + comp.StageTwoTickOffset,
                StageThreeTick = currentTick + comp.StageThreeTickOffset,
                StageThreeImpactTick = currentTick + comp.StageThreeTickOffset + Mathf.Max(1, (comp.ReleaseTickOffset - comp.StageThreeTickOffset) * 2 / 3),
                ReleaseTick = currentTick + comp.ReleaseTickOffset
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

        public void QueueExtendedGiantCrush(Pawn caster, Pawn victim, CompAbilityEffect_ExtendedGiantCrush comp)
        {
            if (caster?.MapHeld == null || victim == null || comp == null)
            {
                return;
            }

            Vector3 originWorld = caster.DrawPos;
            Vector3 targetWorld = victim.DrawPos;
            Vector3 direction = CompAbilityEffect_ExtendedGiantCrush.ResolveDirectionVector(originWorld, targetWorld);
            Rot4 facing = CompAbilityEffect_GiantCrush.ResolveFacing(CompAbilityEffect_ExtendedGiantCrush.ResolveDirectionCell(direction), caster.Rotation);

            pendingExtendedGiantCrushes.Add(new PendingExtendedGiantCrush
            {
                Caster = caster,
                Victim = victim,
                Comp = comp,
                StartTick = Find.TickManager.TicksGame,
                LaunchTick = Find.TickManager.TicksGame + GetGiantCrushLaunchDelayTicks(),
                Origin = caster.Position,
                OriginWorld = originWorld,
                TargetCell = victim.PositionHeld,
                TargetWorld = targetWorld,
                Direction = direction,
                Facing = facing,
                Stage = ExtendedGiantCrushStage.Start
            });
        }

        public void QueueAstonishingDeathEnd(Pawn caster, Pawn victim, CompAbilityEffect_AstonishingDeathEnd comp)
        {
            if (caster?.MapHeld == null || victim == null || comp == null)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            pendingAstonishingDeathEnds.Add(new PendingAstonishingDeathEnd
            {
                Caster = caster,
                Victim = victim,
                Comp = comp,
                NextHitTick = now + 1,
                RemainingHits = comp.HitCount,
                FinalReleaseTick = now + (comp.HitCount * comp.HitIntervalTicks) + comp.InvulnerableExtraTicks,
                LockCell = victim.PositionHeld
            });
            ApplyAstonishingInvulnerability(caster);
            victim.stances?.stunner?.StunFor(comp.StunTicks, caster, addBattleLog: false, showMote: false);
        }

        public void StartAsuraFlash(Pawn caster, IntVec3 destination)
        {
            Map map = caster?.MapHeld;
            if (caster == null || map == null || !destination.IsValid)
            {
                return;
            }

            Vector3 startPos = caster.DrawPos;
            Vector3 endPos = destination.ToVector3Shifted();
            RemovePendingAsuraFlash(caster);

            IntVec3 originCell = caster.PositionHeld;
            caster.Position = destination;
            caster.Notify_Teleported(endCurrentJob: false, resetTweenedPos: false);
            ResetAsuraTweenerToOrigin(caster, startPos);

            IntVec3 delta = destination - originCell;
            Rot4 facing = CompAbilityEffect_ExterminationSlash.ResolveFacing(delta, caster.Rotation);
            caster.rotationTracker?.FaceCell(destination + facing.FacingCell);

            float distance = (endPos - startPos).MagnitudeHorizontal();
            if (distance <= 0.001f)
            {
                return;
            }

            PendingAsuraFlash flash = new PendingAsuraFlash
            {
                Caster = caster,
                StartPos = startPos,
                EndPos = endPos,
                Facing = facing,
                BodyAngle = caster.GetPosture() == PawnPosture.Standing ? 0f : caster.Drawer?.renderer?.BodyAngle(PawnRenderFlags.None) ?? 0f,
                StartTick = Find.TickManager.TicksGame,
                Length = distance,
                Spacing = 3.9f,
                NextEmitDistance = 3.9f,
                LifetimeOverride = GetAsuraTrailLifetime(),
                EndEmitted = false
            };
            pendingAsuraFlashes.Add(flash);
            EmitAsuraAfterimageAtDistance(flash, 0f);
        }

        public bool HasPendingExtendedSequence(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            for (int i = 0; i < pendingExtendedGiantCrushes.Count; i++)
            {
                if (pendingExtendedGiantCrushes[i].Caster == pawn)
                {
                    return true;
                }
            }

            for (int i = 0; i < pendingAstonishingDeathEnds.Count; i++)
            {
                if (pendingAstonishingDeathEnds[i].Caster == pawn)
                {
                    return true;
                }
            }

            for (int i = 0; i < pendingSlashExes.Count; i++)
            {
                if (pendingSlashExes[i].Caster == pawn)
                {
                    return true;
                }
            }

            for (int i = 0; i < pendingGiantCrushes.Count; i++)
            {
                if (pendingGiantCrushes[i].Caster == pawn && PresidentExtendedAbilityUtility.ExtendedAbilityDefs.Contains(pendingGiantCrushes[i].Ability?.def))
                {
                    return true;
                }
            }

            return false;
        }

        public void MarkExtendedStateRemovalPending(Pawn pawn)
        {
            if (pawn != null)
            {
                pendingExtendedRemovalPawnIds.Add(pawn.thingIDNumber);
            }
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

        private static int GetGiantCrushLaunchDelayTicks()
        {
            GetGiantCrushLaunchTiming(out int launchDelayTicks);
            return launchDelayTicks;
        }

        private void TickAsuraFlashes(int currentTick)
        {
            for (int i = pendingAsuraFlashes.Count - 1; i >= 0; i--)
            {
                PendingAsuraFlash flash = pendingAsuraFlashes[i];
                if (flash.Caster == null || flash.Caster.Destroyed || flash.Caster.MapHeld == null)
                {
                    pendingAsuraFlashes.RemoveAt(i);
                    continue;
                }

                UpdateAsuraFlash(flash);
                if (flash.EndEmitted || currentTick - flash.StartTick > AsuraTrailMaxEmitTicks)
                {
                    pendingAsuraFlashes.RemoveAt(i);
                }
            }
        }

        private void TickExterminationSlashes(int currentTick)
        {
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
                    CompAbilityEffect_ExterminationSlash.ApplyDamage(slash.Caster, slash.Cells, slash.Targets, slash.DamageDef, slash.DamageAmount, slash.ArmorPenetration);
                    slash.DamageApplied = true;
                }

                if (slash.DamageApplied && currentTick >= slash.ReleaseTick)
                {
                    pendingSlashes.RemoveAt(i);
                    TryCompleteExtendedRemoval(slash.Caster);
                }
            }
        }

        private void TickExterminationSlashExes(int currentTick)
        {
            for (int i = pendingSlashExes.Count - 1; i >= 0; i--)
            {
                PendingExterminationSlashEX slash = pendingSlashExes[i];
                if (slash.Caster == null || slash.Caster.Destroyed || slash.Caster.MapHeld == null || slash.Comp == null)
                {
                    CEOPawnPoseController.ClearPose(slash.Caster);
                    CEOPawnPoseController.ClearPose(slash.PrimaryTarget);
                    pendingSlashExes.RemoveAt(i);
                    continue;
                }

                UpdateSlashExPose(slash, currentTick);
                UpdateSlashExVictimPose(slash, currentTick);

                if (!slash.StageOneApplied && currentTick >= slash.StageOneTick)
                {
                    ApplySlashExStage(slash, slash.StageOne, 0);
                    slash.StageOneApplied = true;
                }

                if (!slash.StageTwoApplied && currentTick >= slash.StageTwoTick)
                {
                    ApplySlashExStage(slash, slash.StageTwo, 1);
                    slash.StageTwoApplied = true;
                }

                if (!slash.StageThreeApplied && currentTick >= slash.StageThreeImpactTick)
                {
                    ApplySlashExStage(slash, slash.StageThree, 2);
                    slash.StageThreeApplied = true;
                }

                if (currentTick >= slash.ReleaseTick)
                {
                    CEOPawnPoseController.ClearPose(slash.Caster);
                    CEOPawnPoseController.ClearPose(slash.PrimaryTarget);
                    pendingSlashExes.RemoveAt(i);
                    TryCompleteExtendedRemoval(slash.Caster);
                }
            }
        }

        private void TickGiantCrushes(int currentTick)
        {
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
                TryCompleteExtendedRemoval(crush.Caster);
            }
        }

        private void TickGodTerminates(int currentTick)
        {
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
                TryCompleteExtendedRemoval(godTerminate.Caster);
            }
        }

        private void TickExtendedGiantCrushes(int currentTick)
        {
            for (int i = pendingExtendedGiantCrushes.Count - 1; i >= 0; i--)
            {
                PendingExtendedGiantCrush crush = pendingExtendedGiantCrushes[i];
                if (crush.Caster == null || crush.Caster.Destroyed || crush.Caster.MapHeld == null || crush.Comp == null)
                {
                    CleanupExtendedFlyer(crush);
                    pendingExtendedGiantCrushes.RemoveAt(i);
                    continue;
                }

                switch (crush.Stage)
                {
                    case ExtendedGiantCrushStage.Start:
                        if (currentTick < crush.LaunchTick)
                        {
                            HoldPawnFacing(crush.Caster, crush.Facing);
                            break;
                        }

                        if (!SpawnExtendedCrushFlyer(crush))
                        {
                            FinishExtendedGiantCrush(i, crush);
                            break;
                        }

                        crush.Stage = ExtendedGiantCrushStage.Flying;
                        break;

                    case ExtendedGiantCrushStage.Flying:
                        if (crush.Flyer == null || crush.Flyer.Destroyed)
                        {
                            FinishExtendedGiantCrush(i, crush);
                        }

                        break;
                }
            }
        }

        private bool SpawnExtendedCrushFlyer(PendingExtendedGiantCrush crush)
        {
            Pawn caster = crush.Caster;
            Pawn victim = crush.Victim;
            Map map = caster.MapHeld;
            CompAbilityEffect_ExtendedGiantCrush comp = crush.Comp;

            Vector3 originWorld = crush.OriginWorld;
            Vector3 targetWorld = victim != null && !victim.Destroyed ? victim.DrawPos : crush.TargetWorld;
            CompAbilityEffect_ExtendedGiantCrush.TrajectoryPlan plan = comp.BuildTrajectoryPlan(caster, map, targetWorld);

            var legs = new List<CEOExtendedCrushFlyer.FlightLeg>();

            if (!comp.ReachedPosition(originWorld, plan.approachEnd))
            {
                legs.Add(new CEOExtendedCrushFlyer.FlightLeg
                {
                    start = originWorld,
                    end = plan.approachEnd,
                    carryVictim = false,
                    onComplete = f =>
                    {
                        if (plan.reachedVictim)
                        {
                            comp.ApplyGrabImpact(caster, victim, plan.approachEnd);
                            if (plan.carryHitObstacle && !plan.hasCarry)
                            {
                                comp.ApplyExplosion(caster, caster.MapHeld, plan.carryEnd, comp.CarryDamageMultiplier, victim);
                                FleckMaker.ThrowDustPuff(plan.carryEnd, caster.MapHeld, 2.2f);
                            }
                        }
                    }
                });
            }

            if (plan.hasCarry)
            {
                legs.Add(new CEOExtendedCrushFlyer.FlightLeg
                {
                    start = plan.approachEnd,
                    end = plan.carryEnd,
                    carryVictim = true,
                    onComplete = f =>
                    {
                        comp.ApplyExplosion(caster, caster.MapHeld, plan.carryEnd, comp.CarryDamageMultiplier, victim);
                        FleckMaker.ThrowDustPuff(plan.carryEnd, caster.MapHeld, 2.2f);
                    }
                });
            }

            if (plan.hasReverse)
            {
                legs.Add(new CEOExtendedCrushFlyer.FlightLeg
                {
                    start = plan.carryEnd,
                    end = plan.reverseEnd,
                    carryVictim = true,
                    onComplete = f =>
                    {
                        comp.ApplyExplosion(caster, caster.MapHeld, plan.reverseEnd, comp.CarryDamageMultiplier, victim);
                        FleckMaker.ThrowDustPuff(plan.reverseEnd, caster.MapHeld, 2.2f);
                    }
                });
            }

            if (legs.Count == 0)
            {
                return false;
            }

            Rot4 rotation = crush.Facing;
            CEOExtendedCrushFlyer flyer = CEOExtendedCrushFlyer.Create(caster, victim, comp, map,
                legs, rotation);
            if (flyer == null)
            {
                return false;
            }

            GenSpawn.Spawn(flyer, caster.Position, map);
            crush.Flyer = flyer;
            victim?.stances?.stunner?.StunFor(300, caster, addBattleLog: false, showMote: false);
            return true;
        }

        private static void CleanupExtendedFlyer(PendingExtendedGiantCrush crush)
        {
            if (crush?.Flyer != null && !crush.Flyer.Destroyed)
            {
                crush.Flyer.Destroy();
            }
        }

        private void TickAstonishingDeathEnds(int currentTick)
        {
            for (int i = pendingAstonishingDeathEnds.Count - 1; i >= 0; i--)
            {
                PendingAstonishingDeathEnd sequence = pendingAstonishingDeathEnds[i];
                if (sequence.Caster == null || sequence.Caster.Destroyed || sequence.Caster.MapHeld == null || sequence.Comp == null)
                {
                    CleanupAstonishing(sequence.Caster);
                    pendingAstonishingDeathEnds.RemoveAt(i);
                    continue;
                }

                Pawn victim = sequence.Victim;
                if (victim != null && !victim.Destroyed && victim.Spawned)
                {
                    sequence.LockCell = victim.PositionHeld;
                    victim.stances?.stunner?.StunFor(sequence.Comp.StunTicks, sequence.Caster, addBattleLog: false, showMote: false);
                }

                if (!sequence.FinalStrikeDone && sequence.RemainingHits > 0 && currentTick >= sequence.NextHitTick)
                {
                    IntVec3 strikeCell = ResolveStrikeCell(sequence);
                    sequence.Caster.SetPositionDirect(strikeCell);
                    sequence.Caster.Notify_Teleported(endCurrentJob: false);
                    sequence.Caster.rotationTracker.FaceCell(sequence.LockCell);
                    sequence.Comp.ApplyHit(sequence.Caster, victim, strikeCell);
                    sequence.RemainingHits--;
                    sequence.NextHitTick = currentTick + sequence.Comp.HitIntervalTicks;

                    if (sequence.RemainingHits <= 0)
                    {
                        sequence.FinalStrikeDone = true;
                        if (victim != null && !victim.Destroyed)
                        {
                            sequence.Comp.ApplyFinalStrike(sequence.Caster, victim);
                        }
                    }
                }

                if (sequence.FinalStrikeDone && currentTick >= sequence.FinalReleaseTick)
                {
                    CleanupAstonishing(sequence.Caster);
                    pendingAstonishingDeathEnds.RemoveAt(i);
                    TryCompleteExtendedRemoval(sequence.Caster);
                }
            }
        }

        private static void HoldPawnFacing(Pawn pawn, Rot4 facing)
        {
            pawn.pather?.StopDead();
            pawn.rotationTracker.FaceCell(pawn.Position + facing.FacingCell);
        }

        private void UpdateAsuraFlash(PendingAsuraFlash flash)
        {
            Vector3 leadPos = flash.Caster.Drawer?.tweener?.TweenedPos ?? flash.Caster.DrawPos;
            float leadDistance = Mathf.Min(GetProjectedTrailDistance(flash, leadPos), flash.Length);
            float maxEmitDistance = Mathf.Max(0f, Mathf.Min(leadDistance - 0.02f, flash.Length));
            while (flash.NextEmitDistance <= maxEmitDistance + 0.0001f)
            {
                EmitAsuraAfterimageAtDistance(flash, flash.NextEmitDistance);
                flash.NextEmitDistance += flash.Spacing;
            }

            if (!flash.EndEmitted && leadDistance >= flash.Length - 0.001f)
            {
                EmitAsuraAfterimageAtDistance(flash, flash.Length);
                flash.EndEmitted = true;
            }
        }

        private void EmitAsuraAfterimageAtDistance(PendingAsuraFlash flash, float distanceAlongTrail)
        {
            Pawn caster = flash.Caster;
            Map map = caster?.MapHeld;
            if (caster == null || map == null)
            {
                return;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(AsuraAfterimageMoteDefName);
            if (def == null)
            {
                return;
            }

            float progress = flash.Length <= 0.001f ? 0f : Mathf.Clamp01(distanceAlongTrail / flash.Length);
            Vector3 position = Vector3.Lerp(flash.StartPos, flash.EndPos, progress);
            if (!position.ShouldSpawnMotesAt(map))
            {
                return;
            }

            Mote_AsuraAfterimage mote = (Mote_AsuraAfterimage)ThingMaker.MakeThing(def);
            mote.exactPosition = position;
            mote.Scale = 1.05f;
            mote.exactRotation = (flash.EndPos - flash.StartPos).AngleFlat();
            mote.instanceColor = new Color(1f, 1f, 1f, 1f);
            mote.solidTimeOverride = 0f;
            mote.lifespanOverride = flash.LifetimeOverride;
            mote.SetupFromPawn(caster, flash.Facing, flash.BodyAngle, progress);
            GenSpawn.Spawn(mote, position.ToIntVec3(), map);
        }

        private static float GetAsuraTrailLifetime()
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(AsuraAfterimageMoteDefName);
            float fadeInTime = def?.mote?.fadeInTime ?? 0f;
            float fadeOutTime = def?.mote?.fadeOutTime ?? 0f;
            float trailEmitWindow = AsuraTrailMaxEmitTicks / 60f;
            return trailEmitWindow + fadeInTime + fadeOutTime + AsuraAfterimageLifetimeBufferSeconds;
        }

        private static float GetProjectedTrailDistance(PendingAsuraFlash flash, Vector3 worldPos)
        {
            Vector2 trailVector = new Vector2(flash.EndPos.x - flash.StartPos.x, flash.EndPos.z - flash.StartPos.z);
            float length = trailVector.magnitude;
            if (length <= 0.001f)
            {
                return 0f;
            }

            Vector2 offset = new Vector2(worldPos.x - flash.StartPos.x, worldPos.z - flash.StartPos.z);
            return Mathf.Clamp(Vector2.Dot(offset, trailVector / length), 0f, flash.Length);
        }

        private static void ResetAsuraTweenerToOrigin(Pawn pawn, Vector3 originWorld)
        {
            PawnTweener tweener = pawn?.Drawer?.tweener;
            if (tweener == null || TweenedPosField == null)
            {
                return;
            }

            TweenedPosField.SetValue(tweener, originWorld);
            LastTickSpringPosField?.SetValue(tweener, originWorld);
        }

        private void RemovePendingAsuraFlash(Pawn caster)
        {
            for (int i = pendingAsuraFlashes.Count - 1; i >= 0; i--)
            {
                if (pendingAsuraFlashes[i].Caster == caster)
                {
                    pendingAsuraFlashes.RemoveAt(i);
                }
            }
        }

        private void FinishExtendedGiantCrush(int index, PendingExtendedGiantCrush crush)
        {
            CleanupExtendedFlyer(crush);

            if (crush.Caster != null && crush.Caster.Spawned)
            {
                crush.Caster.rotationTracker.FaceCell(crush.Caster.Position + crush.Facing.FacingCell);
            }

            pendingExtendedGiantCrushes.RemoveAt(index);
            TryCompleteExtendedRemoval(crush.Caster);
        }

        private static PendingSlashExStage BuildSlashExStage(CompAbilityEffect_ExterminationSlashEX comp, LocalTargetInfo target, int stageIndex)
        {
            AbilityDamageProfile damageProfile = comp.ResolveStageDamageProfile(stageIndex);
            List<IntVec3> cells = comp.BuildStageCells(target, stageIndex);
            return new PendingSlashExStage
            {
                Cells = cells,
                Targets = comp.CollectStageTargets(cells),
                DamageDef = damageProfile.DamageDef,
                DamageAmount = damageProfile.DamageAmount,
                ArmorPenetration = damageProfile.ArmorPenetration
            };
        }

        private static void ApplySlashExStage(PendingExterminationSlashEX slash, PendingSlashExStage stage, int stageIndex)
        {
            slash.Comp.SpawnStageEffect(slash.Caster, stageIndex, slash.Facing);
            IntVec3 impactCenter = ResolveSlashExImpactCenter(slash, stage, stageIndex);
            PlaySlashExHitFeedback(slash.Caster.MapHeld, impactCenter, stageIndex);
            CompAbilityEffect_ExterminationSlash.ApplyDamage(slash.Caster, stage.Cells, stage.Targets, stage.DamageDef, stage.DamageAmount, stage.ArmorPenetration);
            ApplySlashExVictimReaction(slash, stage, stageIndex);
        }

        private static IntVec3 ResolveSlashExImpactCenter(PendingExterminationSlashEX slash, PendingSlashExStage stage, int stageIndex)
        {
            if (stageIndex == 1)
            {
                IntVec3 secondImpactCenter = ResolveSlashExSecondImpactCenter(slash);
                if (secondImpactCenter.IsValid)
                {
                    return secondImpactCenter;
                }
            }

            if (stage?.Targets != null)
            {
                for (int i = 0; i < stage.Targets.Count; i++)
                {
                    Thing thing = stage.Targets[i];
                    if (thing != null && thing.Spawned)
                    {
                        return thing.Position;
                    }
                }
            }

            if (stage?.Cells != null && stage.Cells.Count > 0)
            {
                return stage.Cells[stage.Cells.Count / 2];
            }

            return slash?.Caster?.Position ?? IntVec3.Invalid;
        }

        private static IntVec3 ResolveSlashExSecondImpactCenter(PendingExterminationSlashEX slash)
        {
            Pawn caster = slash?.Caster;
            Map map = caster?.MapHeld;
            if (caster == null || map == null)
            {
                return IntVec3.Invalid;
            }

            IntVec3 center = caster.Position + slash.Facing.FacingCell;
            if (center.InBounds(map))
            {
                return center;
            }

            return caster.Position;
        }

        private static void UpdateSlashExPose(PendingExterminationSlashEX slash, int currentTick)
        {
            CEOPawnPoseController.Pose pose = default;
            Rot4 facing = slash.Facing;
            float stageOneAngle = ResolveSlashExAngle(facing, -15f);
            float stageTwoAngle = ResolveSlashExAngle(facing, -30f);
            float stageThreeAngle = ResolveSlashExAngle(facing, 360f);

            if (currentTick < slash.StageOneTick)
            {
                int totalTicks = Mathf.Max(1, slash.StageOneTick - slash.StartTick);
                int localTick = Mathf.Max(0, currentTick - slash.StartTick);
                float progress = Mathf.Clamp01((float)localTick / totalTicks);
                float snap = EaseOutCubic(progress);
                float recoil = Mathf.Clamp01((float)localTick / Mathf.Max(1, totalTicks - 3));
                pose.horizontalOffset = CEOPawnPoseController.ResolveHorizontalOffset(facing, Mathf.Lerp(-0.04f, 0.22f, snap));
                pose.altitudeOffset = Mathf.Lerp(0f, 0.3f, Mathf.Sin(snap * Mathf.PI * 0.92f));
                pose.bodyAngle = Mathf.Lerp(ResolveSlashExAngle(facing, 8f), stageOneAngle, recoil);

                if (progress > 0.82f)
                {
                    float settle = (progress - 0.82f) / 0.18f;
                    pose.horizontalOffset += CEOPawnPoseController.ResolveHorizontalOffset(facing, 0f, Mathf.Sin(settle * Mathf.PI) * 0.015f);
                    pose.bodyAngle = Mathf.Lerp(stageOneAngle, ResolveSlashExAngle(facing, -8f), settle);
                }
            }
            else if (currentTick < slash.StageTwoTick)
            {
                int totalTicks = Mathf.Max(1, slash.StageTwoTick - slash.StageOneTick);
                int localTick = Mathf.Max(0, currentTick - slash.StageOneTick);
                float progress = Mathf.Clamp01((float)localTick / totalTicks);
                float slashBurst = EaseOutBack(progress);
                float hoverShake = Mathf.Sin(localTick * 0.85f) * (1f - progress) * 0.012f;
                float hoverTwist = Mathf.Sin(localTick * 1.1f) * 0.01f;
                pose.horizontalOffset = CEOPawnPoseController.ResolveHorizontalOffset(facing, Mathf.Lerp(0.18f, 0.28f, slashBurst), hoverShake + hoverTwist);
                pose.altitudeOffset = Mathf.Lerp(0.27f, 0.34f, Mathf.Sin(progress * Mathf.PI));
                pose.bodyAngle = Mathf.Lerp(ResolveSlashExAngle(facing, -6f), stageTwoAngle, slashBurst);
            }
            else if (currentTick < slash.StageThreeTick)
            {
                int totalTicks = Mathf.Max(1, slash.StageThreeTick - slash.StageTwoTick);
                int localTick = Mathf.Max(0, currentTick - slash.StageTwoTick);
                float progress = Mathf.Clamp01((float)localTick / totalTicks);
                float preload = EaseInOutQuad(progress);
                float pulse = Mathf.Sin(progress * Mathf.PI * 2f) * 0.018f;
                pose.horizontalOffset = CEOPawnPoseController.ResolveHorizontalOffset(facing, Mathf.Lerp(0.12f, 0.06f, preload), pulse);
                pose.altitudeOffset = Mathf.Lerp(0.32f, 0.26f, preload);
                pose.bodyAngle = Mathf.Lerp(stageTwoAngle, ResolveSlashExAngle(facing, -42f), preload);
            }
            else
            {
                int spinTicks = Mathf.Max(1, slash.ReleaseTick - slash.StageThreeTick);
                float progress = Mathf.Clamp01((float)(currentTick - slash.StageThreeTick) / spinTicks);
                float visibleSpin = EaseInOutQuad(progress);
                float finishBurst = EaseInCubic(progress);
                pose.horizontalOffset = CEOPawnPoseController.ResolveHorizontalOffset(
                    facing,
                    Mathf.Lerp(0.06f, 0.16f, visibleSpin),
                    Mathf.Sin(progress * Mathf.PI * 2.6f) * 0.022f * (1f - progress * 0.45f));
                pose.altitudeOffset = Mathf.Lerp(0.26f, 0f, EaseInOutQuad(progress));
                float angleProgress = Mathf.Lerp(visibleSpin * 0.78f, 1f, finishBurst * 0.22f);
                pose.bodyAngle = Mathf.Lerp(ResolveSlashExAngle(facing, -42f), stageThreeAngle, angleProgress);

                if (currentTick >= slash.StageThreeImpactTick)
                {
                    float impactPhase = Mathf.Clamp01((float)(currentTick - slash.StageThreeImpactTick) / Mathf.Max(1, slash.ReleaseTick - slash.StageThreeImpactTick));
                    pose.horizontalOffset += CEOPawnPoseController.ResolveHorizontalOffset(facing, 0f, Mathf.Sin(impactPhase * Mathf.PI * 7f) * 0.014f * (1f - impactPhase));
                }
            }

            CEOPawnPoseController.SetPose(slash.Caster, pose, slash.ReleaseTick);
            LogUtil.Message("SlashEXPose", $"{slash.Caster.LabelShortCap} tick={currentTick} angle={pose.bodyAngle:F1} alt={pose.altitudeOffset:F2} offset=({pose.horizontalOffset.x:F2},{pose.horizontalOffset.z:F2})");
            slash.Caster.pather?.StopDead();
            slash.Caster.rotationTracker?.FaceCell(slash.Caster.Position + facing.FacingCell);
        }

        private static float ResolveSlashExAngle(Rot4 facing, float angle)
        {
            return facing == Rot4.West ? -angle : angle;
        }

        private static void UpdateSlashExVictimPose(PendingExterminationSlashEX slash, int currentTick)
        {
            Pawn victim = slash.PrimaryTarget;
            if (victim == null || victim.Destroyed || !victim.Spawned || victim.MapHeld == null || slash.StageThreeApplied)
            {
                return;
            }

            if (!slash.StageTwoApplied && !slash.StageOneApplied)
            {
                return;
            }

            int hitTick = slash.StageTwoApplied ? slash.StageTwoTick : slash.StageOneTick;
            int endTick = slash.StageThreeImpactTick;
            int localTick = Mathf.Max(0, currentTick - hitTick);
            float decay = 1f - Mathf.Clamp01((float)localTick / Mathf.Max(1, endTick - hitTick));
            float baseNorth = slash.StageTwoApplied ? 0.75f : 0.5f;
            float baseAltitude = slash.StageTwoApplied ? 0.12f : 0.08f;
            float forwardShake = Mathf.Sin(localTick * 1.6f) * 0.035f * decay;
            float sidewaysShake = Mathf.Sin(localTick * 2.7f) * 0.04f * decay;
            float altitudeShake = Mathf.Abs(Mathf.Sin(localTick * 2.2f)) * 0.022f * decay;

            CEOPawnPoseController.Pose pose = default;
            pose.horizontalOffset = CEOPawnPoseController.ResolveHorizontalOffset(Rot4.North, baseNorth + forwardShake, sidewaysShake);
            pose.altitudeOffset = baseAltitude + altitudeShake;
            pose.bodyAngle = sidewaysShake * 55f;
            CEOPawnPoseController.SetPose(victim, pose, slash.ReleaseTick);
        }

        private static void PlaySlashExHitFeedback(Map map, IntVec3 impactCenter, int stageIndex)
        {
            if (map == null || !impactCenter.IsValid)
            {
                return;
            }

            float shockwaveScale;
            float shakeAmount;
            int shakeLength;
            string soundDefName;
            switch (stageIndex)
            {
                case 0:
                    shockwaveScale = 0.55f;
                    shakeAmount = 0.05f;
                    shakeLength = 6;
                    soundDefName = SlashExHitSoundLight;
                    break;
                case 1:
                    shockwaveScale = 0.72f;
                    shakeAmount = 0.08f;
                    shakeLength = 8;
                    soundDefName = SlashExHitSoundMedium;
                    break;
                default:
                    shockwaveScale = 0.95f;
                    shakeAmount = 0.13f;
                    shakeLength = 12;
                    soundDefName = SlashExHitSoundHeavy;
                    break;
            }

            CompAbilityEffectUtility.SpawnShockwave(map, impactCenter, shockwaveScale);
            Find.CameraDriver?.shaker.DoShake(shakeAmount, shakeLength);
            DefDatabase<SoundDef>.GetNamedSilentFail(soundDefName)?.PlayOneShot(new TargetInfo(impactCenter, map));
        }

        private static void ApplySlashExVictimReaction(PendingExterminationSlashEX slash, PendingSlashExStage stage, int stageIndex)
        {
            Pawn victim = slash.PrimaryTarget;
            if (victim == null || victim.Destroyed || !victim.Spawned || victim.MapHeld == null || !WasSlashExVictimHit(victim, stage))
            {
                return;
            }

            switch (stageIndex)
            {
                case 0:
                    SetSlashExVictimPose(victim, 0.5f, 0.08f, slash.ReleaseTick);
                    victim.stances?.stunner?.StunFor(10, slash.Caster, addBattleLog: false, showMote: false);
                    break;
                case 1:
                    SetSlashExVictimPose(victim, 0.75f, 0.12f, slash.ReleaseTick);
                    victim.stances?.stunner?.StunFor(12, slash.Caster, addBattleLog: false, showMote: false);
                    break;
                default:
                    CEOPawnPoseController.ClearPose(victim);
                    LaunchSlashExVictim(victim, slash.Facing, 2f);
                    break;
            }
        }

        private static bool WasSlashExVictimHit(Pawn victim, PendingSlashExStage stage)
        {
            if (victim == null || stage == null)
            {
                return false;
            }

            if (stage.Targets != null)
            {
                for (int i = 0; i < stage.Targets.Count; i++)
                {
                    if (stage.Targets[i] == victim)
                    {
                        return true;
                    }
                }
            }

            return stage.Cells != null && stage.Cells.Contains(victim.PositionHeld);
        }

        private static void SetSlashExVictimPose(Pawn victim, float northOffset, float altitudeOffset, int expireTick)
        {
            CEOPawnPoseController.Pose pose = default;
            pose.horizontalOffset = CEOPawnPoseController.ResolveHorizontalOffset(Rot4.North, northOffset);
            pose.altitudeOffset = altitudeOffset;
            CEOPawnPoseController.SetPose(victim, pose, expireTick);
        }

        private static void LaunchSlashExVictim(Pawn victim, Rot4 facing, float northOffset)
        {
            if (victim == null || victim.MapHeld == null)
            {
                return;
            }

            Map map = victim.MapHeld;
            IntVec3 destination = ResolveSlashExKnockbackDestination(victim, facing, 2);
            if (destination == victim.PositionHeld)
            {
                return;
            }

            ThingDef flyerDef = DefDatabase<ThingDef>.GetNamedSilentFail("CEO_GiantCrushVictimFlyer");
            Vector3 startVec = victim.TrueCenter() + CEOPawnPoseController.ResolveHorizontalOffset(Rot4.North, northOffset);
            CEOImpactPawnFlyer flyer = CEOImpactPawnFlyer.MakeFlyer(flyerDef, victim, destination, null, startVec);
            if (flyer != null)
            {
                GenSpawn.Spawn(flyer, victim.PositionHeld, map);
            }
        }

        private static IntVec3 ResolveSlashExKnockbackDestination(Pawn victim, Rot4 facing, int distance)
        {
            IntVec3 destination = victim.PositionHeld;
            Map map = victim.MapHeld;
            if (map == null)
            {
                return destination;
            }

            for (int i = 0; i < distance; i++)
            {
                IntVec3 next = destination + facing.FacingCell;
                if (!next.InBounds(map) || !next.Walkable(map) || next.Impassable(map) || next.GetFirstPawn(map) != null)
                {
                    break;
                }

                destination = next;
            }

            return destination;
        }

        private static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private static float EaseInCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        private static float EaseInOutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
        }

        private static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private static IntVec3 ResolveStrikeCell(PendingAstonishingDeathEnd sequence)
        {
            Map map = sequence.Caster.MapHeld;
            if (map == null)
            {
                return sequence.Caster.Position;
            }

            List<IntVec3> candidates = new List<IntVec3>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(sequence.LockCell, sequence.Comp.HitRadius, useCenter: false))
            {
                if (!cell.InBounds(map) || !cell.Standable(map))
                {
                    continue;
                }

                if (cell.GetFirstPawn(map) != null && cell != sequence.Caster.Position)
                {
                    continue;
                }

                candidates.Add(cell);
            }

            if (candidates.Count == 0)
            {
                return CellFinder.RandomClosewalkCellNear(sequence.LockCell, map, 1);
            }

            return candidates.RandomElement();
        }

        private static void ApplyAstonishingInvulnerability(Pawn pawn)
        {
            if (pawn?.health == null)
            {
                return;
            }

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(AstonishingInvulnerableHediffDefName);
            if (def == null || pawn.health.hediffSet.GetFirstHediffOfDef(def) != null)
            {
                return;
            }

            pawn.health.AddHediff(HediffMaker.MakeHediff(def, pawn));
        }

        private void CleanupAstonishing(Pawn caster)
        {
            if (caster?.health == null)
            {
                return;
            }

            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(AstonishingInvulnerableHediffDefName);
            Hediff hediff = caster.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff != null)
            {
                caster.health.RemoveHediff(hediff);
            }
        }

        private void TryCompleteExtendedRemoval(Pawn pawn)
        {
            if (pawn == null || !pendingExtendedRemovalPawnIds.Contains(pawn.thingIDNumber))
            {
                return;
            }

            if (HasPendingExtendedSequence(pawn))
            {
                return;
            }

            pendingExtendedRemovalPawnIds.Remove(pawn.thingIDNumber);
            PresidentExtendedAbilityUtility.CompletePendingRemoval(pawn);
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

        private class PendingExterminationSlashEX
        {
            public Pawn Caster;
            public CompAbilityEffect_ExterminationSlashEX Comp;
            public Pawn PrimaryTarget;
            public Rot4 Facing;
            public int StartTick;
            public PendingSlashExStage StageOne;
            public PendingSlashExStage StageTwo;
            public PendingSlashExStage StageThree;
            public int StageOneTick;
            public int StageTwoTick;
            public int StageThreeTick;
            public int StageThreeImpactTick;
            public int ReleaseTick;
            public bool StageOneApplied;
            public bool StageTwoApplied;
            public bool StageThreeApplied;
        }

        private class PendingSlashExStage
        {
            public List<IntVec3> Cells;
            public List<Thing> Targets;
            public DamageDef DamageDef;
            public int DamageAmount;
            public float ArmorPenetration;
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

        private class PendingExtendedGiantCrush
        {
            public Pawn Caster;
            public Pawn Victim;
            public CompAbilityEffect_ExtendedGiantCrush Comp;
            public int StartTick;
            public int LaunchTick;
            public IntVec3 Origin;
            public Vector3 OriginWorld;
            public IntVec3 TargetCell;
            public Vector3 TargetWorld;
            public Vector3 Direction;
            public Rot4 Facing;
            public ExtendedGiantCrushStage Stage;
            public CEOExtendedCrushFlyer Flyer;
        }

        private class PendingAstonishingDeathEnd
        {
            public Pawn Caster;
            public Pawn Victim;
            public CompAbilityEffect_AstonishingDeathEnd Comp;
            public int NextHitTick;
            public int RemainingHits;
            public int FinalReleaseTick;
            public IntVec3 LockCell;
            public bool FinalStrikeDone;
        }

        private class PendingAsuraFlash
        {
            public Pawn Caster;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public Rot4 Facing;
            public float BodyAngle;
            public int StartTick;
            public float Length;
            public float Spacing;
            public float NextEmitDistance;
            public float LifetimeOverride;
            public bool EndEmitted;
        }

        private enum ExtendedGiantCrushStage
        {
            Start,
            Flying
        }
    }
}
