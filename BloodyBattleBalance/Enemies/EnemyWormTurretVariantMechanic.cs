using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
        private const float MinimumSurfaceSeconds = 1.5f;
        private const float HitBurrowCooldownSeconds = 2.5f;
        private const string TraceFileName = "3b66.3-runtime.log";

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
            internal bool HasBurrowTelemetry;
            internal bool WasUnderground;
            internal float UndergroundSince;
            internal bool HasSurfacedAt;
            internal float LastSurfacedAt;
            internal bool HasHitBurrowAt;
            internal float LastHitBurrowAt;
            internal bool SuppressHitBurrow;
            internal bool OriginalRepositionOnHit;
        }

        private static readonly ConditionalWeakTable<
            EnemyWormTurret,
            MechanicState> States =
                new ConditionalWeakTable<
                    EnemyWormTurret,
                    MechanicState>();

        private static readonly List<EnemyWormTurret> ActiveEnemies =
            new List<EnemyWormTurret>(8);

        private static readonly FieldInfo RepositionOnHitField =
            AccessTools.Field(
                typeof(EnemyWormTurret),
                "repositionOnHit");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B66.1] Worm variants armed: " +
                "63 moveSpeed=5.00, moveDelay=1.00 and distance=2x; " +
                "64 shots=2x, gravity=1.2x, moveSpeed=6.00 and arc=1.5x; " +
                "65 emergeDistance=2.00 and moveDelay=1.50; " +
                $"trail-worm surface guard={MinimumSurfaceSeconds:F2}s " +
                $"hit-burrow cooldown={HitBurrowCooldownSeconds:F2}s.");
            if (RepositionOnHitField == null)
            {
                Plugin.Log?.LogWarning(
                    "[3B66.3] EnemyWormTurret.repositionOnHit was not " +
                    "found; hit-burrow suppression is disabled.");
            }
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
                MaintainBurrowTelemetry(enemy);
                if (IsEnabled)
                {
                    ApplyTarget63(enemy);
                }
                else
                {
                    Restore(enemy, "difficulty disabled");
                }

                return;
            }

            if (IsTarget65(enemy))
            {
                MaintainBurrowTelemetry(enemy);
                if (IsEnabled)
                {
                    ApplyTarget65(enemy);
                }
                else
                {
                    Restore(enemy, "difficulty disabled");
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
                    Restore(enemy, "difficulty disabled");
                }
            }
        }

        private static bool IsTrailOnlyBurrowTarget(
            EnemyWormTurret enemy)
        {
            return IsTarget63(enemy) ||
                IsTarget65(enemy);
        }

        private static string CurrentAnimation(
            EnemyWormTurret enemy)
        {
            return enemy?.Spine?.AnimationState?
                .GetCurrent(0)?.Animation?.Name ??
                string.Empty;
        }

        private static bool IsUnderground(
            EnemyWormTurret enemy)
        {
            if (enemy == null ||
                enemy.health == null)
            {
                return false;
            }

            var animation = CurrentAnimation(enemy);
            return enemy.health.invincible &&
                (string.Equals(
                    animation,
                    enemy.HiddenAnimation,
                    StringComparison.Ordinal) ||
                 string.Equals(
                    animation,
                    enemy.DisapearAnimation,
                    StringComparison.Ordinal));
        }

        private static void MaintainBurrowTelemetry(
            EnemyWormTurret enemy)
        {
            if (!IsEnabled ||
                !IsTrailOnlyBurrowTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            var underground = IsUnderground(enemy);
            var now = Time.unscaledTime;
            if (!state.HasBurrowTelemetry)
            {
                state.HasBurrowTelemetry = true;
                state.WasUnderground = underground;
                if (underground)
                {
                    state.UndergroundSince = now;
                }
                else
                {
                    state.HasSurfacedAt = true;
                    state.LastSurfacedAt = now;
                }
                return;
            }

            if (underground == state.WasUnderground)
            {
                return;
            }

            if (underground)
            {
                state.UndergroundSince = now;
                Trace(
                    "burrow cycle entered underground: " +
                    $"enemy={enemy.name} " +
                    $"hp={enemy.health?.HP:F2}/" +
                    $"{enemy.health?.totalHP:F2} " +
                    $"surfaceFor=" +
                    $"{(state.HasSurfacedAt ? now - state.LastSurfacedAt : 0f):F2}s " +
                    $"target={enemy.TargetPosition}.");
            }
            else
            {
                state.HasSurfacedAt = true;
                state.LastSurfacedAt = now;
                Trace(
                    "burrow cycle surfaced: " +
                    $"enemy={enemy.name} " +
                    $"hp={enemy.health?.HP:F2}/" +
                    $"{enemy.health?.totalHP:F2} " +
                    $"undergroundFor=" +
                    $"{(state.UndergroundSince > 0f ? now - state.UndergroundSince : 0f):F2}s " +
                    $"animation={CurrentAnimation(enemy)}.");
            }

            state.WasUnderground = underground;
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

        private static void PrepareHitBurrowGuard(
            EnemyWormTurret enemy)
        {
            if (!IsEnabled ||
                !IsTrailOnlyBurrowTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            state.SuppressHitBurrow = false;
            if (RepositionOnHitField == null ||
                RepositionOnHitField.FieldType != typeof(bool))
            {
                Trace(
                    "hit guard unavailable: " +
                    $"enemy={enemy.name}, " +
                    $"field={RepositionOnHitField != null}.");
                return;
            }

            var now = Time.unscaledTime;
            var surfaceElapsed =
                state.HasSurfacedAt
                    ? now - state.LastSurfacedAt
                    : MinimumSurfaceSeconds;
            var hitBurrowElapsed =
                state.HasHitBurrowAt
                    ? now - state.LastHitBurrowAt
                    : HitBurrowCooldownSeconds;
            var surfaceBlocked =
                surfaceElapsed < MinimumSurfaceSeconds;
            var cooldownBlocked =
                hitBurrowElapsed < HitBurrowCooldownSeconds;
            if (!surfaceBlocked &&
                !cooldownBlocked)
            {
                Trace(
                    "hit allowed to reposition: " +
                    $"enemy={enemy.name} " +
                    $"hp={enemy.health?.HP:F2}/" +
                    $"{enemy.health?.totalHP:F2} " +
                    $"surfaceFor={surfaceElapsed:F2}s " +
                    $"sinceHitBurrow={hitBurrowElapsed:F2}s " +
                    $"animation={CurrentAnimation(enemy)}.");
                return;
            }

            state.OriginalRepositionOnHit =
                (bool)RepositionOnHitField.GetValue(enemy);
            if (!state.OriginalRepositionOnHit)
            {
                return;
            }

            state.SuppressHitBurrow = true;
            RepositionOnHitField.SetValue(enemy, false);
            Trace(
                "hit-triggered reburrow suppressed: " +
                $"enemy={enemy.name} " +
                $"hp={enemy.health?.HP:F2}/" +
                $"{enemy.health?.totalHP:F2} " +
                $"surfaceFor={surfaceElapsed:F2}s " +
                $"sinceHitBurrow={hitBurrowElapsed:F2}s " +
                $"reason=" +
                $"{(surfaceBlocked ? "surface-window" : "burst-cooldown")} " +
                $"animation={CurrentAnimation(enemy)}.");
        }

        private static void FinishHitBurrowGuard(
            EnemyWormTurret enemy)
        {
            if (enemy == null ||
                !IsTrailOnlyBurrowTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (state.SuppressHitBurrow)
            {
                RestoreHitBurrowGuard(
                    enemy,
                    state,
                    "native OnHit completed");
                return;
            }

            state.HasHitBurrowAt = true;
            state.LastHitBurrowAt = Time.unscaledTime;
        }

        private static void RestoreHitBurrowGuard(
            EnemyWormTurret enemy,
            MechanicState state,
            string reason)
        {
            if (!state.SuppressHitBurrow)
            {
                return;
            }

            if (enemy != null &&
                RepositionOnHitField != null)
            {
                RepositionOnHitField.SetValue(
                    enemy,
                    state.OriginalRepositionOnHit);
            }
            state.SuppressHitBurrow = false;
            Trace(
                "hit-burrow guard restored: " +
                $"enemy={(enemy != null ? enemy.name : "<null>")}, " +
                $"reason={reason}, " +
                $"repositionOnHit={state.OriginalRepositionOnHit}.");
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

        private static void Restore(
            EnemyWormTurret enemy,
            string reason)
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

            state.HasBurrowTelemetry = false;
            state.WasUnderground = false;
            state.UndergroundSince = 0f;
            state.HasSurfacedAt = false;
            state.LastSurfacedAt = 0f;
            state.HasHitBurrowAt = false;
            state.LastHitBurrowAt = 0f;
            RestoreHitBurrowGuard(
                enemy,
                state,
                reason);
            ActiveEnemies.Remove(enemy);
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
                    Path.Combine(directory, TraceFileName),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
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
                    Restore(__instance, "component disabled");
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            nameof(EnemyWormTurret.OnHit))]
        private static class HitBurrowGuardPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyWormTurret __instance)
            {
                PrepareHitBurrowGuard(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                FinishHitBurrowGuard(__instance);
            }

            [HarmonyFinalizer]
            private static Exception Finalizer(
                EnemyWormTurret __instance,
                Exception __exception)
            {
                if (__exception != null &&
                    __instance != null)
                {
                    var state = GetState(__instance);
                    RestoreHitBurrowGuard(
                        __instance,
                        state,
                        "native OnHit exception");
                }

                return __exception;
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
