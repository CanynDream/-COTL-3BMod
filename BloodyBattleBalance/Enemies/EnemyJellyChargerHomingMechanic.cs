using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyJellyChargerHomingMechanic
    {
        private const float MaximumTurnRateDegreesPerSecond = 60f;

        private sealed class HomingState
        {
            internal bool Active;
            internal bool LoggedStart;
            internal float StartAngle;
            internal string TargetName;
        }

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Forest Charger", true },
                { "Enemy Forest Exploding Charger", true }
            };

        private static readonly ConditionalWeakTable<
            EnemyJellyCharger,
            HomingState> States =
                new ConditionalWeakTable<
                    EnemyJellyCharger,
                    HomingState>();

        private static readonly List<EnemyJellyCharger> ActiveChargers =
            new List<EnemyJellyCharger>(8);

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(
                typeof(EnemyChaser),
                "targetObject");

        private static readonly AccessTools.FieldRef<
            EnemyJellyCharger,
            bool> ChargeAttacking =
                AccessTools.FieldRefAccess<
                    EnemyJellyCharger,
                    bool>("chargeAttacking");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            if (TargetObjectField == null)
            {
                Debug.LogError(
                    "[3B52.2] EnemyChaser.targetObject was not " +
                    "found; sequence 84/85 homing will be skipped.");
                return;
            }

            Plugin.DebugLog(
                "[3B52.2] Sequence 84/85 charge homing " +
                "armed: targets=Enemy Forest Charger, " +
                "Enemy Forest Exploding Charger, " +
                $"maximumTurnRate=" +
                $"{MaximumTurnRateDegreesPerSecond:F1}deg/s, " +
                "native charge speed and timing preserved.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
            }
        }

        internal static void Shutdown()
        {
            RestoreAll("plugin shutdown");
        }

        private static HomingState GetState(
            EnemyJellyCharger enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static string NormalizeTargetName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();

            // Test-room spawns prefix the prefab name with "[index]".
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
            EnemyJellyCharger enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        private static Health GetTarget(
            EnemyJellyCharger enemy)
        {
            var target =
                TargetObjectField.GetValue(enemy) as Health;
            if (target == null ||
                !target.gameObject.activeInHierarchy ||
                target.team != Health.Team.PlayerTeam ||
                target.CurrentHP <= 0f)
            {
                return null;
            }

            return target;
        }

        private static void ApplyHoming(
            EnemyJellyCharger enemy)
        {
            var state = GetState(enemy);
            var shouldHome =
                IsEnabled &&
                IsTarget(enemy) &&
                enemy.state != null &&
                enemy.Spine != null &&
                ChargeAttacking(enemy);

            Health target = null;
            if (shouldHome)
            {
                target = GetTarget(enemy);
                shouldHome = target != null;
            }

            if (!shouldHome)
            {
                FinishHoming(enemy, state);
                return;
            }

            var scaledDeltaTime =
                Time.deltaTime *
                enemy.Spine.timeScale;
            if (scaledDeltaTime <= 0f ||
                float.IsNaN(scaledDeltaTime) ||
                float.IsInfinity(scaledDeltaTime))
            {
                return;
            }

            var desiredAngle = Utils.GetAngle(
                enemy.transform.position,
                target.transform.position);
            var currentAngle = enemy.state.facingAngle;
            var nextAngle = Mathf.MoveTowardsAngle(
                currentAngle,
                desiredAngle,
                MaximumTurnRateDegreesPerSecond *
                scaledDeltaTime);

            enemy.state.facingAngle = nextAngle;
            enemy.state.LookAngle = nextAngle;

            if (!state.Active)
            {
                state.Active = true;
                state.StartAngle = currentAngle;
                state.TargetName = target.name;
                if (!ActiveChargers.Contains(enemy))
                {
                    ActiveChargers.Add(enemy);
                }
            }

            if (!state.LoggedStart)
            {
                state.LoggedStart = true;
                Plugin.DebugLog(
                    "[3B52.2] Charge homing started: " +
                    $"enemy={enemy.name}, " +
                    $"target={state.TargetName}, " +
                    $"time={Time.time:F3}, " +
                    $"startAngle={state.StartAngle:F2}, " +
                    $"maximumTurnRate=" +
                    $"{MaximumTurnRateDegreesPerSecond:F1}deg/s.");
            }
        }

        private static void FinishHoming(
            EnemyJellyCharger enemy,
            HomingState state)
        {
            if (!state.Active)
            {
                return;
            }

            state.Active = false;
            state.LoggedStart = false;
            ActiveChargers.Remove(enemy);

            if (enemy != null &&
                enemy.state != null)
            {
                Plugin.DebugLog(
                    "[3B52.2] Charge homing ended: " +
                    $"enemy={enemy.name}, " +
                    $"target={state.TargetName}, " +
                    $"time={Time.time:F3}, " +
                    $"correction=" +
                    $"{Mathf.DeltaAngle(state.StartAngle, enemy.state.facingAngle):F2}deg.");
            }
            state.TargetName = string.Empty;
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveChargers.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveChargers[index];
                if (enemy == null)
                {
                    ActiveChargers.RemoveAt(index);
                    continue;
                }

                FinishHoming(enemy, GetState(enemy));
            }

            Plugin.DebugLog(
                $"[3B52.2] Charge homing cleared: " +
                $"reason={reason}.");
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.Update))]
        private static class ChargingHomingPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyJellyCharger __instance)
            {
                ApplyHoming(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyJellyCharger), "ChargeAtTarget")]
        private static class StartHomingOnLaunchPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                // ChargeAtTarget flips chargeAttacking before the same
                // Update iteration performs its first charge move.
                ApplyHoming(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.OnEnable))]
        private static class ResetOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                var state = GetState(__instance);
                state.Active = false;
                state.LoggedStart = false;
                state.TargetName = string.Empty;
                ActiveChargers.Remove(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.OnDisable))]
        private static class FinishOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                FinishHoming(
                    __instance,
                    GetState(__instance));
            }
        }
    }
}
