using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHopperJumpMechanic
    {
        private const float MinimumDistanceMultiplier = 0.75f;
        private const float MaximumDistanceMultiplier = 1.50f;
        private const float FallbackPlayerBodyWidth = 0.6f;
        private const int DistanceCurveSamples = 32;

        private sealed class MechanicState
        {
            internal bool Active;
            internal float OriginalMaxSpeed;
            internal float OriginalHopMoveSpeed;
        }

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Forest Hopper", true },
                { "Enemy Forest Hopper Big", true },
                { "Enemy Forest Hopper Big Target", true },
                { "Enemy Forest Hopper Burp", true },
                { "Enemy Forest Mortar Hopper", true }
            };

        private static readonly ConditionalWeakTable<
            EnemyHopper,
            MechanicState> States =
                new ConditionalWeakTable<EnemyHopper, MechanicState>();

        private static readonly List<EnemyHopper> ActiveEnemies =
            new List<EnemyHopper>(12);

        private static readonly AccessTools.FieldRef<EnemyHopper, float>
            TargetAngle =
                AccessTools.FieldRefAccess<EnemyHopper, float>(
                    "TargetAngle");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B41.0] Hopper randomized jumps armed: " +
                $"distance={MinimumDistanceMultiplier:F2}-" +
                $"{MaximumDistanceMultiplier:F2}x, " +
                $"landingCircle=player body width " +
                $"(fallback={FallbackPlayerBodyWidth:F2}).");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                return;
            }

            RestoreAll();
        }

        internal static void Shutdown()
        {
            RestoreAll();
        }

        private static MechanicState GetState(EnemyHopper enemy)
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

            // Test-room batches append " (instance/count)".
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

        private static bool IsTarget(EnemyHopper enemy)
        {
            return enemy != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        internal static float GetPlayerBodyWidth(EnemyHopper enemy)
        {
            var player = PlayerFarming.FindClosestPlayer(
                enemy.transform.position,
                false,
                false);
            if (player == null)
            {
                player = PlayerFarming.Instance;
            }

            if (player != null &&
                player.circleCollider2D != null)
            {
                var width =
                    player.circleCollider2D.bounds.size.x;
                if (width > 0.01f &&
                    !float.IsNaN(width) &&
                    !float.IsInfinity(width))
                {
                    return width;
                }
            }

            return FallbackPlayerBodyWidth;
        }

        private static float EstimateNativeJumpDistance(
            EnemyHopper enemy)
        {
            if (enemy.hopSpeedCurve == null)
            {
                return Mathf.Max(
                    0.01f,
                    Mathf.Min(enemy.hopMoveSpeed, enemy.maxSpeed) *
                        enemy.hoppingDur *
                        60f);
            }

            var area = (
                enemy.hopSpeedCurve.Evaluate(0f) +
                enemy.hopSpeedCurve.Evaluate(1f)) * 0.5f;
            for (var index = 1;
                 index < DistanceCurveSamples;
                 index++)
            {
                area += enemy.hopSpeedCurve.Evaluate(
                    index / (float)DistanceCurveSamples);
            }
            area /= DistanceCurveSamples;

            var effectiveSpeed = Mathf.Min(
                enemy.hopMoveSpeed,
                enemy.maxSpeed);
            return Mathf.Max(
                0.01f,
                effectiveSpeed *
                    enemy.hoppingDur *
                    60f *
                    area);
        }

        private static void Restore(EnemyHopper enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.Active)
            {
                ActiveEnemies.Remove(enemy);
                return;
            }

            enemy.maxSpeed = state.OriginalMaxSpeed;
            enemy.hopMoveSpeed = state.OriginalHopMoveSpeed;
            state.Active = false;
            ActiveEnemies.Remove(enemy);
        }

        private static void RestoreAll()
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
        }

        private static void ApplyRandomJump(EnemyHopper enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy.state == null ||
                enemy.gameObject == null)
            {
                return;
            }

            Restore(enemy);

            var state = GetState(enemy);
            state.OriginalMaxSpeed = enemy.maxSpeed;
            state.OriginalHopMoveSpeed = enemy.hopMoveSpeed;

            var distanceMultiplier = UnityEngine.Random.Range(
                MinimumDistanceMultiplier,
                MaximumDistanceMultiplier);
            var offsetAngle = UnityEngine.Random.Range(0f, 360f);
            var bodyWidth = GetPlayerBodyWidth(enemy);
            var nativeDistance = EstimateNativeJumpDistance(enemy);

            var startPosition = enemy.transform.position;
            var nativeAngle = enemy.state.facingAngle;
            if (float.IsNaN(nativeAngle) ||
                float.IsInfinity(nativeAngle))
            {
                nativeAngle = 0f;
            }

            var nativeDirection = new Vector3(
                Mathf.Cos(nativeAngle * Mathf.Deg2Rad),
                Mathf.Sin(nativeAngle * Mathf.Deg2Rad),
                0f);
            var distanceLandingPoint =
                startPosition +
                nativeDirection *
                    (nativeDistance * distanceMultiplier);
            Vector3 finalLandingPoint;
            Vector3 finalDirection;
            float finalDistance;
            var actualDistanceMultiplier = 0f;
            var attempts = 0;
            do
            {
                var offset = new Vector3(
                    Mathf.Cos(offsetAngle * Mathf.Deg2Rad) *
                        bodyWidth,
                    Mathf.Sin(offsetAngle * Mathf.Deg2Rad) *
                        bodyWidth,
                    0f);
                finalLandingPoint =
                    distanceLandingPoint + offset;
                finalDirection =
                    finalLandingPoint - startPosition;
                if (finalDirection.sqrMagnitude < 0.0001f)
                {
                    finalDirection = nativeDirection;
                }

                finalDistance = finalDirection.magnitude;
                actualDistanceMultiplier =
                    finalDistance / nativeDistance;
                attempts++;
                if (actualDistanceMultiplier >=
                        MinimumDistanceMultiplier &&
                    actualDistanceMultiplier <=
                        MaximumDistanceMultiplier)
                {
                    break;
                }

                if (attempts >= 16)
                {
                    offsetAngle =
                        actualDistanceMultiplier <
                        MinimumDistanceMultiplier
                            ? 0f
                            : 180f;
                }
                else
                {
                    offsetAngle = UnityEngine.Random.Range(
                        0f,
                        360f);
                }
            }
            while (attempts < 17);

            var finalAngle = Mathf.Atan2(
                finalDirection.y,
                finalDirection.x) * Mathf.Rad2Deg;
            var pathSpeedMultiplier =
                finalDistance / Mathf.Max(nativeDistance, 0.01f);
            var effectiveBaseSpeed = Mathf.Min(
                state.OriginalHopMoveSpeed,
                state.OriginalMaxSpeed);
            enemy.hopMoveSpeed =
                state.OriginalHopMoveSpeed * pathSpeedMultiplier;
            enemy.maxSpeed = Mathf.Max(
                state.OriginalMaxSpeed,
                effectiveBaseSpeed * pathSpeedMultiplier);
            enemy.state.LookAngle = finalAngle;
            enemy.state.facingAngle = finalAngle;
            TargetAngle(enemy) = finalAngle;

            state.Active = true;
            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            Plugin.DebugLog(
                "[3B41.0] Hopper jump randomized: " +
                $"enemy={enemy.name}, " +
                $"nativeDistance={nativeDistance:F3}, " +
                $"distanceMultiplier={distanceMultiplier:F3}, " +
                $"actualDistanceMultiplier={actualDistanceMultiplier:F3}, " +
                $"pathSpeedMultiplier={pathSpeedMultiplier:F3}, " +
                $"finalDistance={finalDistance:F3}, " +
                $"offsetRadius={bodyWidth:F3}, " +
                $"offsetAngle={offsetAngle:F2}, " +
                $"finalAngle={finalAngle:F2}, " +
                $"landing=({finalLandingPoint.x:F2},{finalLandingPoint.y:F2}).");
        }

        [HarmonyPatch(typeof(EnemyHopper), "OnStateChange")]
        private static class StateChangePatch
        {
            private static void Postfix(
                EnemyHopper __instance,
                StateMachine.State newState)
            {
                if (newState == StateMachine.State.Moving)
                {
                    ApplyRandomJump(__instance);
                    return;
                }

                Restore(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnEnable))]
        private static class ResetOnEnablePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                var state = GetState(__instance);
                state.Active = false;
                ActiveEnemies.Remove(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnDisable))]
        private static class RestoreOnDisablePatch
        {
            private static Exception Finalizer(
                EnemyHopper __instance,
                Exception __exception)
            {
                Restore(__instance);
                return __exception;
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnDie))]
        private static class RestoreOnDiePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                Restore(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyHopper), "UpdateStateMoving")]
        private static class DisabledUpdateGuardPatch
        {
            private static void Prefix(EnemyHopper __instance)
            {
                if (!IsEnabled)
                {
                    Restore(__instance);
                }
            }
        }
    }
}
