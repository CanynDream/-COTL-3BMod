using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWormTurretVariantMechanic
    {
        private const string Target63Name =
            "Enemy Forest Burrowing Spiker Worm";
        private const string Target64Name =
            "Enemy Forest Burrowing Worm";
        private const string Target65Name =
            "Enemy Forest Burrowing Worm Chaser";
        private const float Target63MoveSpeed = 5f;
        private const float Target63MoveDelay = 1f;
        private const float Target63DistanceMultiplier = 2f;
        private const float Target65MoveDelay = 1.5f;
        private const float Target64ShotMultiplier = 2f;
        private const float Target64GravityMultiplier = 1.2f;
        private const float Target64MoveSpeed = 6f;
        private const float Target64ArcMultiplier = 1.5f;
        private const float Target65PathDistance = 999f;
        private const int Target65VisionRange = 999;

        private sealed class MechanicState
        {
            internal bool Applied;
            internal bool LoggedApply;
            internal float OriginalMoveSpeed;
            internal float OriginalMoveDelay;
            internal Vector2 OriginalDistanceRange;
            internal float OriginalChanceToPath;
            internal float OriginalMinimumPlayerDistance;
            internal float OriginalDistanceToPathTowardsPlayer;
            internal int OriginalVisionRange;
            internal float OriginalNumberOfShotsToFire;
            internal float OriginalGravSpeed;
            internal float OriginalArc;
        }

        private static readonly ConditionalWeakTable<
            EnemyWormTurret,
            MechanicState> States =
                new ConditionalWeakTable<
                    EnemyWormTurret,
                    MechanicState>();

        private static readonly List<EnemyWormTurret> ActiveEnemies =
            new List<EnemyWormTurret>(8);

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B66.1] Worm variants armed: " +
                "63 moveSpeed=5.00, moveDelay=1.00 and distance=2x; " +
                "64 shots=2x, gravity=1.2x, moveSpeed=6.00 and arc=1.5x; " +
                "65 emergeDistance=2.00 and moveDelay=1.50.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
                return;
            }

            foreach (var health in Health.team2)
            {
                if (health == null)
                {
                    continue;
                }

                var enemy =
                    health.GetComponent<EnemyWormTurret>();
                if (enemy != null &&
                    enemy.health != null &&
                    enemy.health.CurrentHP > 0f)
                {
                    Maintain(enemy);
                }
            }
        }

        internal static void Shutdown()
        {
            RestoreAll("plugin shutdown");
        }

        private static MechanicState GetState(
            EnemyWormTurret enemy)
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

        private static bool IsTarget63(EnemyWormTurret enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    Target63Name,
                    StringComparison.Ordinal);
        }

        private static bool IsTarget65(EnemyWormTurret enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    Target65Name,
                    StringComparison.Ordinal);
        }

        private static bool IsTarget64(EnemyWormTurret enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    Target64Name,
                    StringComparison.Ordinal);
        }

        private static void Maintain(EnemyWormTurret enemy)
        {
            if (IsTarget63(enemy))
            {
                if (IsEnabled)
                {
                    ApplyTarget63(enemy);
                }
                else
                {
                    Restore(enemy);
                }

                return;
            }

            if (IsTarget65(enemy))
            {
                if (IsEnabled)
                {
                    ApplyTarget65(enemy);
                }
                else
                {
                    Restore(enemy);
                }
            }

            if (IsTarget64(enemy))
            {
                if (IsEnabled)
                {
                    ApplyTarget64(enemy);
                }
                else
                {
                    Restore(enemy);
                }
            }
        }

        private static void ApplyTarget63(EnemyWormTurret enemy)
        {
            var state = CaptureState(enemy);
            enemy.MoveSpeed = Target63MoveSpeed;
            enemy.MoveDelay = Target63MoveDelay;
            enemy.DistanceRange =
                state.OriginalDistanceRange *
                Target63DistanceMultiplier;
            RegisterActive(enemy, state);

            if (!state.LoggedApply)
            {
                state.LoggedApply = true;
                Plugin.Log?.LogInfo(
                    "[3B66.1] Sequence 63 armed: " +
                    $"moveSpeed={state.OriginalMoveSpeed:F2}->" +
                    $"{enemy.MoveSpeed:F2}, " +
                    $"moveDelay={state.OriginalMoveDelay:F2}->" +
                    $"{enemy.MoveDelay:F2}, " +
                    $"distanceRange=" +
                    $"{state.OriginalDistanceRange}->" +
                    $"{enemy.DistanceRange}.");
            }
        }

        private static void ApplyTarget65(EnemyWormTurret enemy)
        {
            var state = CaptureState(enemy);
            enemy.ChanceToPathTowardsPlayer = 1f;
            enemy.MinimumPlayerDistance = 0f;
            enemy.DistanceToPathTowardsPlayer =
                Target65PathDistance;
            enemy.VisionRange = Target65VisionRange;
            enemy.MoveDelay = Target65MoveDelay;
            UpdateTarget65Position(enemy);
            RegisterActive(enemy, state);

            if (!state.LoggedApply)
            {
                state.LoggedApply = true;
                Plugin.Log?.LogInfo(
                    "[3B66.1] Sequence 65 tracking armed: " +
                    $"chance={state.OriginalChanceToPath:F2}->1.00, " +
                    $"minimumDistance=" +
                    $"{state.OriginalMinimumPlayerDistance:F2}->0.00, " +
                    $"pathDistance=" +
                    $"{state.OriginalDistanceToPathTowardsPlayer:F2}->" +
                    $"{Target65PathDistance:F2}, " +
                    $"moveDelay={state.OriginalMoveDelay:F2}->" +
                    $"{Target65MoveDelay:F2}, " +
                    $"vision={state.OriginalVisionRange}->" +
                    $"{Target65VisionRange}.");
            }
        }

        private static void ApplyTarget64(EnemyWormTurret enemy)
        {
            var state = CaptureState(enemy);
            enemy.NumberOfShotsToFire =
                state.OriginalNumberOfShotsToFire *
                Target64ShotMultiplier;
            enemy.GravSpeed =
                state.OriginalGravSpeed *
                Target64GravityMultiplier;
            enemy.MoveSpeed = Target64MoveSpeed;
            enemy.Arc =
                state.OriginalArc *
                Target64ArcMultiplier;
            RegisterActive(enemy, state);

            if (!state.LoggedApply)
            {
                state.LoggedApply = true;
                Plugin.Log?.LogInfo(
                    "[3B66.2] Sequence 64 armed: " +
                    $"shots={state.OriginalNumberOfShotsToFire:F2}->" +
                    $"{enemy.NumberOfShotsToFire:F2}, " +
                    $"gravity={state.OriginalGravSpeed:F2}->" +
                    $"{enemy.GravSpeed:F2}, " +
                    $"moveSpeed={state.OriginalMoveSpeed:F2}->" +
                    $"{enemy.MoveSpeed:F2}, " +
                    $"arc={state.OriginalArc:F2}->" +
                    $"{enemy.Arc:F2}.");
            }
        }

        private static void UpdateTarget65Position(
            EnemyWormTurret enemy)
        {
            var player =
                enemy.GetClosestTarget(false, true, true, false);
            if (player == null)
            {
                return;
            }

            var current = enemy.transform.position;
            var playerPosition = player.transform.position;
            var delta = playerPosition - current;
            delta.z = 0f;
            var distance = delta.magnitude;
            if (distance <= 0.01f)
            {
                enemy.TargetPosition = current;
                enemy.TargetPosition.z = 0f;
                return;
            }

            enemy.TargetPosition = playerPosition;
            enemy.TargetPosition.z = 0f;
        }

        private static MechanicState CaptureState(
            EnemyWormTurret enemy)
        {
            var state = GetState(enemy);
            if (state.Applied)
            {
                return state;
            }

            state.OriginalMoveSpeed = enemy.MoveSpeed;
            state.OriginalMoveDelay = enemy.MoveDelay;
            state.OriginalDistanceRange = enemy.DistanceRange;
            state.OriginalChanceToPath =
                enemy.ChanceToPathTowardsPlayer;
            state.OriginalMinimumPlayerDistance =
                enemy.MinimumPlayerDistance;
            state.OriginalDistanceToPathTowardsPlayer =
                enemy.DistanceToPathTowardsPlayer;
            state.OriginalVisionRange = enemy.VisionRange;
            state.OriginalNumberOfShotsToFire =
                enemy.NumberOfShotsToFire;
            state.OriginalGravSpeed = enemy.GravSpeed;
            state.OriginalArc = enemy.Arc;
            state.Applied = true;
            return state;
        }

        private static void RegisterActive(
            EnemyWormTurret enemy,
            MechanicState state)
        {
            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            state.Applied = true;
        }

        private static void Restore(EnemyWormTurret enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.Applied)
            {
                enemy.MoveSpeed = state.OriginalMoveSpeed;
                enemy.MoveDelay = state.OriginalMoveDelay;
                enemy.DistanceRange = state.OriginalDistanceRange;
                enemy.ChanceToPathTowardsPlayer =
                    state.OriginalChanceToPath;
                enemy.MinimumPlayerDistance =
                    state.OriginalMinimumPlayerDistance;
                enemy.DistanceToPathTowardsPlayer =
                    state.OriginalDistanceToPathTowardsPlayer;
                enemy.VisionRange = state.OriginalVisionRange;
                enemy.NumberOfShotsToFire =
                    state.OriginalNumberOfShotsToFire;
                enemy.GravSpeed = state.OriginalGravSpeed;
                enemy.Arc = state.OriginalArc;
                state.Applied = false;
            }

            ActiveEnemies.Remove(enemy);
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

                Restore(enemy);
            }

            Plugin.DebugLog(
                "[3B66.1] Worm variants restored: " +
                $"reason={reason}.");
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            nameof(EnemyWormTurret.OnEnable))]
        private static class ApplyOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                Maintain(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            nameof(EnemyWormTurret.Update))]
        private static class MaintainOnUpdatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                Maintain(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            nameof(EnemyWormTurret.OnDisable))]
        private static class RestoreOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                if (IsTarget63(__instance) ||
                    IsTarget64(__instance) ||
                    IsTarget65(__instance))
                {
                    Restore(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            "GetNewTargetPosition")]
        private static class Target65PositionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance,
                ref bool __result)
            {
                if (!IsEnabled ||
                    !IsTarget65(__instance))
                {
                    return;
                }

                var player =
                    __instance.GetClosestTarget(
                        false,
                        true,
                        true,
                        false);
                if (player == null)
                {
                    __result = false;
                    return;
                }

                UpdateTarget65Position(__instance);
                __result = true;
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            nameof(EnemyWormTurret.SpawnTrails))]
        private static class MarkTarget63TrailsPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                if (!IsEnabled ||
                    !IsTarget63(__instance))
                {
                    return;
                }

                foreach (var trail in __instance.Trails)
                {
                    if (trail == null)
                    {
                        continue;
                    }

                    var marker =
                        trail.GetComponent<
                            EnemyBurrowingTrail63DurationMarker>();
                    if (marker == null)
                    {
                        marker = trail.gameObject.AddComponent<
                            EnemyBurrowingTrail63DurationMarker>();
                    }

                    if (!marker.IsActive)
                    {
                        marker.Activate();
                    }
                }
            }
        }
    }
}
