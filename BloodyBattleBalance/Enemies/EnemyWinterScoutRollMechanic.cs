using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWinterScoutRollMechanic
    {
        private const string TargetName = "Enemy Winter Scout";
        private const float EscapeRadius = 4f;
        private const float EscapeRollCooldown = 6f;
        private const float RollMotionDuration = 0.35f;
        private const float RollStopDuration = 0.30f;
        private const float RollDistance = 2f;
        private const float ActiveRoutineStaleSeconds = 1f;

        private static readonly ConditionalWeakTable<
            EnemyWinterLightningScout,
            RollState> States =
                new ConditionalWeakTable<
                    EnemyWinterLightningScout,
                    RollState>();

        private static readonly List<EnemyWinterLightningScout>
            ActiveScouts =
                new List<EnemyWinterLightningScout>(4);

        private static readonly FieldInfo AttackingField =
            AccessTools.Field(
                typeof(EnemyScuttleSwiper),
                "Attacking");

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(
                typeof(EnemyScuttleSwiper),
                "TargetObject");

        private static readonly FieldInfo IsStunnedField =
            AccessTools.Field(
                typeof(EnemyScuttleSwiper),
                "IsStunned");

        private static readonly FieldInfo IdleWaitField =
            AccessTools.Field(
                typeof(EnemyScuttleSwiper),
                "IdleWait");

        private static readonly FieldInfo CloseCombatCooldownField =
            AccessTools.Field(
                typeof(EnemyScuttleScout),
                "CloseCombatCooldown");

        private static readonly FieldInfo MortarTimerField =
            AccessTools.Field(
                typeof(EnemyScuttleScout),
                "MortarTimer");

        private static MethodInfo ActiveRoutineMethod;
        private static FieldInfo CloseCombatOwnerField;
        private static FieldInfo MortarOwnerField;
        private static FieldInfo ActiveRoutineOwnerField;
        private static bool initialized;

        private enum RollTrigger
        {
            AfterMelee,
            AfterMortar,
            Escape
        }

        private sealed class RollState
        {
            internal EnemyWinterScoutRollDriver Driver;
            internal Coroutine RollCoroutine;
            internal bool Rolling;
            internal bool OriginalUsePathing;
            internal bool PendingMortarRoll;
            internal bool EscapeCooldownSkipLogged;
            internal float NextEscapeRollTime;
            internal float LastActiveRoutineBeatTime;
            internal Vector2 RollStartPosition;
            internal Vector2 RollTargetPosition;
            internal bool OriginalInvincibility;
            internal bool InvincibilityApplied;
            internal bool OriginalDisableForces;
            internal int ActiveRoutineRestartCount;
            internal RollTrigger ActiveTrigger;
        }

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B75.1] Winter Scout roll mechanic armed: " +
                $"escapeRadius={EscapeRadius:F2}, " +
                $"escapeCooldown={EscapeRollCooldown:F1}s, " +
                $"rollDistance={RollDistance:F2}, " +
                $"rollMotion={RollMotionDuration:F2}s, " +
                $"rollStop={RollStopDuration:F2}s, " +
                "invincibleDuringRoll=true.");
            Trace(
                "module initialized: " +
                $"escapeRadius={EscapeRadius:F2}, " +
                $"escapeCooldown={EscapeRollCooldown:F1}s, " +
                $"rollDistance={RollDistance:F2}, " +
                $"rollMotion={RollMotionDuration:F2}s, " +
                $"rollStop={RollStopDuration:F2}s, " +
                "invincibleDuringRoll=true.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                StopAllRolls("difficulty disabled");
                return;
            }

            for (var index = ActiveScouts.Count - 1;
                 index >= 0;
                 index--)
            {
                var scout = ActiveScouts[index];
                if (scout == null)
                {
                    ActiveScouts.RemoveAt(index);
                    continue;
                }

                EnsureDriver(scout);
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            StopAllRolls("plugin shutdown");
            ActiveScouts.Clear();
        }

        private static RollState GetState(
            EnemyWinterLightningScout scout)
        {
            return States.GetOrCreateValue(scout);
        }

        private static string NormalizeTargetName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();
            if (name.StartsWith("[", StringComparison.Ordinal))
            {
                var closingBracket = name.IndexOf(
                    "] ",
                    StringComparison.Ordinal);
                if (closingBracket >= 0)
                {
                    name = name.Substring(closingBracket + 2);
                }
            }
            else if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace > 1 &&
                    int.TryParse(
                        name.Substring(1, firstSpace - 1),
                        out _))
                {
                    name = name.Substring(firstSpace + 1);
                }
            }

            if (name.EndsWith(")", StringComparison.Ordinal))
            {
                var countStart = name.LastIndexOf(
                    " (",
                    StringComparison.Ordinal);
                if (countStart >= 0)
                {
                    var countText = name.Substring(
                        countStart + 2,
                        name.Length - countStart - 3);
                    var slash = countText.IndexOf('/');
                    if (slash > 0 &&
                        slash < countText.Length - 1 &&
                        int.TryParse(
                            countText.Substring(0, slash),
                            out _) &&
                        int.TryParse(
                            countText.Substring(slash + 1),
                            out _))
                    {
                        name = name.Substring(0, countStart);
                    }
                }
            }

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static bool IsTarget(
            EnemyWinterLightningScout scout)
        {
            return scout != null &&
                scout.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(scout.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static string GetActionStateRejection(
            EnemyWinterLightningScout scout)
        {
            if (scout == null)
            {
                return "instance missing";
            }

            if (!scout.enabled)
            {
                return "AI disabled";
            }

            if (!scout.gameObject.activeInHierarchy)
            {
                return "object inactive";
            }

            if (scout.health == null)
            {
                return "health missing";
            }

            if (scout.health.HP <= 0f)
            {
                return "dead";
            }

            if (scout.Spine == null)
            {
                return "Spine missing";
            }

            if (scout.state == null)
            {
                return "state machine missing";
            }

            if (!GameManager.RoomActive)
            {
                return "room inactive";
            }

            return null;
        }

        private static bool IsAttacking(
            EnemyWinterLightningScout scout)
        {
            return scout != null &&
                AttackingField != null &&
                AttackingField.GetValue(scout) is bool attacking &&
                attacking;
        }

        private static EnemyWinterScoutRollDriver EnsureDriver(
            EnemyWinterLightningScout scout)
        {
            if (scout == null)
            {
                return null;
            }

            var state = GetState(scout);
            if (state.Driver == null)
            {
                state.Driver =
                    scout.GetComponent<EnemyWinterScoutRollDriver>();
            }

            if (state.Driver == null)
            {
                state.Driver =
                    scout.gameObject
                        .AddComponent<EnemyWinterScoutRollDriver>();
            }

            if (state.Driver != null)
            {
                state.Driver.Scout = scout;
                state.Driver.enabled = initialized && IsEnabled;
            }

            return state.Driver;
        }

        private static PlayerFarming FindClosestPlayer(
            EnemyWinterLightningScout scout)
        {
            return scout == null
                ? null
                : PlayerFarming.FindClosestPlayer(
                    scout.transform.position,
                    false,
                    true);
        }

        private static bool RejectRoll(
            EnemyWinterLightningScout scout,
            RollTrigger trigger,
            string reason)
        {
            Trace(
                "roll rejected: " +
                $"enemy={(scout != null ? scout.name : "<null>")}, " +
                $"trigger={trigger}, reason={reason}.");
            return false;
        }

        private static bool TryStartRoll(
            EnemyWinterLightningScout scout,
            RollTrigger trigger)
        {
            if (!initialized)
            {
                return RejectRoll(
                    scout,
                    trigger,
                    "module not initialized");
            }

            if (!IsEnabled)
            {
                return RejectRoll(
                    scout,
                    trigger,
                    "Bloody Battle disabled");
            }

            if (!IsTarget(scout))
            {
                return RejectRoll(
                    scout,
                    trigger,
                    "target identity mismatch: " +
                    (scout != null &&
                     scout.gameObject != null
                        ? NormalizeTargetName(scout.gameObject.name)
                        : "<null>"));
            }

            var actionStateRejection =
                GetActionStateRejection(scout);
            if (actionStateRejection != null)
            {
                return RejectRoll(
                    scout,
                    trigger,
                    actionStateRejection);
            }

            var state = GetState(scout);
            if (state.Rolling)
            {
                return RejectRoll(
                    scout,
                    trigger,
                    "already rolling");
            }

            var player = FindClosestPlayer(scout);
            if (player == null)
            {
                return RejectRoll(
                    scout,
                    trigger,
                    "player missing");
            }

            var driver = EnsureDriver(scout);
            if (driver == null || scout.rb == null)
            {
                return RejectRoll(
                    scout,
                    trigger,
                    "driver or rigidbody missing");
            }

            state.Rolling = true;
            state.ActiveTrigger = trigger;
            state.OriginalUsePathing = scout.UsePathing;
            state.OriginalDisableForces = scout.DisableForces;
            state.RollStartPosition = scout.rb.position;
            state.OriginalInvincibility = scout.health.invincible;
            state.InvincibilityApplied = true;
            scout.health.invincible = true;
            scout.ClearPaths();
            scout.UsePathing = false;
            scout.state.CURRENT_STATE =
                StateMachine.State.CustomAnimation;

            var awayAngle = Utils.GetAngle(
                player.transform.position,
                scout.transform.position);
            scout.state.LookAngle = awayAngle;
            scout.state.facingAngle = awayAngle;
            if (scout.Spine.skeleton != null)
            {
                scout.Spine.skeleton.ScaleX =
                    awayAngle > 90f && awayAngle < 270f
                        ? 1f
                        : -1f;
            }
            var awayDirection = new Vector2(
                Mathf.Cos(awayAngle * Mathf.Deg2Rad),
                Mathf.Sin(awayAngle * Mathf.Deg2Rad));
            state.RollTargetPosition =
                state.RollStartPosition +
                awayDirection * RollDistance;
            scout.DisableForces = true;
            scout.rb.velocity = Vector2.zero;
            scout.Spine.AnimationState.SetAnimation(
                0,
                "roll",
                true);

            if (trigger == RollTrigger.Escape)
            {
                state.NextEscapeRollTime =
                    Time.time + EscapeRollCooldown;
                state.EscapeCooldownSkipLogged = false;
            }

            state.RollCoroutine = driver.StartCoroutine(
                RunRoll(scout, state));
            Plugin.DebugLog(
                "[3B75.1] Winter Scout roll started: " +
                $"enemy={scout.name}, trigger={trigger}, " +
                $"angle={awayAngle:F1}, " +
                $"escapeCooldownRemaining=" +
                $"{Mathf.Max(0f, state.NextEscapeRollTime - Time.time):F2}s, " +
                $"healthInvincible=true.");
            Trace(
                "roll started: " +
                $"enemy={scout.name}, trigger={trigger}, " +
                $"angle={awayAngle:F1}, " +
                $"escapeCooldownRemaining=" +
                $"{Mathf.Max(0f, state.NextEscapeRollTime - Time.time):F2}s, " +
                $"healthInvincible=true.");
            return true;
        }

        private static IEnumerator RunRoll(
            EnemyWinterLightningScout scout,
            RollState state)
        {
            var elapsed = 0f;
            while (state.Rolling &&
                   scout != null &&
                   scout.rb != null)
            {
                yield return new WaitForFixedUpdate();
                if (!state.Rolling ||
                    scout == null ||
                    scout.rb == null)
                {
                    yield break;
                }

                elapsed += Time.fixedDeltaTime;
                var progress = Mathf.Clamp01(
                    elapsed / RollMotionDuration);
                scout.rb.MovePosition(
                    Vector2.Lerp(
                        state.RollStartPosition,
                        state.RollTargetPosition,
                        progress));
                if (progress >= 1f)
                {
                    break;
                }
            }

            if (scout == null ||
                scout.Spine == null ||
                !state.Rolling)
            {
                yield break;
            }

            // MovePosition is applied on the following physics step.
            yield return new WaitForFixedUpdate();
            scout.Spine.AnimationState.SetAnimation(
                0,
                "roll-stop",
                false);
            yield return new WaitForSeconds(RollStopDuration);
            CompleteRoll(scout, state);
        }

        private static void CompleteRoll(
            EnemyWinterLightningScout scout,
            RollState state)
        {
            if (state == null || !state.Rolling)
            {
                return;
            }

            var trigger = state.ActiveTrigger;
            state.Rolling = false;
            state.RollCoroutine = null;
            state.ActiveTrigger = default(RollTrigger);
            RestoreInvincibility(scout, state);
            if (scout == null)
            {
                return;
            }

            var rolledDistance = Vector2.Distance(
                state.RollStartPosition,
                scout.rb != null
                    ? scout.rb.position
                    : (Vector2)scout.transform.position);
            scout.speed = 0f;
            scout.DisableForces = state.OriginalDisableForces;
            scout.UsePathing = state.OriginalUsePathing;
            if (scout.rb != null)
            {
                scout.rb.velocity = Vector2.zero;
            }
            if (scout.state != null)
            {
                scout.state.CURRENT_STATE =
                    StateMachine.State.Idle;
            }
            scout.GetNewTarget();
            IdleWaitField?.SetValue(scout, 0f);

            if (scout.Spine != null)
            {
                var idleAnimation =
                    string.IsNullOrEmpty(scout.IdleAnimation)
                        ? "idle"
                        : scout.IdleAnimation;
                scout.Spine.AnimationState.SetAnimation(
                    0,
                    idleAnimation,
                    true);
            }

            Plugin.DebugLog(
                "[3B75.1] Winter Scout roll completed: " +
                $"enemy={scout.name}, trigger={trigger}, " +
                $"distance={rolledDistance:F2}, " +
                $"escapeCooldownRemaining=" +
                $"{Mathf.Max(0f, state.NextEscapeRollTime - Time.time):F2}s, " +
                DescribeRuntimeState(scout) + ".");
            Trace(
                "roll completed: " +
                $"enemy={scout.name}, trigger={trigger}, " +
                $"distance={rolledDistance:F2}, " +
                $"escapeCooldownRemaining=" +
                $"{Mathf.Max(0f, state.NextEscapeRollTime - Time.time):F2}s, " +
                DescribeRuntimeState(scout) + ".");
        }

        private static void RestoreInvincibility(
            EnemyWinterLightningScout scout,
            RollState state)
        {
            if (state == null || !state.InvincibilityApplied)
            {
                return;
            }

            if (scout != null && scout.health != null)
            {
                scout.health.invincible =
                    state.OriginalInvincibility;
            }

            state.InvincibilityApplied = false;
            state.OriginalInvincibility = false;
        }

        private static string DescribeRuntimeState(
            EnemyWinterLightningScout scout)
        {
            if (scout == null)
            {
                return "runtime=<null>";
            }

            var target =
                TargetObjectField?.GetValue(scout) as GameObject;
            var attacking =
                AttackingField?.GetValue(scout) is bool isAttacking &&
                isAttacking;
            var stunned =
                IsStunnedField?.GetValue(scout) is bool isStunned &&
                isStunned;
            var idleWait =
                IdleWaitField?.GetValue(scout) is float wait
                    ? wait
                    : -1f;
            var closeCombatCooldown =
                CloseCombatCooldownField?.GetValue(scout)
                    is float closeCooldown
                    ? closeCooldown
                    : -1f;
            var mortarTimer =
                MortarTimerField?.GetValue(scout)
                    is float mortarCooldown
                    ? mortarCooldown
                    : -1f;
            return
                $"runtimeState=" +
                $"{(scout.state != null ? scout.state.CURRENT_STATE.ToString() : "<none>")}, " +
                $"target={(target != null ? target.name : "<none>")}, " +
                $"attacking={attacking}, stunned={stunned}, " +
                $"usePathing={scout.UsePathing}, " +
                $"idleWait={idleWait:F2}, " +
                $"closeCooldown={closeCombatCooldown:F2}, " +
                $"mortarTimer={mortarTimer:F2}";
        }

        internal static void EnsureNativeRoutineRunning(
            EnemyWinterLightningScout scout)
        {
            if (!initialized ||
                !IsEnabled ||
                !IsTarget(scout) ||
                GetActionStateRejection(scout) != null)
            {
                return;
            }

            var state = GetState(scout);
            if (state.Rolling ||
                state.LastActiveRoutineBeatTime > 0f &&
                Time.time - state.LastActiveRoutineBeatTime <=
                    ActiveRoutineStaleSeconds)
            {
                return;
            }

            if (ActiveRoutineMethod == null)
            {
                Trace(
                    "native ActiveRoutine restart unavailable: " +
                    $"enemy={scout.name}, method=<missing>.");
                return;
            }

            try
            {
                var routine = ActiveRoutineMethod.Invoke(
                    scout,
                    null) as IEnumerator;
                if (routine == null)
                {
                    Trace(
                        "native ActiveRoutine restart unavailable: " +
                        $"enemy={scout.name}, enumerator=<null>.");
                    return;
                }

                scout.StartCoroutine(routine);
                state.LastActiveRoutineBeatTime = Time.time;
                state.ActiveRoutineRestartCount++;
                Trace(
                    "native ActiveRoutine restarted: " +
                    $"enemy={scout.name}, " +
                    $"restartCount={state.ActiveRoutineRestartCount}, " +
                    DescribeRuntimeState(scout) + ".");
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "[3B75.1] Failed to restart Winter Scout " +
                    $"ActiveRoutine: {exception}");
                Trace(
                    "native ActiveRoutine restart failed: " +
                    $"enemy={scout.name}, " +
                    $"error={exception.GetType().Name}: " +
                    $"{exception.Message}.");
            }
        }

        private static void StopRoll(
            EnemyWinterLightningScout scout,
            RollState state,
            string reason)
        {
            if (scout == null || state == null)
            {
                return;
            }

            if (!state.Rolling)
            {
                state.RollCoroutine = null;
                state.PendingMortarRoll = false;
                return;
            }

            if (state.RollCoroutine != null &&
                state.Driver != null)
            {
                state.Driver.StopCoroutine(
                    state.RollCoroutine);
            }

            state.RollCoroutine = null;
            state.Rolling = false;
            state.ActiveTrigger = default(RollTrigger);
            state.PendingMortarRoll = false;
            RestoreInvincibility(scout, state);
            scout.speed = 0f;
            scout.DisableForces = state.OriginalDisableForces;
            scout.UsePathing = state.OriginalUsePathing;
            if (scout.rb != null)
            {
                scout.rb.velocity = Vector2.zero;
            }
            if (scout.state != null)
            {
                scout.state.CURRENT_STATE =
                    StateMachine.State.Idle;
            }

            Plugin.DebugLog(
                "[3B75.1] Winter Scout roll stopped: " +
                $"enemy={scout.name}, reason={reason}.");
            Trace(
                "roll stopped: " +
                $"enemy={scout.name}, reason={reason}.");
        }

        private static void StopAllRolls(string reason)
        {
            for (var index = ActiveScouts.Count - 1;
                 index >= 0;
                 index--)
            {
                var scout = ActiveScouts[index];
                if (scout == null)
                {
                    ActiveScouts.RemoveAt(index);
                    continue;
                }

                StopRoll(
                    scout,
                    GetState(scout),
                    reason);
                var driver = GetState(scout).Driver;
                if (driver != null)
                {
                    driver.enabled = false;
                }
            }
        }

        private static void ResetOnEnable(
            EnemyWinterLightningScout scout)
        {
            if (!IsTarget(scout))
            {
                return;
            }

            if (!ActiveScouts.Contains(scout))
            {
                ActiveScouts.Add(scout);
            }

            var state = GetState(scout);
            StopRoll(scout, state, "enabled");
            state.NextEscapeRollTime = 0f;
            state.PendingMortarRoll = false;
            state.EscapeCooldownSkipLogged = false;
            state.LastActiveRoutineBeatTime = Time.time;
            state.InvincibilityApplied = false;
            EnsureDriver(scout);
            Plugin.DebugLog(
                "[3B75.1] Winter Scout enabled: " +
                $"enemy={scout.name}, active={IsEnabled}.");
            Trace(
                $"instance enabled: enemy={scout.name}, " +
                $"active={IsEnabled}.");
        }

        private static void ResetOnDisable(
            EnemyWinterLightningScout scout)
        {
            if (!IsTarget(scout))
            {
                return;
            }

            var state = GetState(scout);
            StopRoll(scout, state, "disabled");
            state.NextEscapeRollTime = 0f;
            state.PendingMortarRoll = false;
            state.LastActiveRoutineBeatTime = 0f;
            if (state.Driver != null)
            {
                state.Driver.enabled = false;
            }

            ActiveScouts.Remove(scout);
        }

        internal static void ObserveEscapeRoll(
            EnemyWinterLightningScout scout)
        {
            if (!initialized ||
                !IsEnabled)
            {
                return;
            }

            var state = GetState(scout);
            if (!IsTarget(scout))
            {
                return;
            }

            if (GetActionStateRejection(scout) != null)
            {
                return;
            }

            if (state.Rolling ||
                IsAttacking(scout) ||
                scout.state.CURRENT_STATE !=
                    StateMachine.State.Idle)
            {
                return;
            }

            var player = FindClosestPlayer(scout);
            if (player == null ||
                Vector3.Distance(
                    scout.transform.position,
                    player.transform.position) >
                    EscapeRadius)
            {
                state.EscapeCooldownSkipLogged = false;
                return;
            }

            var remaining =
                state.NextEscapeRollTime - Time.time;
            if (remaining > 0f)
            {
                if (!state.EscapeCooldownSkipLogged)
                {
                    state.EscapeCooldownSkipLogged = true;
                    Trace(
                        "escape roll skipped by cooldown: " +
                        $"enemy={scout.name}, " +
                        $"remaining={remaining:F2}s, " +
                        DescribeRuntimeState(scout) + ".");
                }
                return;
            }

            state.EscapeCooldownSkipLogged = false;
            if (TryStartRoll(
                    scout,
                    RollTrigger.Escape))
            {
                return;
            }

            Trace(
                "escape roll rejected: " +
                $"enemy={scout.name}, " +
                $"rolling={state.Rolling}, " +
                $"attacking={IsAttacking(scout)}, " +
                $"state={(scout.state != null ? scout.state.CURRENT_STATE.ToString() : "<none>")}.");
        }

        private static void ObserveMortarRequest(
            EnemyScuttleScout scout)
        {
            var winterScout =
                scout as EnemyWinterLightningScout;
            if (!initialized ||
                !IsEnabled ||
                !IsTarget(winterScout))
            {
                return;
            }

            GetState(winterScout).PendingMortarRoll = true;
            Trace(
                "mortar roll pending: " +
                $"enemy={winterScout.name}.");
        }

        private static void ObserveMortarLaunch(
            Health owner)
        {
            if (!initialized ||
                !IsEnabled ||
                owner == null)
            {
                return;
            }

            var scout =
                owner.GetComponent<EnemyWinterLightningScout>();
            if (!IsTarget(scout))
            {
                return;
            }

            var state = GetState(scout);
            if (!state.PendingMortarRoll)
            {
                return;
            }

            state.PendingMortarRoll = false;
            TryStartRoll(
                scout,
                RollTrigger.AfterMortar);
        }

        private static void ClearMortarRequest(
            object stateMachine)
        {
            if (stateMachine == null ||
                MortarOwnerField == null)
            {
                return;
            }

            var scout =
                MortarOwnerField.GetValue(stateMachine)
                    as EnemyWinterLightningScout;
            if (scout != null)
            {
                GetState(scout).PendingMortarRoll = false;
            }
        }

        private static bool SuppressAttackDuringRoll(
            EnemyScuttleScout scout)
        {
            var winterScout =
                scout as EnemyWinterLightningScout;
            return initialized &&
                IsEnabled &&
                IsTarget(winterScout) &&
                GetState(winterScout).Rolling;
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                System.IO.Directory.CreateDirectory(directory);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(
                        directory,
                        "3b75.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            nameof(EnemyScuttleSwiper.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyScuttleSwiper __instance)
            {
                var scout =
                    __instance as EnemyWinterLightningScout;
                if (scout != null)
                {
                    ResetOnEnable(scout);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            nameof(EnemyScuttleSwiper.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyScuttleSwiper __instance)
            {
                var scout =
                    __instance as EnemyWinterLightningScout;
                if (scout != null)
                {
                    ResetOnDisable(scout);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleScout),
            "CloseCombatAttack")]
        private static class CloseCombatGatePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyScuttleScout __instance)
            {
                return !SuppressAttackDuringRoll(
                    __instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleScout),
            "ShouldMortar")]
        private static class MortarGatePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyScuttleScout __instance)
            {
                return !SuppressAttackDuringRoll(
                    __instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleScout),
            "DoThrowMortar")]
        private static class MortarRequestPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyScuttleScout __instance)
            {
                ObserveMortarRequest(__instance);
            }
        }

        [HarmonyPatch(
            typeof(MortarBomb),
            nameof(MortarBomb.Play))]
        private static class MortarLaunchPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                Health owner)
            {
                ObserveMortarLaunch(owner);
            }
        }

        [HarmonyPatch]
        private static class CloseCombatCompletedPatch
        {
            private static MethodBase TargetMethod()
            {
                var nestedTypes = typeof(EnemyScuttleScout)
                    .GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                for (var index = 0;
                     index < nestedTypes.Length;
                     index++)
                {
                    var type = nestedTypes[index];
                    if (type.Name.IndexOf(
                            "CloseCombatAttack",
                            StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    var ownerField =
                        AccessTools.Field(type, "<>4__this");
                    var moveNext = AccessTools.Method(
                        type,
                        "MoveNext");
                    if (ownerField == null ||
                        moveNext == null)
                    {
                        continue;
                    }

                    CloseCombatOwnerField = ownerField;
                    return moveNext;
                }

                Plugin.Log?.LogError(
                    "[3B75.1] EnemyScuttleScout " +
                    "CloseCombatAttack state machine was not found.");
                return null;
            }

            [HarmonyPostfix]
            private static void Postfix(
                object __instance,
                bool __result)
            {
                if (__result ||
                    __instance == null ||
                    CloseCombatOwnerField == null)
                {
                    return;
                }

                var scout =
                    CloseCombatOwnerField.GetValue(__instance)
                        as EnemyWinterLightningScout;
                if (scout != null)
                {
                    TryStartRoll(
                        scout,
                        RollTrigger.AfterMelee);
                }
            }
        }

        [HarmonyPatch]
        private static class MortarCompletedPatch
        {
            private static MethodBase TargetMethod()
            {
                var nestedTypes = typeof(EnemyScuttleScout)
                    .GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                for (var index = 0;
                     index < nestedTypes.Length;
                     index++)
                {
                    var type = nestedTypes[index];
                    if (type.Name.IndexOf(
                            "DoThrowMortar",
                            StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    var ownerField =
                        AccessTools.Field(type, "<>4__this");
                    var moveNext = AccessTools.Method(
                        type,
                        "MoveNext");
                    if (ownerField == null ||
                        moveNext == null)
                    {
                        continue;
                    }

                    MortarOwnerField = ownerField;
                    return moveNext;
                }

                Plugin.Log?.LogError(
                    "[3B75.1] EnemyScuttleScout " +
                    "DoThrowMortar state machine was not found.");
                return null;
            }

            [HarmonyPostfix]
            private static void Postfix(
                object __instance,
                bool __result)
            {
                if (!__result)
                {
                    ClearMortarRequest(__instance);
                }
            }
        }

        [HarmonyPatch]
        private static class ActiveRoutineBeatPatch
        {
            private static MethodBase TargetMethod()
            {
                var nestedTypes = typeof(EnemyScuttleScout)
                    .GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                for (var index = 0;
                     index < nestedTypes.Length;
                     index++)
                {
                    var type = nestedTypes[index];
                    if (type.Name.IndexOf(
                            "ActiveRoutine",
                            StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    var ownerField =
                        AccessTools.Field(type, "<>4__this");
                    var moveNext = AccessTools.Method(
                        type,
                        "MoveNext");
                    var activeRoutine = AccessTools.Method(
                        typeof(EnemyScuttleScout),
                        "ActiveRoutine");
                    if (ownerField == null ||
                        moveNext == null ||
                        activeRoutine == null)
                    {
                        continue;
                    }

                    ActiveRoutineOwnerField = ownerField;
                    ActiveRoutineMethod = activeRoutine;
                    return moveNext;
                }

                Plugin.Log?.LogError(
                    "[3B75.1] EnemyScuttleScout " +
                    "ActiveRoutine state machine was not found.");
                return null;
            }

            [HarmonyPostfix]
            private static void Postfix(
                object __instance,
                bool __result)
            {
                if (__instance == null ||
                    ActiveRoutineOwnerField == null)
                {
                    return;
                }

                var scout =
                    ActiveRoutineOwnerField.GetValue(__instance)
                        as EnemyWinterLightningScout;
                if (scout == null)
                {
                    return;
                }

                GetState(scout).LastActiveRoutineBeatTime =
                    __result ? Time.time : 0f;
            }
        }
    }

    internal sealed class EnemyWinterScoutRollDriver :
        MonoBehaviour
    {
        internal EnemyWinterLightningScout Scout;

        private void Update()
        {
            EnemyWinterScoutRollMechanic
                .ObserveEscapeRoll(Scout);
            EnemyWinterScoutRollMechanic
                .EnsureNativeRoutineRunning(Scout);
        }
    }
}
