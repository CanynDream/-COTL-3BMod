using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal sealed class EnemyArcherMovementWatchdog : MonoBehaviour
    {
        private const float DodgeActionGrace = 1.5f;
        private const float MaximumDodgeTrackingTime = 6f;
        private const float RetreatRecoveryGrace = 1.5f;
        private const float GeneralIdleGrace = 2f;
        private const float PendingShotGrace = 2.5f;

        private static readonly FieldInfo ArcherStateField =
            AccessTools.Field(typeof(EnemyArcher), "MyState");

        private static readonly FieldInfo DodgeDurationField =
            AccessTools.Field(typeof(EnemyArcher), "dodgeDuration");

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(typeof(EnemyArcher), "TargetObject");

        private static readonly FieldInfo ShootDelayField =
            AccessTools.Field(typeof(EnemyArcher), "ShootDelay");

        private static readonly FieldInfo CloseCombatCooldownField =
            AccessTools.Field(
                typeof(EnemyArcher),
                "CloseCombatCooldown");

        private static readonly MethodInfo StopAllCoroutinesMethod =
            AccessTools.Method(
                typeof(EnemyArcher),
                "InternalStopAllCoroutines");

        private static readonly MethodInfo DoWaitForTargetMethod =
            AccessTools.Method(
                typeof(EnemyArcher),
                "DoWaitForTarget");

        private EnemyArcher archer;
        private bool monitoring;
        private bool trackingDodge;
        private bool trackingRetreat;
        private float dodgeStartedAt = -1f;
        private float dodgeActionReadyAt = -1f;
        private bool dodgeActionObserved;
        private float retreatStartedAt = -1f;
        private float unproductiveSince = -1f;
        private float nextGeneralCheck;
        private Vector3 lastGeneralPosition;
        private float lastShootDelay = float.NaN;
        private float lastCloseCombatCooldown = float.NaN;

        internal static void EnsureMonitoring(EnemyArcher target)
        {
            if (target == null ||
                !BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            var watchdog = target.GetComponent<
                EnemyArcherMovementWatchdog>();
            if (watchdog == null)
            {
                watchdog = target.gameObject.AddComponent<
                    EnemyArcherMovementWatchdog>();
            }

            watchdog.Initialize(target);
            watchdog.monitoring = true;
            watchdog.lastGeneralPosition =
                target.transform.position;
            watchdog.lastShootDelay = float.NaN;
            watchdog.lastCloseCombatCooldown = float.NaN;
        }

        internal static void MarkDodgeStarted(EnemyArcher target)
        {
            if (target == null ||
                !BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            var watchdog = target.GetComponent<
                EnemyArcherMovementWatchdog>();
            if (watchdog == null)
            {
                watchdog = target.gameObject.AddComponent<
                    EnemyArcherMovementWatchdog>();
            }

            watchdog.Initialize(target);
            watchdog.monitoring = true;
            watchdog.trackingDodge = true;
            watchdog.trackingRetreat = false;
            watchdog.dodgeStartedAt = Time.time;
            var duration = DodgeDurationField?.GetValue(target) is float value
                ? Mathf.Max(0.1f, value)
                : 1f;
            var timeScale = target.Spine != null
                ? Mathf.Max(0.01f, target.Spine.timeScale)
                : 1f;
            watchdog.dodgeActionReadyAt =
                Time.time + duration / timeScale;
            watchdog.dodgeActionObserved = false;
            watchdog.retreatStartedAt = -1f;
            watchdog.unproductiveSince = -1f;
            watchdog.lastGeneralPosition =
                target.transform.position;
            watchdog.lastShootDelay = float.NaN;
            watchdog.lastCloseCombatCooldown = float.NaN;
            Plugin.DebugLog(
                "[3B33.3] Dodge recovery watchdog armed: " +
                $"archer={target.name}.");
        }

        internal static void MarkRetreatStarted(EnemyArcher target)
        {
            if (target == null ||
                !BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            var watchdog = target.GetComponent<
                EnemyArcherMovementWatchdog>();
            if (watchdog == null)
            {
                watchdog = target.gameObject.AddComponent<
                    EnemyArcherMovementWatchdog>();
            }

            watchdog.Initialize(target);
            watchdog.monitoring = true;
            watchdog.trackingRetreat = true;
            watchdog.retreatStartedAt = Time.time;
            Plugin.DebugLog(
                "[3B33.3] Retreat recovery watchdog armed: " +
                $"archer={target.name}.");
        }

        private void Initialize(EnemyArcher target)
        {
            archer = target;
        }

        private void Update()
        {
            if (!monitoring && !trackingDodge && !trackingRetreat)
            {
                return;
            }

            if (!BloodyBattleDifficulty.IsEnabled ||
                archer == null ||
                !archer.isActiveAndEnabled ||
                archer.health == null ||
                archer.health.HP <= 0f ||
                archer.state == null)
            {
                trackingDodge = false;
                trackingRetreat = false;
                dodgeStartedAt = -1f;
                dodgeActionReadyAt = -1f;
                dodgeActionObserved = false;
                retreatStartedAt = -1f;
                unproductiveSince = -1f;
                return;
            }

            if (EnemyArcherCooldownDodge
                .IsMovementRecoveryBlocked(
                    archer,
                    out _))
            {
                unproductiveSince = -1f;
                return;
            }

            if (trackingRetreat)
            {
                UpdateRetreatRecovery();
            }

            if (trackingDodge)
            {
                UpdateDodgeRecovery();
            }

            if (trackingDodge || trackingRetreat || !monitoring)
            {
                return;
            }

            UpdateGeneralRecovery();
        }

        private void Recover()
        {
            if (StopAllCoroutinesMethod == null ||
                DoWaitForTargetMethod == null)
            {
                trackingDodge = false;
                return;
            }

            Plugin.DebugLog(
                "[3B33.3] Recovering stalled post-dodge Archer: " +
                $"archer={archer.name}, " +
                $"state={archer.state.CURRENT_STATE}, " +
                $"usePathing={archer.UsePathing}, " +
                $"invincible={archer.health.invincible}.");
            StopAllCoroutinesMethod.Invoke(archer, null);
            archer.ClearPaths();
            archer.UsePathing = true;
            archer.SeperateObject = true;
            archer.DisableForces = false;
            archer.health.invincible = false;
            archer.state.CURRENT_STATE = StateMachine.State.Idle;
            DoWaitForTargetMethod.Invoke(archer, null);
            trackingDodge = false;
            trackingRetreat = false;
            dodgeStartedAt = -1f;
            dodgeActionReadyAt = -1f;
            dodgeActionObserved = false;
            retreatStartedAt = -1f;
            unproductiveSince = -1f;
        }

        private void UpdateGeneralRecovery()
        {
            if (Time.timeScale <= 0.001f ||
                Time.unscaledTime < nextGeneralCheck)
            {
                return;
            }

            nextGeneralCheck = Time.unscaledTime + 0.25f;
            if (EnemyArcherRoomCoordinator.TryGetShotLeaseStatus(
                    archer,
                    out var leaseGranted,
                    out var pendingAge))
            {
                if (leaseGranted || pendingAge < PendingShotGrace)
                {
                    unproductiveSince = -1f;
                    return;
                }

                Debug.LogWarning(
                    "[3B33.3] Recovering stalled Archer AI: " +
                    $"archer={archer.name}, reason=pending-shot, " +
                    $"pending={pendingAge:F2}s, " +
                    $"state={archer.state.CURRENT_STATE}.");
                Recover();
                return;
            }

            if (archer.state.CURRENT_STATE ==
                    StateMachine.State.CustomAnimation ||
                GetPrivateStateName() != "Idle")
            {
                unproductiveSince = -1f;
                lastGeneralPosition = archer.transform.position;
                return;
            }

            var target = TargetObjectField?.GetValue(archer) as GameObject;
            if (target == null)
            {
                unproductiveSince = -1f;
                return;
            }

            var shootDelay =
                ShootDelayField?.GetValue(archer) is float delay
                    ? delay
                    : 0f;
            var closeCombatCooldown =
                CloseCombatCooldownField?.GetValue(archer) is float cooldown
                    ? cooldown
                    : 0f;
            var waitingTimerAdvanced =
                (!float.IsNaN(lastShootDelay) &&
                 Mathf.Abs(shootDelay - lastShootDelay) > 0.01f) ||
                (!float.IsNaN(lastCloseCombatCooldown) &&
                 Mathf.Abs(
                     closeCombatCooldown -
                     lastCloseCombatCooldown) > 0.01f);
            lastShootDelay = shootDelay;
            lastCloseCombatCooldown = closeCombatCooldown;
            if (waitingTimerAdvanced)
            {
                unproductiveSince = -1f;
                lastGeneralPosition = archer.transform.position;
                return;
            }

            var position = archer.transform.position;
            if ((position - lastGeneralPosition).sqrMagnitude > 0.0025f)
            {
                unproductiveSince = -1f;
                lastGeneralPosition = position;
                return;
            }

            if (!IsRecoveredMovementState(
                    archer.state.CURRENT_STATE) &&
                archer.state.CURRENT_STATE !=
                    StateMachine.State.HitLeft &&
                archer.state.CURRENT_STATE !=
                    StateMachine.State.HitRight &&
                archer.state.CURRENT_STATE !=
                    StateMachine.State.CustomAnimation)
            {
                unproductiveSince = -1f;
                return;
            }

            if (unproductiveSince < 0f)
            {
                unproductiveSince = Time.unscaledTime;
                return;
            }

            if (Time.unscaledTime - unproductiveSince <
                GeneralIdleGrace)
            {
                return;
            }

            Debug.LogWarning(
                "[3B33.3] Recovering stalled Archer AI: " +
                $"archer={archer.name}, reason=idle, " +
                $"state={archer.state.CURRENT_STATE}, " +
                $"shootDelay={shootDelay:F2}, " +
                $"target={target.name}.");
            Recover();
        }

        private void UpdateDodgeRecovery()
        {
            if (dodgeStartedAt < 0f)
            {
                dodgeStartedAt = Time.time;
                return;
            }

            var elapsed = Time.time - dodgeStartedAt;
            if (archer.health.invincible &&
                Time.time >= dodgeActionReadyAt + DodgeActionGrace)
            {
                archer.health.invincible = false;
                Recover();
                return;
            }

            if (archer.health.invincible)
            {
                return;
            }

            if (dodgeActionReadyAt < 0f ||
                Time.time < dodgeActionReadyAt)
            {
                return;
            }

            var privateStateName = GetPrivateStateName();
            var publicState = archer.state.CURRENT_STATE;
            var actionRunning =
                privateStateName == "Shooting" ||
                privateStateName == "CloseCombatAttack" ||
                privateStateName == "Teleporting" ||
                publicState == StateMachine.State.CustomAnimation;
            if (actionRunning)
            {
                dodgeActionObserved = true;
                if (elapsed < MaximumDodgeTrackingTime)
                {
                    return;
                }

                Recover();
                return;
            }

            if (dodgeActionObserved &&
                privateStateName == "Idle" &&
                IsRecoveredMovementState(publicState) &&
                !archer.health.invincible)
            {
                trackingDodge = false;
                dodgeStartedAt = -1f;
                dodgeActionReadyAt = -1f;
                dodgeActionObserved = false;
                return;
            }

            if (Time.time >= dodgeActionReadyAt + DodgeActionGrace)
            {
                Recover();
            }
        }

        private void UpdateRetreatRecovery()
        {
            if (retreatStartedAt < 0f)
            {
                retreatStartedAt = Time.time;
                return;
            }

            var privateState = ArcherStateField?.GetValue(archer);
            var privateStateName =
                privateState != null ? privateState.ToString() : string.Empty;
            var completed =
                privateStateName == "Idle" &&
                IsRecoveredMovementState(
                    archer.state.CURRENT_STATE) &&
                archer.UsePathing &&
                !archer.health.invincible;
            if (completed)
            {
                if (DoWaitForTargetMethod != null)
                {
                    Plugin.DebugLog(
                        "[3B33.3] Restarting targeting after retreat: " +
                        $"archer={archer.name}.");
                    DoWaitForTargetMethod.Invoke(archer, null);
                }

                trackingRetreat = false;
                retreatStartedAt = -1f;
                return;
            }

            if (Time.time - retreatStartedAt <
                RetreatRecoveryGrace)
            {
                return;
            }

            var stalled =
                privateStateName == "Teleporting" ||
                !archer.UsePathing ||
                archer.health.invincible ||
                archer.state.CURRENT_STATE ==
                StateMachine.State.CustomAnimation;
            if (stalled)
            {
                Recover();
            }
        }

        private string GetPrivateStateName()
        {
            var state = ArcherStateField?.GetValue(archer);
            return state != null ? state.ToString() : string.Empty;
        }

        private static bool IsRecoveredMovementState(
            StateMachine.State state)
        {
            switch (state)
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
    }
}
