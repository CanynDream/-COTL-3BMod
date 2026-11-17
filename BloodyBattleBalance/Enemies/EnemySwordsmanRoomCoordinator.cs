using BloodyBattleBalance.GameModes;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySwordsmanRoomCoordinator
    {
        private const int MaximumChargeReservations = 1;
        private const int MaximumConcurrentOpportunities = 2;
        private const float RoomRefreshInterval = 0.2f;
        private const float MonitorInterval = 0.25f;
        private const float MinimumReserveDistance = 4.5f;
        private const float MaximumReserveDistance = 6.5f;
        private const float HandoffDelay = 0.35f;
        private const float PersonalAttackCooldown = 1.2f;
        private const float PendingRequestTimeout = 3f;
        private const float AttackLeaseTimeout = 12f;
        private const float AttackStartGrace = 0.75f;
        private const float StalledActionTimeout = 2f;
        private const float UncommittedChaseTimeout = 1.75f;
        private const float OpportunityCooldown = 2.5f;
        private const float OpportunityStagger = 0.3f;
        private const float OpportunityCommitTimeout = 1.1f;
        private const float OpportunityRearmBuffer = 0.5f;
        private const float PursuitSpeedMultiplier = 1.5f;
        private const float FallbackRoomRadius = 18f;

        private static readonly Dictionary<GameObject, RoomState> RoomStates =
            new Dictionary<GameObject, RoomState>();

        private static readonly RoomState FallbackRoomState =
            new RoomState(null, false);

        private static readonly ConditionalWeakTable<EnemySwordsman, AttackHolder>
            Holders =
                new ConditionalWeakTable<EnemySwordsman, AttackHolder>();

        private static readonly ConditionalWeakTable<EnemySwordsman, FormationLogState>
            FormationLogStates =
                new ConditionalWeakTable<EnemySwordsman, FormationLogState>();

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(typeof(EnemySwordsman), "TargetObject");

        private static readonly FieldInfo SwordsmanStateField =
            AccessTools.Field(typeof(EnemySwordsman), "MyState");

        private static readonly FieldInfo AttackDelayField =
            AccessTools.Field(typeof(EnemySwordsman), "AttackDelay");

        private static readonly FieldInfo MaxAttackDelayField =
            AccessTools.Field(typeof(EnemySwordsman), "MaxAttackDelay");

        private static readonly FieldInfo RepathTimerField =
            AccessTools.Field(typeof(EnemySwordsman), "RepathTimer");

        private static readonly MethodInfo WaitForTargetMethod =
            AccessTools.Method(typeof(EnemySwordsman), "WaitForTarget");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            ResetRoomStates();
            Plugin.DebugLog(
                "[3B34.0] EnemySwordsman rotation duel initialized: " +
                $"maximumReservations={MaximumChargeReservations}, " +
                $"maximumOpportunities={MaximumConcurrentOpportunities}, " +
                $"reserveDistance={MinimumReserveDistance:F1}-" +
                $"{MaximumReserveDistance:F1}, " +
                $"fallbackHandoff={HandoffDelay:F2}s, " +
                $"chaseTimeout={UncommittedChaseTimeout:F2}s, " +
                $"opportunityCommitTimeout={OpportunityCommitTimeout:F2}s, " +
                $"opportunityCooldown={OpportunityCooldown:F1}s, " +
                $"pursuitSpeed={PursuitSpeedMultiplier:F1}x, " +
                "openRotation=SignPostAttack.");
        }

        internal static void Shutdown()
        {
            ResetRoomStates();
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ResetRoomStates();
            }
        }

        internal static IEnumerator RunAttack(
            EnemySwordsman swordsman,
            IEnumerator original)
        {
            if (original == null)
            {
                yield break;
            }

            if (!IsEnabled ||
                !IsCoordinatedSwordsman(swordsman))
            {
                yield return original;
                yield break;
            }

            var lease = RequestAttack(swordsman);
            if (lease == null)
            {
                try
                {
                    ApplyPursuitSpeed(swordsman);
                    while (original.MoveNext())
                    {
                        StopPursuitSpeedAtWindup(swordsman);
                        yield return original.Current;
                    }
                }
                finally
                {
                    StopPursuitSpeed(swordsman);
                }

                yield break;
            }

            var runNative = false;
            while (!lease.Granted)
            {
                if (!IsEnabled)
                {
                    CancelAttack(lease);
                    runNative = true;
                    break;
                }

                if (!IsLeaseUsable(lease))
                {
                    CancelAttack(lease);
                    RestartTargeting(swordsman);
                    yield break;
                }

                if (Time.unscaledTime - lease.RequestedAt >=
                    PendingRequestTimeout)
                {
                    Debug.LogWarning(
                        "[3B34.0] Attack request timed out: " +
                        $"swordsman={swordsman.name}, " +
                        $"pending={Time.unscaledTime - lease.RequestedAt:F2}s.");
                    CancelAttack(lease);
                    RestartTargeting(swordsman);
                    yield break;
                }

                IsLeaseGranted(lease);
                yield return null;
            }

            if (runNative)
            {
                yield return original;
                yield break;
            }

            try
            {
                if (!lease.Opportunity)
                {
                    ApplyPursuitSpeed(swordsman);
                }

                while (original.MoveNext())
                {
                    CommitAtWindup(lease);
                    if (lease.Opportunity || lease.Committed)
                    {
                        StopPursuitSpeed(swordsman);
                    }

                    yield return original.Current;
                }
            }
            finally
            {
                StopPursuitSpeed(swordsman);
                ReleaseAttack(lease);
            }
        }

        private static AttackLease RequestAttack(
            EnemySwordsman swordsman)
        {
            if (!IsEnabled || !IsCoordinatedSwordsman(swordsman))
            {
                return null;
            }

            var room = GetRoomState(swordsman);
            room.RefreshSwordsmen(swordsman, false);
            if (room.Swordsmen.Count < 2)
            {
                return null;
            }

            var holder = Holders.GetOrCreateValue(swordsman);
            if (holder.Current != null &&
                !holder.Current.Released &&
                !holder.Current.Cancelled)
            {
                return holder.Current;
            }

            var target = GetTarget(swordsman);
            if (target == null)
            {
                return null;
            }

            AttackLease opportunity;
            if (TryCreateOpportunityAttack(
                    swordsman,
                    room,
                    target,
                    out opportunity))
            {
                return opportunity;
            }

            var lease = new AttackLease(swordsman, room, target);
            holder.Current = lease;
            holder.OpportunityArmed = false;
            room.Pending.Add(lease);
            room.Update(swordsman);
            Plugin.DebugLog(
                "[3B34.0] Attack requested: " +
                $"swordsman={swordsman.name}, " +
                $"roomSwordsmen={room.Swordsmen.Count}, " +
                $"granted={lease.Granted}, " +
                $"reserved={room.CountReservations()}/" +
                $"{MaximumChargeReservations}, " +
                $"committed={room.CountCommitted()}.");
            return lease;
        }

        private static bool IsLeaseGranted(AttackLease lease)
        {
            if (!IsLeaseUsable(lease))
            {
                CancelAttack(lease);
                return false;
            }

            lease.Room.Update(lease.Swordsman);
            return lease.Granted;
        }

        private static bool IsLeaseUsable(AttackLease lease)
        {
            return lease != null &&
                !lease.Released &&
                !lease.Cancelled &&
                IsEnabled &&
                IsCoordinatedSwordsman(lease.Swordsman) &&
                lease.Room == GetRoomState(lease.Swordsman) &&
                GetTarget(lease.Swordsman) == lease.Target;
        }

        private static void ReleaseAttack(AttackLease lease)
        {
            EndAttack(lease, true);
        }

        private static void CancelAttack(AttackLease lease)
        {
            EndAttack(lease, false);
        }

        private static void EndAttack(
            AttackLease lease,
            bool completed)
        {
            if (lease == null || lease.Released || lease.Cancelled)
            {
                return;
            }

            StopPursuitSpeed(lease.Swordsman);
            lease.Granted = false;
            lease.Released = completed;
            lease.Cancelled = !completed;
            lease.Room.Remove(lease);

            if (lease.Swordsman != null)
            {
                var holder = Holders.GetOrCreateValue(lease.Swordsman);
                if (holder.Current == lease)
                {
                    holder.Current = null;
                    holder.CooldownUntil =
                        Time.time + PersonalAttackCooldown;
                    if (lease.Opportunity)
                    {
                        holder.OpportunityArmed = false;
                        holder.OpportunityCooldownUntil =
                            Mathf.Max(
                                holder.OpportunityCooldownUntil,
                                Time.unscaledTime +
                                OpportunityCooldown);
                    }
                }
            }

            if (!lease.Opportunity &&
                lease.GrantedAt > 0f)
            {
                lease.Room.NextAttackTime =
                    Time.time + HandoffDelay;
            }

            Plugin.DebugLog(
                $"[3B34.0] Attack {(completed ? "completed" : "cancelled")}: " +
                $"swordsman={(lease.Swordsman != null ? lease.Swordsman.name : "<none>")}, " +
                $"kind={(lease.Opportunity ? "opportunity" : "pursuit")}, " +
                $"handoff={(lease.Opportunity ? "none" : $"{HandoffDelay:F2}s")}, " +
                $"personalCooldown={PersonalAttackCooldown:F1}s.");
        }

        private static bool TryGetFormationPoint(
            EnemySwordsman swordsman,
            Vector3 original,
            out Vector3 formation)
        {
            formation = original;
            if (!IsEnabled ||
                !IsCoordinatedSwordsman(swordsman))
            {
                return false;
            }

            var target = GetTarget(swordsman);
            if (target == null)
            {
                return false;
            }

            var room = GetRoomState(swordsman);
            room.RefreshSwordsmen(swordsman, false);
            if (room.Swordsmen.Count < 2)
            {
                return false;
            }

            var active = room.GetReservedSwordsman();
            if (active == swordsman)
            {
                return false;
            }

            var index = room.Swordsmen.IndexOf(swordsman);
            if (index <= 0)
            {
                return false;
            }

            var targetPosition = target.transform.position;
            var averageDirection = Vector3.zero;
            for (var memberIndex = 0;
                 memberIndex < room.Swordsmen.Count;
                 memberIndex++)
            {
                var member = room.Swordsmen[memberIndex];
                if (member == null ||
                    !IsCoordinatedSwordsman(member))
                {
                    continue;
                }

                var delta = member.transform.position - targetPosition;
                delta.z = 0f;
                if (delta.sqrMagnitude > 0.001f)
                {
                    averageDirection += delta.normalized;
                }
            }

            if (averageDirection.sqrMagnitude < 0.001f)
            {
                averageDirection = Vector3.right;
            }

            var baseAngle = Mathf.Atan2(
                averageDirection.y,
                averageDirection.x) * Mathf.Rad2Deg;
            var reserveCount = room.Swordsmen.Count - 1;
            var reserveIndex = index - 1;
            var separation = Mathf.Clamp(
                180f / Mathf.Max(1, reserveCount - 1),
                40f,
                75f);
            var centeredIndex =
                reserveIndex - (reserveCount - 1) * 0.5f;
            var desiredAngle = baseAngle + centeredIndex * separation;
            var distance = Mathf.Clamp(
                swordsman.MaintainTargetDistance + 1f,
                MinimumReserveDistance,
                MaximumReserveDistance);
            var offsets = new[] { 0f, -20f, 20f, -40f, 40f, -65f, 65f };

            for (var offsetIndex = 0;
                 offsetIndex < offsets.Length;
                 offsetIndex++)
            {
                var angle =
                    (desiredAngle + offsets[offsetIndex]) *
                    Mathf.Deg2Rad;
                var candidate = targetPosition + new Vector3(
                    Mathf.Cos(angle) * distance,
                    Mathf.Sin(angle) * distance,
                    swordsman.transform.position.z - targetPosition.z);
                if (!IsFormationReachable(swordsman, candidate))
                {
                    continue;
                }

                formation = candidate;
                LogFormationApplied(
                    swordsman,
                    room,
                    original,
                    candidate,
                    active);
                return true;
            }

            var formationState =
                FormationLogStates.GetOrCreateValue(swordsman);
            if (Time.unscaledTime >= formationState.NextLogTime)
            {
                formationState.NextLogTime =
                    Time.unscaledTime + 3f;
                Debug.LogWarning(
                    "[3B34.0] Formation target rejected: " +
                    $"swordsman={swordsman.name}, " +
                    $"native={original}, " +
                    $"roomSwordsmen={room.Swordsmen.Count}.");
            }

            formation = original;
            return false;
        }

        private static void LogFormationApplied(
            EnemySwordsman swordsman,
            RoomState room,
            Vector3 original,
            Vector3 formation,
            EnemySwordsman active)
        {
            var state = FormationLogStates.GetOrCreateValue(swordsman);
            if (Time.unscaledTime < state.NextLogTime)
            {
                return;
            }

            state.NextLogTime = Time.unscaledTime + 3f;
            Plugin.DebugLog(
                "[3B34.0] Reserve formation applied: " +
                $"swordsman={swordsman.name}, " +
                $"candidate={formation}, " +
                $"native={original}, " +
                $"roomSwordsmen={room.Swordsmen.Count}, " +
                $"active={(active != null ? active.name : "<none>")}, " +
                $"testRoom={TestRoom.TestRoomController.IsInTestRoom}.");
        }

        private static bool IsFormationReachable(
            EnemySwordsman swordsman,
            Vector3 formation)
        {
            if (formation.sqrMagnitude < 0.001f)
            {
                return false;
            }

            if (TestRoom.TestRoomController.IsInTestRoom)
            {
                return true;
            }

            try
            {
                return swordsman.IsPathPossible(
                    swordsman.transform.position,
                    formation);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void UpdateOpportunityRearming(
            EnemySwordsman swordsman,
            AttackHolder holder)
        {
            var target = GetTarget(swordsman);
            if (target == null)
            {
                return;
            }

            var range = GetConfiguredAttackRange(
                swordsman,
                holder);
            if (Vector3.Distance(
                    swordsman.transform.position,
                    target.transform.position) >=
                range + OpportunityRearmBuffer)
            {
                holder.OpportunityArmed = true;
            }
        }

        private static void TryStartProactiveOpportunity(
            EnemySwordsman swordsman,
            AttackHolder holder)
        {
            if (holder.Current != null &&
                !holder.Current.Released &&
                !holder.Current.Cancelled)
            {
                return;
            }

            var room = GetRoomState(swordsman);
            room.RefreshSwordsmen(swordsman, false);
            if (room.Swordsmen.Count < 2)
            {
                return;
            }

            var target = GetTarget(swordsman);
            if (target == null)
            {
                return;
            }

            AttackLease lease;
            if (TryCreateOpportunityAttack(
                    swordsman,
                    room,
                    target,
                    out lease))
            {
                PrepareImmediateAttack(swordsman, holder, lease);
            }
        }

        private static bool TryCreateOpportunityAttack(
            EnemySwordsman swordsman,
            RoomState room,
            GameObject target,
            out AttackLease lease)
        {
            lease = null;
            var holder = Holders.GetOrCreateValue(swordsman);
            if ((holder.Current != null &&
                 !holder.Current.Released &&
                 !holder.Current.Cancelled) ||
                !holder.OpportunityArmed ||
                Time.unscaledTime <
                    holder.OpportunityCooldownUntil ||
                !IsReadyForMovementAction(swordsman) ||
                room.GetReservedSwordsman() == swordsman ||
                room.CountOpportunities() >=
                    MaximumConcurrentOpportunities ||
                Time.unscaledTime < room.NextOpportunityTime)
            {
                return false;
            }

            var distance = Vector3.Distance(
                swordsman.transform.position,
                target.transform.position);
            var range = GetConfiguredAttackRange(
                swordsman,
                holder);
            if (distance > range)
            {
                return false;
            }

            try
            {
                if (!swordsman.CheckLineOfSightOnTarget(
                        target,
                        target.transform.position,
                        Mathf.Min(distance, swordsman.VisionRange),
                        true))
                {
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }

            lease = new AttackLease(
                swordsman,
                room,
                target,
                true)
            {
                Granted = true,
                GrantedAt = Time.unscaledTime,
                LastProgressTime = Time.unscaledTime,
                NextProgressCheckTime =
                    Time.unscaledTime + MonitorInterval
            };
            holder.Current = lease;
            StopPursuitSpeed(swordsman);
            holder.OpportunityArmed = false;
            holder.OpportunityCooldownUntil =
                Time.unscaledTime + OpportunityCooldown;
            room.Active.Add(lease);
            room.NextOpportunityTime =
                Time.unscaledTime + OpportunityStagger;
            Plugin.DebugLog(
                "[3B34.0] Opportunity attack triggered: " +
                $"swordsman={swordsman.name}, " +
                $"distance={distance:F2}, " +
                $"range={range:F2}, " +
                $"active={room.CountOpportunities()}/" +
                $"{MaximumConcurrentOpportunities}, " +
                $"cooldown={OpportunityCooldown:F1}s.");
            return true;
        }

        private static void PrepareImmediateAttack(
            EnemySwordsman swordsman,
            AttackHolder holder,
            AttackLease lease)
        {
            if (swordsman == null ||
                holder == null ||
                lease == null ||
                holder.Current != lease)
            {
                return;
            }

            AttackDelayField?.SetValue(swordsman, -0.01f);
            MaxAttackDelayField?.SetValue(swordsman, -0.01f);
            RepathTimerField?.SetValue(swordsman, 0f);
            swordsman.state.CURRENT_STATE = StateMachine.State.Idle;
            Plugin.DebugLog(
                "[3B34.0] Opportunity attack prepared immediately: " +
                $"swordsman={swordsman.name}, " +
                $"state={swordsman.state.CURRENT_STATE}.");
        }

        private static float GetConfiguredAttackRange(
            EnemySwordsman swordsman,
            AttackHolder holder)
        {
            if (!holder.AttackRangeCaptured)
            {
                holder.ConfiguredAttackRange = Mathf.Clamp(
                    swordsman.AttackWithinRange,
                    2.5f,
                    4.5f);
                holder.AttackRangeCaptured = true;
            }

            return holder.ConfiguredAttackRange;
        }

        private static bool IsReadyForMovementAction(
            EnemySwordsman swordsman)
        {
            var state = SwordsmanStateField?.GetValue(swordsman);
            if (state == null ||
                state.ToString() != "WaitAndTaunt")
            {
                return false;
            }

            switch (swordsman.state.CURRENT_STATE)
            {
                case StateMachine.State.Idle:
                case StateMachine.State.Moving:
                case StateMachine.State.Idle_Winter:
                case StateMachine.State.Moving_Winter:
                case StateMachine.State.Idle_CarryingBody:
                case StateMachine.State.Moving_CarryingBody:
                    return true;
                default:
                    return false;
            }
        }

        private static void Monitor(EnemySwordsman swordsman)
        {
            if (!IsEnabled ||
                swordsman == null ||
                !IsCoordinatedSwordsman(swordsman))
            {
                return;
            }

            var holder = Holders.GetOrCreateValue(swordsman);
            if (Time.unscaledTime < holder.NextMonitorTime)
            {
                return;
            }

            holder.NextMonitorTime =
                Time.unscaledTime + MonitorInterval;
            UpdateOpportunityRearming(swordsman, holder);
            var lease = holder.Current;
            if (lease == null ||
                lease.Released ||
                lease.Cancelled)
            {
                TryStartProactiveOpportunity(
                    swordsman,
                    holder);
                return;
            }

            if (!IsLeaseUsable(lease))
            {
                CancelAttack(lease);
                return;
            }

            if (!lease.Granted)
            {
                if (Time.unscaledTime - lease.RequestedAt >=
                    PendingRequestTimeout)
                {
                    Debug.LogWarning(
                        "[3B34.0] Recovering pending attack request: " +
                        $"swordsman={swordsman.name}.");
                    CancelAttack(lease);
                    RestartTargeting(swordsman);
                }

                return;
            }

            if (Time.unscaledTime - lease.GrantedAt >=
                AttackLeaseTimeout)
            {
                Debug.LogWarning(
                    "[3B34.0] Recovering attack lease timeout: " +
                    $"swordsman={swordsman.name}, " +
                    $"age={Time.unscaledTime - lease.GrantedAt:F2}s.");
                CancelAttack(lease);
                RestartTargeting(swordsman);
                return;
            }

            if (Time.unscaledTime - lease.GrantedAt <
                AttackStartGrace)
            {
                return;
            }

            CommitAtWindup(lease);
            if (!lease.Opportunity &&
                !lease.Committed &&
                Time.unscaledTime - lease.GrantedAt >=
                    UncommittedChaseTimeout)
            {
                Debug.LogWarning(
                    "[3B34.0] Chase timed out: " +
                    $"swordsman={swordsman.name}, " +
                    $"age={Time.unscaledTime - lease.GrantedAt:F2}s.");
                CancelAttack(lease);
                RestartTargeting(swordsman);
                lease.Room.NextAttackTime = Time.time;
                lease.Room.Update(swordsman);
                return;
            }

            if (lease.Opportunity &&
                !lease.EnteredWindup &&
                Time.unscaledTime - lease.GrantedAt >=
                    OpportunityCommitTimeout)
            {
                Debug.LogWarning(
                    "[3B34.0] Opportunity commit timed out: " +
                    $"swordsman={swordsman.name}, " +
                    $"age={Time.unscaledTime - lease.GrantedAt:F2}s, " +
                    $"state={swordsman.state.CURRENT_STATE}.");
                CancelAttack(lease);
                RestartTargeting(swordsman);
                return;
            }

            if (!IsInAttackState(swordsman))
            {
                Debug.LogWarning(
                    "[3B34.0] Recovering stalled attack start: " +
                    $"swordsman={swordsman.name}, " +
                    $"state={swordsman.state.CURRENT_STATE}.");
                CancelAttack(lease);
                RestartTargeting(swordsman);
                return;
            }

            var position = swordsman.transform.position;
            var stateValue = swordsman.state.CURRENT_STATE;
            var timer = swordsman.state.Timer;
            if (Time.unscaledTime < lease.NextProgressCheckTime)
            {
                return;
            }

            lease.NextProgressCheckTime =
                Time.unscaledTime + MonitorInterval;
            var progressed =
                Vector3.Distance(position, lease.LastPosition) > 0.01f ||
                stateValue != lease.LastState ||
                !Mathf.Approximately(timer, lease.LastStateTimer);
            lease.LastPosition = position;
            lease.LastState = stateValue;
            lease.LastStateTimer = timer;
            if (progressed)
            {
                lease.LastProgressTime = Time.unscaledTime;
                return;
            }

            if (Time.unscaledTime - lease.LastProgressTime >=
                StalledActionTimeout)
            {
                Debug.LogWarning(
                    "[3B34.0] Recovering stalled melee action: " +
                    $"swordsman={swordsman.name}, " +
                    $"state={stateValue}, " +
                    $"timer={timer:F2}.");
                CancelAttack(lease);
                RestartTargeting(swordsman);
            }
        }

        private static void CommitAtWindup(AttackLease lease)
        {
            if (lease == null ||
                lease.Committed ||
                lease.Released ||
                lease.Cancelled ||
                lease.Swordsman == null ||
                lease.Swordsman.state == null)
            {
                return;
            }

            if (lease.Swordsman.state.CURRENT_STATE !=
                    StateMachine.State.SignPostAttack ||
                !IsInAttackState(lease.Swordsman))
            {
                return;
            }

            lease.EnteredWindup = true;
            if (lease.Opportunity)
            {
                return;
            }

            StopPursuitSpeed(lease.Swordsman);
            lease.Committed = true;
            lease.CommittedAt = Time.unscaledTime;
            lease.Room.NextAttackTime = Time.time;
            Plugin.DebugLog(
                "[3B34.0] Rotation opened at windup: " +
                $"swordsman={lease.Swordsman.name}, " +
                $"reserved={lease.Room.CountReservations()}/" +
                $"{MaximumChargeReservations}, " +
                $"committed={lease.Room.CountCommitted()}, " +
                $"pending={lease.Room.Pending.Count}.");
            lease.Room.Update(lease.Swordsman);
        }

        private static bool IsInAttackState(
            EnemySwordsman swordsman)
        {
            var state = SwordsmanStateField?.GetValue(swordsman);
            return state != null &&
                state.ToString() == "Attacking";
        }

        private static void RestartTargeting(
            EnemySwordsman swordsman)
        {
            if (swordsman == null ||
                !swordsman.isActiveAndEnabled ||
                WaitForTargetMethod == null)
            {
                return;
            }

            try
            {
                swordsman.StopAllCoroutines();
                var routine =
                    WaitForTargetMethod.Invoke(swordsman, null) as IEnumerator;
                if (routine != null)
                {
                    swordsman.StartCoroutine(routine);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static void ApplyPursuitSpeed(
            EnemySwordsman swordsman)
        {
            if (!IsEnabled ||
                swordsman == null ||
                swordsman.maxSpeed <= 0f)
            {
                return;
            }

            var holder = Holders.GetOrCreateValue(swordsman);
            if (holder.PursuitSpeedActive)
            {
                return;
            }

            holder.OriginalMaxSpeed = swordsman.maxSpeed;
            holder.PursuitSpeedActive = true;
            swordsman.maxSpeed *= PursuitSpeedMultiplier;
            Plugin.DebugLog(
                "[3B34.1] Pursuit speed applied: " +
                $"swordsman={swordsman.name}, " +
                $"maxSpeed={holder.OriginalMaxSpeed:F4}->" +
                $"{swordsman.maxSpeed:F4}, " +
                $"multiplier={PursuitSpeedMultiplier:F1}x.");
        }

        private static void StopPursuitSpeedAtWindup(
            EnemySwordsman swordsman)
        {
            if (swordsman == null ||
                swordsman.state == null ||
                swordsman.state.CURRENT_STATE !=
                    StateMachine.State.SignPostAttack)
            {
                return;
            }

            StopPursuitSpeed(swordsman);
        }

        private static void StopPursuitSpeed(
            EnemySwordsman swordsman)
        {
            if (swordsman == null)
            {
                return;
            }

            var holder = Holders.GetOrCreateValue(swordsman);
            if (!holder.PursuitSpeedActive)
            {
                return;
            }

            swordsman.maxSpeed = holder.OriginalMaxSpeed;
            holder.PursuitSpeedActive = false;
            Plugin.DebugLog(
                "[3B34.1] Pursuit speed restored: " +
                $"swordsman={swordsman.name}, " +
                $"maxSpeed={swordsman.maxSpeed:F4}.");
        }

        private static RoomState GetRoomState(
            EnemySwordsman swordsman)
        {
            var root = GetRoomRoot(swordsman);
            if (root == null)
            {
                return FallbackRoomState;
            }

            RoomState state;
            if (!RoomStates.TryGetValue(root, out state))
            {
                state = new RoomState(root, true);
                RoomStates[root] = state;
            }

            return state;
        }

        private static GameObject GetRoomRoot(
            EnemySwordsman swordsman)
        {
            var testRoomRoot =
                TestRoom.TestRoomController.TestRoomRootObject;
            if (testRoomRoot != null &&
                swordsman.transform.IsChildOf(testRoomRoot.transform))
            {
                return testRoomRoot;
            }

            var generator = BiomeGenerator.Instance;
            var currentRoom = generator?.CurrentRoom;
            return currentRoom?.GameObject;
        }

        private static bool IsCoordinatedSwordsman(
            EnemySwordsman swordsman)
        {
            return swordsman != null &&
                swordsman.GetType() == typeof(EnemySwordsman) &&
                swordsman.isActiveAndEnabled &&
                !swordsman.FollowPlayer &&
                swordsman.health != null &&
                swordsman.health.HP > 0f &&
                swordsman.health.team == Health.Team.Team2 &&
                !swordsman.health.isPlayerAlly &&
                swordsman.state != null;
        }

        private static GameObject GetTarget(
            EnemySwordsman swordsman)
        {
            return TargetObjectField?.GetValue(swordsman) as GameObject;
        }

        private static void ResetRoomStates()
        {
            foreach (var room in RoomStates.Values)
            {
                room.Reset();
            }

            RoomStates.Clear();
            FallbackRoomState.Reset();
            var swordsmen =
                UnityEngine.Object.FindObjectsOfType<EnemySwordsman>();
            for (var index = 0; index < swordsmen.Length; index++)
            {
                StopPursuitSpeed(swordsmen[index]);
            }
        }

        private sealed class AttackHolder
        {
            internal AttackLease Current;
            internal float CooldownUntil;
            internal float OpportunityCooldownUntil;
            internal bool OpportunityArmed = true;
            internal bool AttackRangeCaptured;
            internal float ConfiguredAttackRange = 4f;
            internal bool PursuitSpeedActive;
            internal float OriginalMaxSpeed;
            internal float NextMonitorTime;
        }

        private sealed class FormationLogState
        {
            internal float NextLogTime;
        }

        private sealed class AttackLease
        {
            internal AttackLease(
                EnemySwordsman swordsman,
                RoomState room,
                GameObject target,
                bool opportunity = false)
            {
                Swordsman = swordsman;
                Room = room;
                Target = target;
                Opportunity = opportunity;
                RequestedAt = Time.unscaledTime;
                LastPosition = swordsman.transform.position;
                LastState = swordsman.state.CURRENT_STATE;
                LastStateTimer = swordsman.state.Timer;
                LastProgressTime = RequestedAt;
            }

            internal EnemySwordsman Swordsman { get; }
            internal RoomState Room { get; }
            internal GameObject Target { get; }
            internal bool Opportunity { get; }
            internal bool Granted;
            internal bool Committed;
            internal bool EnteredWindup;
            internal bool Released;
            internal bool Cancelled;
            internal float RequestedAt;
            internal float GrantedAt;
            internal float CommittedAt;
            internal float NextProgressCheckTime;
            internal float LastProgressTime;
            internal Vector3 LastPosition;
            internal StateMachine.State LastState;
            internal float LastStateTimer;
        }

        private sealed class RoomState
        {
            internal RoomState(GameObject root, bool useRoot)
            {
                Root = root;
                UseRoot = useRoot;
            }

            internal GameObject Root { get; }
            internal bool UseRoot { get; }
            internal readonly List<AttackLease> Pending =
                new List<AttackLease>();
            internal readonly List<AttackLease> Active =
                new List<AttackLease>();
            internal readonly List<EnemySwordsman> Swordsmen =
                new List<EnemySwordsman>();
            internal float NextRefreshTime;
            internal float NextAttackTime;
            internal float NextOpportunityTime;
            internal GameObject CachedTarget;

            internal void Update(EnemySwordsman anchor)
            {
                for (var index = Active.Count - 1;
                     index >= 0;
                     index--)
                {
                    var lease = Active[index];
                    if (lease == null ||
                        lease.Released ||
                        lease.Cancelled ||
                        !IsLeaseUsable(lease))
                    {
                        CancelAttack(lease);
                    }
                }

                for (var index = Pending.Count - 1;
                     index >= 0;
                     index--)
                {
                    var lease = Pending[index];
                    if (lease == null ||
                        lease.Released ||
                        lease.Cancelled ||
                        !IsLeaseUsable(lease))
                    {
                        CancelAttack(lease);
                    }
                }

                if (Time.time < NextAttackTime)
                {
                    RefreshSwordsmen(anchor, false);
                    return;
                }

                while (CountReservations() <
                       MaximumChargeReservations)
                {
                    AttackLease next = null;
                    for (var index = 0; index < Pending.Count; index++)
                    {
                        var candidate = Pending[index];
                        if (candidate == null ||
                            candidate.Granted ||
                            !IsLeaseUsable(candidate))
                        {
                            continue;
                        }

                        var holder =
                            Holders.GetOrCreateValue(candidate.Swordsman);
                        if (Time.time < holder.CooldownUntil)
                        {
                            continue;
                        }

                        next = candidate;
                        Pending.RemoveAt(index);
                        break;
                    }

                    if (next == null)
                    {
                        break;
                    }

                    next.Granted = true;
                    next.GrantedAt = Time.unscaledTime;
                    next.LastProgressTime = next.GrantedAt;
                    next.NextProgressCheckTime =
                        next.GrantedAt + MonitorInterval;
                    Active.Add(next);
                    Plugin.DebugLog(
                        "[3B34.0] Attack granted: " +
                        $"swordsman={next.Swordsman.name}, " +
                        $"reserved={CountReservations()}/" +
                        $"{MaximumChargeReservations}, " +
                        $"committed={CountCommitted()}, " +
                        $"pending={Pending.Count}.");
                }

                RefreshSwordsmen(anchor, false);
            }

            internal void RefreshSwordsmen(
                EnemySwordsman anchor,
                bool force)
            {
                if (anchor == null)
                {
                    return;
                }

                var target = GetTarget(anchor);
                if (!force &&
                    Time.unscaledTime < NextRefreshTime &&
                    target == CachedTarget)
                {
                    return;
                }

                CachedTarget = target;
                NextRefreshTime =
                    Time.unscaledTime + RoomRefreshInterval;
                Swordsmen.Clear();
                if (!IsEnabled || target == null)
                {
                    return;
                }

                var all =
                    UnityEngine.Object.FindObjectsOfType<EnemySwordsman>();
                for (var index = 0; index < all.Length; index++)
                {
                    var candidate = all[index];
                    if (!IsCoordinatedSwordsman(candidate) ||
                        GetTarget(candidate) != target)
                    {
                        continue;
                    }

                    if (UseRoot && Root != null)
                    {
                        if (!candidate.transform.IsChildOf(
                                Root.transform))
                        {
                            continue;
                        }
                    }
                    else if (Vector3.Distance(
                                 candidate.transform.position,
                                 anchor.transform.position) >
                             FallbackRoomRadius)
                    {
                        continue;
                    }

                    Swordsmen.Add(candidate);
                }

                var activeSwordsman = GetReservedSwordsman();
                Swordsmen.Sort(
                    (left, right) =>
                    {
                        if (left == activeSwordsman &&
                            right != activeSwordsman)
                        {
                            return -1;
                        }

                        if (right == activeSwordsman &&
                            left != activeSwordsman)
                        {
                            return 1;
                        }

                        var leftDistance = Vector3.Distance(
                            left.transform.position,
                            target.transform.position);
                        var rightDistance = Vector3.Distance(
                            right.transform.position,
                            target.transform.position);
                        var distanceComparison =
                            leftDistance.CompareTo(rightDistance);
                        return distanceComparison != 0
                            ? distanceComparison
                            : left.GetInstanceID().CompareTo(
                                right.GetInstanceID());
                    });
            }

            internal EnemySwordsman GetReservedSwordsman()
            {
                for (var index = 0; index < Active.Count; index++)
                {
                    var lease = Active[index];
                    if (lease != null &&
                        lease.Granted &&
                        !lease.Opportunity &&
                        !lease.Committed &&
                        !lease.Released &&
                        !lease.Cancelled)
                    {
                        return lease.Swordsman;
                    }
                }

                return null;
            }

            internal int CountReservations()
            {
                var count = 0;
                for (var index = 0; index < Active.Count; index++)
                {
                    var lease = Active[index];
                    if (lease != null &&
                        lease.Granted &&
                        !lease.Opportunity &&
                        !lease.Committed &&
                        !lease.Released &&
                        !lease.Cancelled)
                    {
                        count++;
                    }
                }

                return count;
            }

            internal int CountOpportunities()
            {
                var count = 0;
                for (var index = 0; index < Active.Count; index++)
                {
                    var lease = Active[index];
                    if (lease != null &&
                        lease.Granted &&
                        lease.Opportunity &&
                        !lease.Released &&
                        !lease.Cancelled)
                    {
                        count++;
                    }
                }

                return count;
            }

            internal int CountCommitted()
            {
                var count = 0;
                for (var index = 0; index < Active.Count; index++)
                {
                    var lease = Active[index];
                    if (lease != null &&
                        lease.Granted &&
                        lease.Committed &&
                        !lease.Released &&
                        !lease.Cancelled)
                    {
                        count++;
                    }
                }

                return count;
            }

            internal void Remove(AttackLease lease)
            {
                Pending.Remove(lease);
                Active.Remove(lease);
            }

            internal void Reset()
            {
                for (var index = 0; index < Active.Count; index++)
                {
                    ClearLease(Active[index]);
                }

                for (var index = 0; index < Pending.Count; index++)
                {
                    ClearLease(Pending[index]);
                }

                Pending.Clear();
                Active.Clear();
                Swordsmen.Clear();
                CachedTarget = null;
                NextRefreshTime = 0f;
                NextAttackTime = 0f;
                NextOpportunityTime = 0f;
            }

            private static void ClearLease(AttackLease lease)
            {
                if (lease == null)
                {
                    return;
                }

                lease.Cancelled = true;
                lease.Granted = false;
                if (lease.Swordsman == null)
                {
                    return;
                }

                var holder = Holders.GetOrCreateValue(lease.Swordsman);
                if (holder.Current == lease)
                {
                    holder.Current = null;
                }
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), "FightPlayer")]
        private static class FightPlayerPatch
        {
            private static void Postfix(
                EnemySwordsman __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || __result == null)
                {
                    return;
                }

                __result = RunAttack(__instance, __result);
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), "FindPath")]
        private static class FormationPathPatch
        {
            private static void Prefix(
                EnemySwordsman __instance,
                ref Vector3 PointToCheck)
            {
                Vector3 formation;
                if (TryGetFormationPoint(
                        __instance,
                        PointToCheck,
                        out formation))
                {
                    PointToCheck = formation;
                }
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), nameof(EnemySwordsman.Update))]
        private static class MonitorPatch
        {
            private static void Postfix(EnemySwordsman __instance)
            {
                Monitor(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), "DodgeIE")]
        private static class DodgePatch
        {
            private static void Prefix(EnemySwordsman __instance)
            {
                CancelCurrent(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), "OnHit")]
        private static class HitPatch
        {
            private static void Postfix(EnemySwordsman __instance)
            {
                if (__instance == null ||
                    IsInAttackState(__instance))
                {
                    return;
                }

                CancelCurrent(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), "OnHitEarly")]
        private static class HitEarlyPatch
        {
            private static void Postfix(EnemySwordsman __instance)
            {
                if (__instance != null &&
                    __instance.health != null &&
                    __instance.health.WasJustParried)
                {
                    CancelCurrent(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), "OnDie")]
        private static class DiePatch
        {
            private static void Prefix(EnemySwordsman __instance)
            {
                CancelCurrent(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), nameof(EnemySwordsman.OnDisable))]
        private static class DisablePatch
        {
            private static void Prefix(EnemySwordsman __instance)
            {
                CancelCurrent(__instance);
            }
        }

        private static void CancelCurrent(
            EnemySwordsman swordsman)
        {
            if (swordsman == null)
            {
                return;
            }

            var holder = Holders.GetOrCreateValue(swordsman);
            StopPursuitSpeed(swordsman);
            if (holder.Current != null)
            {
                CancelAttack(holder.Current);
            }
        }

        [HarmonyPatch(typeof(EnemySwordsman), nameof(EnemySwordsman.OnEnable))]
        private static class EnablePatch
        {
            private static void Postfix(EnemySwordsman __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                var holder = Holders.GetOrCreateValue(__instance);
                StopPursuitSpeed(__instance);
                if (holder.Current != null)
                {
                    CancelAttack(holder.Current);
                }

                holder.CooldownUntil = 0f;
                holder.OpportunityCooldownUntil = 0f;
                holder.OpportunityArmed = true;
                if (!holder.AttackRangeCaptured)
                {
                    holder.ConfiguredAttackRange = Mathf.Clamp(
                        __instance.AttackWithinRange,
                        2.5f,
                        4.5f);
                    holder.AttackRangeCaptured = true;
                }

                holder.NextMonitorTime = 0f;
            }
        }
    }
}
