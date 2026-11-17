using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyPatrolWormVariantMechanic
    {
        private const string TargetName =
            "Enemy Forest Patrol Worm Variant";
        private const float AttackTriggerRangeMultiplier = 1.5f;
        private const float JumpDistanceMultiplier = 1.5f;
        private const float JumpMoveSpeedMultiplier = 2f;
        private const float NativeJumpDistance = 4f;
        private const float JumpCollisionRadius = 0.2f;

        private sealed class PatrolState
        {
            internal bool ValuesCaptured;
            internal bool Active;
            internal float OriginalAttackTriggerRange;
            internal float OriginalMoveSpeed;
        }

        private static readonly ConditionalWeakTable<
            EnemyPatroller,
            PatrolState> States =
                new ConditionalWeakTable<
                    EnemyPatroller,
                    PatrolState>();

        private static readonly List<EnemyPatroller> ActiveEnemies =
            new List<EnemyPatroller>(4);

        private static readonly AccessTools.FieldRef<
            EnemyPatroller,
            Vector3> TargetPosition =
                AccessTools.FieldRefAccess<
                    EnemyPatroller,
                    Vector3>(
                        "TargetPosition");

        private static readonly AccessTools.FieldRef<
            EnemyPatroller,
            Vector2> LowestRoomBoundPoint =
                AccessTools.FieldRefAccess<
                    EnemyPatroller,
                    Vector2>(
                        "lowestRoomBoundPoint");

        private static readonly AccessTools.FieldRef<
            EnemyPatroller,
            Vector2> HighestRoomBoundPoint =
                AccessTools.FieldRefAccess<
                    EnemyPatroller,
                    Vector2>(
                        "highestRoomBoundPoint");

        private static readonly AccessTools.FieldRef<
            EnemyPatroller,
            bool> IsOptimizationsInitialized =
                AccessTools.FieldRefAccess<
                    EnemyPatroller,
                    bool>(
                        "isOptimizationsInitialized");

        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B57.0] Sequence 94 armed: " +
                $"attackTrigger={AttackTriggerRangeMultiplier:F2}x, " +
                $"jumpDistance={JumpDistanceMultiplier:F2}x, " +
                $"moveSpeed={JumpMoveSpeedMultiplier:F2}x, " +
                "airtime=0.75x.");
            Trace(
                "module initialized: sequence=94; " +
                $"attackTrigger={AttackTriggerRangeMultiplier:F2}x, " +
                $"jumpDistance={JumpDistanceMultiplier:F2}x, " +
                $"moveSpeed={JumpMoveSpeedMultiplier:F2}x, " +
                "airtime=0.75x.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
                return;
            }

            foreach (var enemy in ActiveEnemies)
            {
                if (enemy != null)
                {
                    Apply(enemy);
                }
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            RestoreAll("plugin shutdown");
            ActiveEnemies.Clear();
        }

        private static PatrolState GetState(
            EnemyPatroller enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = Path.GetFullPath(
                    Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(
                        directory,
                        "3b57.0-runtime.log"),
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
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void Apply(EnemyPatroller enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.ValuesCaptured)
            {
                state.OriginalAttackTriggerRange =
                    enemy.AttackTriggerRange;
                state.OriginalMoveSpeed = enemy.MoveSpeed;
                state.ValuesCaptured = true;
            }

            enemy.AttackTriggerRange =
                state.OriginalAttackTriggerRange *
                AttackTriggerRangeMultiplier;
            enemy.MoveSpeed =
                state.OriginalMoveSpeed *
                JumpMoveSpeedMultiplier;
            state.Active = true;

            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            Plugin.DebugLog(
                "[3B57.0] Sequence 94 armed instance: " +
                $"enemy={enemy.name}, " +
                $"attackTrigger=" +
                $"{state.OriginalAttackTriggerRange:F2}->" +
                $"{enemy.AttackTriggerRange:F2}, " +
                $"moveSpeed=" +
                $"{state.OriginalMoveSpeed:F2}->" +
                $"{enemy.MoveSpeed:F2}, " +
                $"jumpDistance={NativeJumpDistance:F2}->" +
                $"{GetJumpDistance():F2}, " +
                $"airtime=0.75x.");
            Trace(
                "target enabled: " +
                $"enemy={enemy.name}, " +
                $"attackTrigger=" +
                $"{state.OriginalAttackTriggerRange:F2}->" +
                $"{enemy.AttackTriggerRange:F2}, " +
                $"moveSpeed=" +
                $"{state.OriginalMoveSpeed:F2}->" +
                $"{enemy.MoveSpeed:F2}, " +
                $"jumpDistance={NativeJumpDistance:F2}->" +
                $"{GetJumpDistance():F2}.");
        }

        private static void Restore(
            EnemyPatroller enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.Active)
            {
                return;
            }

            enemy.AttackTriggerRange =
                state.OriginalAttackTriggerRange;
            enemy.MoveSpeed = state.OriginalMoveSpeed;
            state.Active = false;

            Plugin.DebugLog(
                "[3B57.0] Sequence 94 restored: " +
                $"enemy={enemy.name}, reason={reason}, " +
                $"attackTrigger={enemy.AttackTriggerRange:F2}, " +
                $"moveSpeed={enemy.MoveSpeed:F2}.");
            Trace(
                "target restored: " +
                $"enemy={enemy.name}, reason={reason}, " +
                $"attackTrigger={enemy.AttackTriggerRange:F2}, " +
                $"moveSpeed={enemy.MoveSpeed:F2}.");
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveEnemies.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveEnemies[index];
                if (enemy == null)
                {
                    ActiveEnemies.RemoveAt(index);
                    continue;
                }

                Restore(enemy, reason);
            }
        }

        private static float GetJumpDistance()
        {
            return NativeJumpDistance *
                JumpDistanceMultiplier;
        }

        private static bool TryGetExtendedJumpPosition(
            EnemyPatroller enemy)
        {
            var closestTarget = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (closestTarget == null)
            {
                return false;
            }

            var distance = GetJumpDistance();
            var angle =
                Utils.GetAngle(
                    enemy.transform.position,
                    closestTarget.transform.position) *
                Mathf.Deg2Rad;
            var firstAttempt = true;
            for (var attempt = 0; attempt < 2; attempt++)
            {
                if (!firstAttempt)
                {
                    angle +=
                        UnityEngine.Random.Range(-90, 90) *
                        Mathf.Deg2Rad;
                }
                firstAttempt = false;

                var candidate =
                    enemy.transform.position +
                    new Vector3(
                        distance * Mathf.Cos(angle),
                        distance * Mathf.Sin(angle));
                var blocked = false;
                if (IsOptimizationsInitialized(enemy))
                {
                    var point = (Vector2)candidate;
                    var low =
                        LowestRoomBoundPoint(enemy);
                    var high =
                        HighestRoomBoundPoint(enemy);
                    blocked =
                        point.x <= low.x ||
                        point.x >= high.x ||
                        point.y <= low.y ||
                        point.y >= high.y;
                }
                else if (Physics2D.CircleCast(
                        enemy.transform.position,
                        JumpCollisionRadius,
                        Vector3.Normalize(
                            candidate -
                            enemy.transform.position),
                        distance,
                        enemy.layerToCheck).collider != null)
                {
                    blocked = true;
                }

                if (!blocked)
                {
                    TargetPosition(enemy) = candidate;
                    Trace(
                        "extended jump target: " +
                        $"enemy={enemy.name}, " +
                        $"from={enemy.transform.position}, " +
                        $"to={candidate}, " +
                        $"distance={distance:F2}.");
                    return true;
                }

                angle = 180f - angle;
            }

            return false;
        }

        [HarmonyPatch(
            typeof(EnemyPatroller),
            "GetNewPlayerPosition")]
        private static class GetNewPlayerPositionPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyPatroller __instance,
                ref bool __result)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance))
                {
                    return true;
                }

                __result =
                    TryGetExtendedJumpPosition(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyPatroller),
            nameof(EnemyPatroller.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyPatroller __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                if (!ActiveEnemies.Contains(__instance))
                {
                    ActiveEnemies.Add(__instance);
                }

                if (IsEnabled)
                {
                    Apply(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyPatroller),
            nameof(EnemyPatroller.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyPatroller __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Restore(
                    __instance,
                    "enemy disabled");
                ActiveEnemies.Remove(__instance);
            }
        }
    }
}
