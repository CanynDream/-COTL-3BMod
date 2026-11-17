using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine.Unity;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHopperBurpVolleyMechanic
    {
        private const string TargetName = "Enemy Forest Hopper Burp";
        private const int ProjectileCount = 5;
        private const float BurpCooldown = 4.75f;
        private const float ShotSpacingSeconds = 0.03f;
        private const float TargetOffsetsInBodies = 2f;

        private static readonly Vector2[] TargetOffsets =
        {
            Vector2.zero,
            Vector2.up,
            Vector2.down,
            Vector2.left,
            Vector2.right
        };

        private sealed class FlightTargetState
        {
            internal Health Target;
            internal Vector2 Offset;
        }

        private sealed class MechanicState
        {
            internal float OriginalBurpCooldown;
            internal bool OriginalBurpCooldownCaptured;
        }

        private static readonly ConditionalWeakTable<
            EnemyHopperBurp,
            MechanicState> States =
                new ConditionalWeakTable<
                    EnemyHopperBurp,
                    MechanicState>();

        private static readonly List<EnemyHopperBurp> TrackedHoppers =
            new List<EnemyHopperBurp>(12);

        private static readonly ConditionalWeakTable<
            Projectile,
            FlightTargetState> FlightTargets =
                new ConditionalWeakTable<
                    Projectile,
                    FlightTargetState>();

        private static readonly AccessTools.FieldRef<
            EnemyHopperBurp,
            float> MinimumBurpCooldown =
                AccessTools.FieldRefAccess<EnemyHopperBurp, float>(
                    "minTimeBetweenBurps");
        private static readonly AccessTools.FieldRef<
            EnemyHopperBurp,
            float> LookAngle =
                AccessTools.FieldRefAccess<EnemyHopperBurp, float>(
                    "LookAngle");
        private static readonly AccessTools.FieldRef<
            EnemyHopperBurp,
            List<Projectile>> ActiveProjectiles =
                AccessTools.FieldRefAccess<
                    EnemyHopperBurp,
                    List<Projectile>>(
                        "activeProjectiles");
        private static readonly AccessTools.FieldRef<
            Projectile,
            SkeletonAnimation> ParentSpine =
                AccessTools.FieldRefAccess<
                    Projectile,
                    SkeletonAnimation>(
                        "parentSpine");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B41.4] Burp Hopper fan volley armed: " +
                $"shots={ProjectileCount}, " +
                $"targets=current+cardinal x{TargetOffsetsInBodies:F1} " +
                $"body widths, cooldown={BurpCooldown:F2}s.");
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
            EnemyHopperBurp enemy)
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

        private static bool IsTarget(EnemyHopperBurp enemy)
        {
            return enemy != null &&
                NormalizeTargetName(enemy.gameObject.name) == TargetName;
        }

        private static void ApplyCooldown(EnemyHopperBurp enemy)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.OriginalBurpCooldownCaptured)
            {
                state.OriginalBurpCooldown =
                    MinimumBurpCooldown(enemy);
                state.OriginalBurpCooldownCaptured = true;
            }

            MinimumBurpCooldown(enemy) = BurpCooldown;
            if (!TrackedHoppers.Contains(enemy))
            {
                TrackedHoppers.Add(enemy);
            }
        }

        private static void Restore(EnemyHopperBurp enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.OriginalBurpCooldownCaptured)
            {
                MinimumBurpCooldown(enemy) =
                    state.OriginalBurpCooldown;
            }
            TrackedHoppers.Remove(enemy);
        }

        private static void RestoreAll()
        {
            var enemies =
                new List<EnemyHopperBurp>(TrackedHoppers);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                Restore(enemies[index]);
            }
            TrackedHoppers.Clear();
        }

        private static IEnumerator ShootControlledFan(
            EnemyHopperBurp enemy)
        {
            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null || enemy.projectilePrefab == null)
            {
                yield break;
            }

            var centerAngle = Utils.GetAngle(
                enemy.transform.position,
                target.transform.position);
            var bodyWidth =
                EnemyHopperJumpMechanic.GetPlayerBodyWidth(enemy);
            var targetSpacing =
                bodyWidth * TargetOffsetsInBodies;
            Plugin.DebugLog(
                "[3B41.4] Burp target formation: " +
                $"enemy={enemy.name}, " +
                $"time={Time.time:F3}, " +
                $"player={target.transform.position}, " +
                $"bodyWidth={bodyWidth:F2}, " +
                $"spacing={targetSpacing:F2}, " +
                $"center={target.transform.position}, " +
                $"up={target.transform.position + Vector3.up * targetSpacing}, " +
                $"down={target.transform.position + Vector3.down * targetSpacing}, " +
                $"left={target.transform.position + Vector3.left * targetSpacing}, " +
                $"right={target.transform.position + Vector3.right * targetSpacing}.");
            LookAngle(enemy) = centerAngle;
            CameraManager.shakeCamera(
                0.2f,
                centerAngle,
                true);

            for (var index = 0;
                 index < ProjectileCount;
                 index++)
            {
                var projectileObject = UnityEngine.Object.Instantiate(
                    enemy.projectilePrefab,
                    enemy.transform.parent);
                var projectile =
                    projectileObject.GetComponent<Projectile>();
                if (projectile == null)
                {
                    UnityEngine.Object.Destroy(projectileObject);
                    yield break;
                }

                var flightTarget =
                    target.transform.position +
                    (Vector3)(
                        TargetOffsets[index] *
                        targetSpacing);
                projectile.transform.position =
                    enemy.transform.position;
                projectile.Angle = Utils.GetAngle(
                    enemy.transform.position,
                    flightTarget);
                projectile.team = enemy.health.team;
                projectile.homeInOnTarget = true;
                projectile.Speed +=
                    UnityEngine.Random.Range(-0.5f, 0.5f);
                projectile.turningSpeed +=
                    UnityEngine.Random.Range(-0.1f, 0.1f);
                projectile.angleNoiseFrequency +=
                    UnityEngine.Random.Range(-0.1f, 0.1f);
                projectile.LifeTime +=
                    UnityEngine.Random.Range(0f, 0.3f);
                projectile.Owner = enemy.health;
                projectile.SetTarget(target);
                FlightTargets.Remove(projectile);
                FlightTargets.Add(
                    projectile,
                    new FlightTargetState
                    {
                        Target = target,
                        Offset =
                            TargetOffsets[index] *
                            targetSpacing
                    });
                ActiveProjectiles(enemy).Add(projectile);

                var time = 0f;
                while ((time +=
                    Time.deltaTime *
                    enemy.Spine[0].timeScale) <
                    ShotSpacingSeconds)
                {
                    yield return null;
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopperBurp),
            nameof(EnemyHopperBurp.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(EnemyHopperBurp __instance)
            {
                ApplyCooldown(__instance);
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "TurnTowardsTarget")]
        private static class ProjectileTrackingPatch
        {
            private static bool Prefix(Projectile __instance)
            {
                if (!FlightTargets.TryGetValue(
                        __instance,
                        out var flight) ||
                    flight.Target == null)
                {
                    return true;
                }

                var currentPosition =
                    __instance.transform.position;
                var targetPosition =
                    flight.Target.transform.position +
                    (Vector3)flight.Offset;
                var delta =
                    targetPosition - currentPosition;
                if (delta.sqrMagnitude <= 0.0625f)
                {
                    return false;
                }

                var targetAngle = Utils.GetAngle(
                    currentPosition,
                    targetPosition);
                var turning =
                    __instance.turningSpeed *
                    __instance.turningSpeedMultiplier;
                if (Mathf.Abs(
                        __instance.Angle -
                        targetAngle) > 180f)
                {
                    turning *= 0.5f;
                }
                var spine =
                    ParentSpine(__instance);
                var spineTimeScale =
                    spine != null
                        ? spine.timeScale
                        : 1f;
                __instance.Angle = Mathf.LerpAngle(
                    __instance.Angle,
                    targetAngle,
                    Time.fixedDeltaTime *
                        turning *
                        spineTimeScale);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnDisable")]
        private static class ProjectileDisablePatch
        {
            private static void Postfix(Projectile __instance)
            {
                FlightTargets.Remove(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                var burp = __instance as EnemyHopperBurp;
                if (burp != null && IsTarget(burp))
                {
                    Restore(burp);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopperBurp),
            "ShootProjectileRoutine")]
        private static class ShootProjectileRoutinePatch
        {
            private static bool Prefix(
                EnemyHopperBurp __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return true;
                }

                __result = ShootControlledFan(__instance);
                return false;
            }
        }
    }
}
