using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyPatrolWormLandingSlowMechanic
    {
        private const string TargetName =
            "Enemy Forest Patrol Worm";
        private const float LandingSlowMultiplier = 0.01f;
        private const float NativeLandingShakeDuration = 0.3f;
        private const float InverseRecoverySharpness = 5f;

        private static readonly ConditionalWeakTable<
            object,
            DiveState> DiveStates =
                new ConditionalWeakTable<object, DiveState>();

        private static readonly AccessTools.FieldRef<
            PlayerController,
            UnitObject> PlayerUnit =
                AccessTools.FieldRefAccess<
                    PlayerController,
                    UnitObject>(
                        "unitObject");

        private static readonly AccessTools.FieldRef<
            PlayerController,
            PlayerFarming> ControllerPlayer =
                AccessTools.FieldRefAccess<
                    PlayerController,
                    PlayerFarming>(
                        "playerFarming");

        private static readonly AccessTools.FieldRef<
            PlayerController,
            StateMachine> ControllerState =
                AccessTools.FieldRefAccess<
                    PlayerController,
                    StateMachine>(
                        "state");

        private static FieldInfo DiveMoveOwnerField;
        private static bool initialized;
        private static float slowStartedTime = -1f;
        private static float slowUntilTime = -1f;
        private static float activeWindowDuration;
        private static bool movementApplicationLogged;

        private sealed class DiveState
        {
            internal bool Observed;
            internal bool WasLanding;
        }

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B67.0] Patrol Worm landing slow armed: " +
                $"target={TargetName}, multiplier={LandingSlowMultiplier:F2}, " +
                "window=native landing screenshake, " +
                $"duration={NativeLandingShakeDuration:F3}s, " +
                $"curve=inverse(k={InverseRecoverySharpness:F1}).");
            Trace(
                "module initialized: sequence=69, " +
                $"multiplier={LandingSlowMultiplier:F2}, " +
                "window=native landing screenshake, " +
                $"duration={NativeLandingShakeDuration:F3}s, " +
                $"curve=inverse(k={InverseRecoverySharpness:F1}).");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ClearActiveWindow("difficulty disabled");
            }
        }

        private static float GetCurrentSlowMultiplier(float now)
        {
            if (activeWindowDuration <= 0f ||
                now >= slowUntilTime)
            {
                return 1f;
            }

            var progress = Mathf.Clamp01(
                (now - slowStartedTime) /
                activeWindowDuration);
            var raw = 1f /
                (1f + InverseRecoverySharpness * progress);
            var rawEnd = 1f /
                (1f + InverseRecoverySharpness);
            var normalizedDebuff =
                (raw - rawEnd) /
                (1f - rawEnd);
            return 1f -
                (1f - LandingSlowMultiplier) *
                normalizedDebuff;
        }

        private static void MaintainPlayerMovement(
            PlayerController controller)
        {
            if (controller == null)
            {
                return;
            }

            if (!IsSlowActive())
            {
                if (movementApplicationLogged &&
                    slowUntilTime >= 0f &&
                    Time.time >= slowUntilTime)
                {
                    movementApplicationLogged = false;
                    Plugin.DebugLog(
                        "[3B67.0] Player landing slow restored: " +
                        $"expiredAt={slowUntilTime:F3}, " +
                        $"window={activeWindowDuration:F3}s.");
                    Trace(
                        "player landing slow restored: " +
                        $"expiredAt={slowUntilTime:F3}, " +
                        $"window={activeWindowDuration:F3}s.");
                }
                return;
            }

            var now = Time.time;
            var slowMultiplier =
                GetCurrentSlowMultiplier(now);
            if (slowMultiplier >= 1f)
            {
                return;
            }

            var state = ControllerState(controller);
            if (state == null ||
                state.CURRENT_STATE !=
                    StateMachine.State.Moving)
            {
                return;
            }

            var unit = PlayerUnit(controller);
            if (unit == null ||
                (unit.vx == 0f && unit.vy == 0f))
            {
                return;
            }

            var nativeVx = unit.vx;
            var nativeVy = unit.vy;
            // Apply the short inverse curve directly to this frame's
            // movement output before UnitObject.FixedUpdate consumes it.
            unit.vx *= slowMultiplier;
            unit.vy *= slowMultiplier;

            var player = ControllerPlayer(controller);
            if (player != null &&
                player.Spine != null &&
                player.Spine.AnimationState != null)
            {
                player.Spine.AnimationState.TimeScale *=
                    slowMultiplier;
            }

            if (!movementApplicationLogged)
            {
                movementApplicationLogged = true;
                Plugin.DebugLog(
                    "[3B67.0] Player landing slow applied: " +
                    $"velocity=({nativeVx:F3},{nativeVy:F3})->" +
                    $"({unit.vx:F3},{unit.vy:F3}), " +
                    $"elapsed={now - slowStartedTime:F3}s, " +
                    $"multiplier={slowMultiplier:F3}, curve=inverse.");
                Trace(
                    "player movement application: " +
                    $"native=({nativeVx:F3},{nativeVy:F3}), " +
                    $"slowed=({unit.vx:F3},{unit.vy:F3}), " +
                    $"elapsed={now - slowStartedTime:F3}s, " +
                    $"multiplier={slowMultiplier:F3}, curve=inverse.");
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            ClearActiveWindow("plugin shutdown");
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
                        "3b67.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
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

        private static bool IsTarget(EnemyPatroller enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static bool IsLanding(EnemyPatroller enemy)
        {
            if (enemy == null || enemy.Spine == null)
            {
                return false;
            }

            var track = enemy.Spine.AnimationState.GetCurrent(0);
            return track != null &&
                track.Animation != null &&
                string.Equals(
                    track.Animation.Name,
                    "land",
                    StringComparison.Ordinal);
        }

        private static void BeginLandingWindow(
            EnemyPatroller enemy,
            float duration)
        {
            if (!IsEnabled ||
                !GameManager.RoomActive ||
                duration <= 0f)
            {
                return;
            }

            var now = Time.time;
            var wasActive = now < slowUntilTime;
            // CameraManager's duration coroutine uses scaled Time.deltaTime.
            slowStartedTime = now;
            slowUntilTime = now + duration;
            activeWindowDuration = duration;
            movementApplicationLogged = false;

            Plugin.DebugLog(
                "[3B67.0] Sequence 69 landing slow started: " +
                $"enemy={enemy.name}, duration={duration:F3}s, " +
                $"expiresAt={slowUntilTime:F3}, " +
                $"multiplier={LandingSlowMultiplier:F2}, " +
                $"overlap={wasActive}, curve=inverse.");

            Trace(
                "landing shake matched: " +
                $"enemy={enemy.name}, duration={duration:F3}s, " +
                $"overlap={wasActive}, expiresAt={slowUntilTime:F3}, " +
                $"multiplier={LandingSlowMultiplier:F2}, " +
                $"curve=inverse(k={InverseRecoverySharpness:F1}).");
        }

        private static bool IsSlowActive()
        {
            return initialized &&
                IsEnabled &&
                GameManager.RoomActive &&
                Time.time < slowUntilTime;
        }

        private static void ClearActiveWindow(string reason)
        {
            var wasActive =
                slowUntilTime >= 0f &&
                Time.time < slowUntilTime;
            slowStartedTime = -1f;
            slowUntilTime = -1f;
            activeWindowDuration = 0f;
            movementApplicationLogged = false;

            if (wasActive)
            {
                Plugin.DebugLog(
                    "[3B67.0] Sequence 69 landing slow cleared: " +
                    $"reason={reason}.");
                Trace(
                    $"landing slow cleared: reason={reason}.");
            }
        }

        private static void ObserveDiveMove(
            object stateMachine)
        {
            if (stateMachine == null ||
                DiveMoveOwnerField == null)
            {
                return;
            }

            var enemy =
                DiveMoveOwnerField.GetValue(stateMachine)
                    as EnemyPatroller;
            var state = DiveStates.GetOrCreateValue(stateMachine);
            if (!initialized ||
                !IsTarget(enemy))
            {
                state.WasLanding = false;
                return;
            }

            if (!state.Observed)
            {
                state.Observed = true;
                Plugin.DebugLog(
                    "[3B67.0] Sequence 69 dive routine observed: " +
                    $"enemy={enemy.name}, active={IsEnabled}.");
                Trace(
                    "sequence 69 dive routine observed: " +
                    $"enemy={enemy.name}, active={IsEnabled}.");
            }

            if (!IsEnabled)
            {
                state.WasLanding = false;
                return;
            }

            var landing = IsLanding(enemy);
            if (landing && !state.WasLanding)
            {
                BeginLandingWindow(
                    enemy,
                    NativeLandingShakeDuration);
            }
            state.WasLanding = landing;
        }

        [HarmonyPatch]
        private static class DiveMoveStateMachinePatch
        {
            // 69 and 94 share EnemyPatroller. The iterator's <>4__this
            // identifies the exact instance that entered this dive routine.
            private static MethodBase TargetMethod()
            {
                var nestedTypes = typeof(EnemyPatroller)
                    .GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                for (var index = 0;
                     index < nestedTypes.Length;
                     index++)
                {
                    var type = nestedTypes[index];
                    if (type.Name.IndexOf(
                            "DiveMoveRoutine",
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

                    DiveMoveOwnerField = ownerField;
                    return moveNext;
                }

                Plugin.Log?.LogError(
                    "[3B67.0] EnemyPatroller DiveMoveRoutine " +
                    "state machine was not found.");
                return null;
            }

            [HarmonyPostfix]
            private static void Postfix(object __instance)
            {
                ObserveDiveMove(__instance);
            }
        }

        [HarmonyPatch(typeof(PlayerController), "Update")]
        private static class PlayerMovementPatch
        {
            [HarmonyPostfix]
            private static void Postfix(PlayerController __instance)
            {
                MaintainPlayerMovement(__instance);
            }
        }
    }
}
