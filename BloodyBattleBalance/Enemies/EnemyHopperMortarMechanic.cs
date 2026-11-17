using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHopperMortarMechanic
    {
        private const string TargetName = "Enemy Forest Mortar Hopper";
        private const float ShorterBombDuration = 1f;
        private const float CloseRange = 2.5f;
        private const float PredictionSeconds = 0.25f;
        private const float MaximumPredictionDistance = 1f;
        private const float RetreatForce = 0.35f;
        private const float RetreatDuration = 0.18f;
        private const float MaximumFiringDistance = 9f;
        private const float MinimumLandingSeparation = 1.25f;
        private const float BombExpiryGrace = 0.15f;

        private sealed class MechanicState
        {
            internal float OriginalBombDuration;
            internal bool OriginalBombDurationCaptured;
            internal float NextRangeLogAt;
        }

        private sealed class PendingLanding
        {
            internal Vector3 Position;
            internal float ExpiresAt;
        }

        private static readonly ConditionalWeakTable<
            EnemyHopperMortar,
            MechanicState> States =
                new ConditionalWeakTable<
                    EnemyHopperMortar,
                    MechanicState>();

        private static readonly List<EnemyHopperMortar> TrackedHoppers =
            new List<EnemyHopperMortar>(8);

        private static readonly List<PendingLanding> PendingLandings =
            new List<PendingLanding>(16);

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B41.5] Mortar Hopper tactics armed: " +
                $"flight={ShorterBombDuration:F2}s, " +
                $"closeRange={CloseRange:F2}, " +
                $"maxFiringDistance={MaximumFiringDistance:F1}, " +
                $"landingSeparation={MinimumLandingSeparation:F2}, " +
                "maxPending=unlimited.");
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

        private static MechanicState GetState(
            EnemyHopperMortar enemy)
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

        private static bool IsTarget(EnemyHopperMortar enemy)
        {
            return enemy != null &&
                NormalizeTargetName(enemy.gameObject.name) == TargetName;
        }

        private static void ApplyBombDuration(
            EnemyHopperMortar enemy)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.OriginalBombDurationCaptured)
            {
                state.OriginalBombDuration =
                    enemy.bombDuration;
                state.OriginalBombDurationCaptured = true;
            }
            enemy.bombDuration = ShorterBombDuration;
            if (!TrackedHoppers.Contains(enemy))
            {
                TrackedHoppers.Add(enemy);
            }
        }

        private static void Restore(EnemyHopperMortar enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.OriginalBombDurationCaptured)
            {
                enemy.bombDuration =
                    state.OriginalBombDuration;
            }
            TrackedHoppers.Remove(enemy);
        }

        private static void RestoreAll()
        {
            var enemies =
                new List<EnemyHopperMortar>(TrackedHoppers);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                Restore(enemies[index]);
            }
            TrackedHoppers.Clear();
            PendingLandings.Clear();
        }

        private static void PrunePendingLandings()
        {
            for (var index = PendingLandings.Count - 1;
                 index >= 0;
                 index--)
            {
                if (PendingLandings[index].ExpiresAt <= Time.time)
                {
                    PendingLandings.RemoveAt(index);
                }
            }
        }

        private static bool IsSeparatedLanding(
            Vector3 candidate)
        {
            for (var index = 0;
                 index < PendingLandings.Count;
                 index++)
            {
                if (Vector2.Distance(
                        candidate,
                        PendingLandings[index].Position) <
                    MinimumLandingSeparation)
                {
                    return false;
                }
            }
            return true;
        }

        private static Vector3 ResolveLandingPosition(
            Vector3 desiredPosition)
        {
            PrunePendingLandings();
            if (IsSeparatedLanding(desiredPosition))
            {
                return desiredPosition;
            }

            const float GoldenAngle = 137.507764f;
            for (var attempt = 1;
                 attempt <= 128;
                 attempt++)
            {
                var radius =
                    MinimumLandingSeparation *
                    Mathf.Sqrt(attempt);
                var angle =
                    attempt * GoldenAngle * Mathf.Deg2Rad;
                var candidate =
                    desiredPosition +
                    new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius,
                        0f);
                if (IsSeparatedLanding(candidate))
                {
                    return candidate;
                }
            }

            var fallbackIndex = 1;
            while (true)
            {
                var radius =
                    MinimumLandingSeparation *
                    (PendingLandings.Count + fallbackIndex);
                var angle =
                    fallbackIndex * GoldenAngle * Mathf.Deg2Rad;
                var candidate =
                    desiredPosition +
                    new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius,
                        0f);
                if (IsSeparatedLanding(candidate))
                {
                    return candidate;
                }
                fallbackIndex++;
            }
        }

        private static Vector3 GetLimitedPrediction(
            Health target)
        {
            var player =
                target.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player = PlayerFarming.GetPlayerFarmingComponent(
                    target.gameObject);
            }
            if (player == null ||
                player.unitObject == null)
            {
                return target.transform.position;
            }

            var lead = new Vector3(
                player.unitObject.vx,
                player.unitObject.vy,
                0f) * PredictionSeconds;
            if (lead.magnitude > MaximumPredictionDistance)
            {
                lead = lead.normalized *
                    MaximumPredictionDistance;
            }
            return target.transform.position + lead;
        }

        private static bool SpawnBomb(
            EnemyHopperMortar enemy,
            Vector3 desiredPosition)
        {
            if (enemy.projectilePrefab == null)
            {
                return false;
            }
            var targetPosition =
                ResolveLandingPosition(desiredPosition);

            var bombObject = ObjectPool.Spawn(
                enemy.projectilePrefab,
                enemy.transform.parent,
                targetPosition,
                Quaternion.identity,
                true,
                true);
            var bomb = bombObject.GetComponent<MortarBomb>();
            if (bomb == null)
            {
                bombObject.Recycle();
                return false;
            }

            bomb.transform.position = targetPosition;
            bomb.Play(
                enemy.transform.position,
                ShorterBombDuration,
                Health.Team.Team2,
                null,
                true,
                string.Empty,
                null,
                false);
            enemy.SimpleSpineFlash.FlashWhite(false, 0.5f);
            PendingLandings.Add(new PendingLanding
            {
                Position = targetPosition,
                ExpiresAt =
                    Time.time +
                    ShorterBombDuration +
                    BombExpiryGrace
            });

            Plugin.DebugLog(
                "[3B41.5] Mortar shell launched: " +
                $"enemy={enemy.name}, " +
                $"time={Time.time:F3}, " +
                $"desired={desiredPosition}, " +
                $"target={targetPosition}, " +
                $"landingOffset=" +
                $"{Vector2.Distance(desiredPosition, targetPosition):F3}, " +
                $"flight={ShorterBombDuration:F2}s.");
            return true;
        }

        private static bool IsPlayerInFiringRange(
            EnemyHopperMortar enemy,
            Health target)
        {
            if (enemy == null || target == null)
            {
                return false;
            }

            return Vector2.Distance(
                enemy.transform.position,
                target.transform.position) <=
                MaximumFiringDistance;
        }

        private static IEnumerator ShootMortarPattern(
            EnemyHopperMortar enemy)
        {
            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null)
            {
                yield break;
            }

            enemy.state.facingAngle = Utils.GetAngle(
                enemy.transform.position,
                target.transform.position);
            var currentTargetPosition =
                target.transform.position;
            var targetDistance = Vector2.Distance(
                enemy.transform.position,
                currentTargetPosition);
            if (targetDistance > MaximumFiringDistance)
            {
                Plugin.DebugLog(
                    "[3B41.5] Mortar volley suppressed: " +
                    $"enemy={enemy.name}, " +
                    $"time={Time.time:F3}, " +
                    $"distance={targetDistance:F2}, " +
                    $"max={MaximumFiringDistance:F2}, " +
                    "reason=player too far.");
                yield break;
            }

            if (targetDistance < CloseRange)
            {
                enemy.DoKnockBack(
                    Utils.GetAngle(
                        target.transform.position,
                        enemy.transform.position),
                    RetreatForce,
                    RetreatDuration,
                    false);
                SpawnBomb(enemy, currentTargetPosition);
                yield break;
            }

            SpawnBomb(enemy, currentTargetPosition);
            yield return new WaitForSeconds(0.15f);

            if (target == null ||
                target.HP <= 0f)
            {
                yield break;
            }

            var predictedPosition =
                GetLimitedPrediction(target);
            if (Vector2.Distance(
                    currentTargetPosition,
                    predictedPosition) >= 0.25f)
            {
                SpawnBomb(enemy, predictedPosition);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopperMortar),
            nameof(EnemyHopperMortar.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(
                EnemyHopperMortar __instance)
            {
                ApplyBombDuration(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopperMortar),
            "ShouldStartCharging")]
        private static class ShouldStartChargingPatch
        {
            private static bool Prefix(
                EnemyHopperMortar __instance,
                ref bool __result)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return true;
                }

                var target = __instance.GetClosestTarget(
                    false,
                    true,
                    true,
                    false);
                if (IsPlayerInFiringRange(__instance, target))
                {
                    return true;
                }

                var state = GetState(__instance);
                if (Time.time >= state.NextRangeLogAt)
                {
                    state.NextRangeLogAt = Time.time + 2f;
                    var distance = target != null
                        ? Vector2.Distance(
                            __instance.transform.position,
                            target.transform.position)
                        : -1f;
                    Plugin.DebugLog(
                        "[3B41.5] Mortar charge suppressed: " +
                        $"enemy={__instance.name}, " +
                        $"time={Time.time:F3}, " +
                        $"distance={distance:F2}, " +
                        $"max={MaximumFiringDistance:F2}, " +
                        "reason=player too far.");
                }

                __result = false;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                var mortar =
                    __instance as EnemyHopperMortar;
                if (mortar != null && IsTarget(mortar))
                {
                    Restore(mortar);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopperMortar),
            "ShootProjectileRoutine")]
        private static class ShootProjectileRoutinePatch
        {
            private static bool Prefix(
                EnemyHopperMortar __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return true;
                }

                __result = ShootMortarPattern(__instance);
                return false;
            }
        }
    }
}
