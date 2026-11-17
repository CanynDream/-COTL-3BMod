using BloodyBattleBalance.GameModes;
using BloodyBattleBalance.TestRoom;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyBulbLambBombBarrageMechanic
    {
        private const int BombsPerVolley = 5;
        private const float MinimumExplodeDelay = 0f;
        private const float MaximumExplodeDelay = 10f;
        private const float PeriodicSlamInterval = 5f;
        private const float MaximumLandingRadius = 5f;
        private const float MinimumLandingSpacing = 0.8f;
        private const int LandingPlacementAttempts = 64;

        private sealed class EnemyState
        {
            internal int OriginalShotsToFire;
            internal int OriginalSlamBombSpawnCount;
            internal bool OriginalShotsCaptured;
            internal int SlamSequence;
            internal int PendingSlamSequence;
            internal float NextPeriodicSlamAt;
        }

        private static readonly ConditionalWeakTable<
            EnemyBulbLamb,
            EnemyState> States =
                new ConditionalWeakTable<EnemyBulbLamb, EnemyState>();

        private static readonly List<EnemyBulbLamb> ActiveEnemies =
            new List<EnemyBulbLamb>(8);

        private static readonly AccessTools.FieldRef<
            EnemyBulbLamb,
            List<KnockableMortarBomb>> ActiveProjectiles =
                AccessTools.FieldRefAccess<
                    EnemyBulbLamb,
                    List<KnockableMortarBomb>>(
                        "activeProjectiles");

        private static readonly AccessTools.FieldRef<
            EnemyBulbLamb,
            bool> Attacking =
                AccessTools.FieldRefAccess<EnemyBulbLamb, bool>(
                    "Attacking");

        private static readonly AccessTools.FieldRef<
            EnemyBulbLamb,
            float> EnemyAngle =
                AccessTools.FieldRefAccess<EnemyBulbLamb, float>(
                    "Angle");

        private static readonly AccessTools.FieldRef<
            EnemyBulbLamb,
            Coroutine> CurrentAttackRoutine =
                AccessTools.FieldRefAccess<
                    EnemyBulbLamb,
                    Coroutine>(
                        "currentAttackRoutine");

        private static readonly AccessTools.FieldRef<
            KnockableMortarBomb,
            bool> BombIsExploding =
                AccessTools.FieldRefAccess<
                    KnockableMortarBomb,
                    bool>(
                        "isExploding");

        private static readonly AccessTools.FieldRef<
            KnockableMortarBomb,
            float> BombExplodeTimer =
                AccessTools.FieldRefAccess<
                    KnockableMortarBomb,
                    float>(
                        "explodeTimer");

        private static readonly Func<
            KnockableMortarBomb,
            IEnumerator> DelayedExplodeCharge =
                (Func<KnockableMortarBomb, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<
                            KnockableMortarBomb,
                            IEnumerator>),
                        AccessTools.Method(
                            typeof(KnockableMortarBomb),
                            "DelayedExplodeCharge"));

        private static readonly Func<
            EnemyBulbLamb,
            IEnumerator> AttackSlamRoutine =
                (Func<EnemyBulbLamb, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<
                            EnemyBulbLamb,
                            IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyBulbLamb),
                            "AttackSlamRoutine"));

        private static readonly Func<
            EnemyBulbLamb,
            IEnumerator> MovementRoutine =
                (Func<EnemyBulbLamb, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<
                            EnemyBulbLamb,
                            IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyBulbLamb),
                            "MovementRoutine"));

        private static readonly Action<
            EnemyBulbLamb,
            Vector3,
            Health> SpawnBomb =
                (Action<
                    EnemyBulbLamb,
                    Vector3,
                    Health>)Delegate.CreateDelegate(
                        typeof(Action<
                            EnemyBulbLamb,
                            Vector3,
                            Health>),
                        AccessTools.Method(
                            typeof(EnemyBulbLamb),
                            "SpawnBomb"));

        private static readonly Action<EnemyBulbLamb>
            ForceCompleteAttack =
                (Action<EnemyBulbLamb>)Delegate.CreateDelegate(
                    typeof(Action<EnemyBulbLamb>),
                    AccessTools.Method(
                        typeof(EnemyBulbLamb),
                        "ForceCompleteAttack"));

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B72.0] Bulb Lamb barrage armed: " +
                $"bombs={BombsPerVolley}, " +
                $"explodeDelay={MinimumExplodeDelay:F0}-" +
                $"{MaximumExplodeDelay:F0}s after landing, " +
                $"periodicSlam={PeriodicSlamInterval:F0}s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll();
            }
        }

        internal static void Shutdown()
        {
            RestoreAll();
        }

        private static EnemyState GetState(EnemyBulbLamb enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static void Apply(
            EnemyBulbLamb enemy)
        {
            if (!IsEnabled || enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.OriginalShotsCaptured)
            {
                state.OriginalShotsToFire = enemy.ShotsToFire;
                state.OriginalSlamBombSpawnCount =
                    enemy.slamBombSpawnCount;
                state.OriginalShotsCaptured = true;
            }

            enemy.ShotsToFire = BombsPerVolley;
            enemy.slamBombSpawnCount = 0;
            state.NextPeriodicSlamAt =
                Time.time + PeriodicSlamInterval;
            var pulse = enemy.GetComponent<
                EnemyBulbLambSlamPulse>();
            if (pulse == null)
            {
                pulse = enemy.gameObject.AddComponent<
                    EnemyBulbLambSlamPulse>();
            }
            pulse.Configure(enemy);
            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }
        }

        private static void Restore(EnemyBulbLamb enemy)
        {
            if (enemy == null)
            {
                return;
            }

            EnemyState state;
            if (States.TryGetValue(enemy, out state) &&
                state.OriginalShotsCaptured)
            {
                enemy.ShotsToFire =
                    state.OriginalShotsToFire;
                enemy.slamBombSpawnCount =
                    state.OriginalSlamBombSpawnCount;
            }

            var pulse = enemy.GetComponent<
                EnemyBulbLambSlamPulse>();
            if (pulse != null)
            {
                pulse.enabled = false;
            }

            ActiveEnemies.Remove(enemy);
            States.Remove(enemy);
        }

        private static void RestoreAll()
        {
            var enemies = new List<EnemyBulbLamb>(
                ActiveEnemies);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                Restore(enemies[index]);
            }
            ActiveEnemies.Clear();
        }

        private static IEnumerator BurstBombRoutine(
            EnemyBulbLamb enemy)
        {
            if (!IsEnabled ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                if (enemy != null)
                {
                    ForceCompleteAttack(enemy);
                }
                yield break;
            }

            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null)
            {
                ForceCompleteAttack(enemy);
                yield break;
            }

            enemy.TargetEnemy = target;
            var angle = Utils.GetAngle(
                enemy.transform.position,
                target.transform.position);
            EnemyAngle(enemy) = angle;
            enemy.state.facingAngle = angle;
            enemy.state.LookAngle = angle;
            if (enemy.Spine.timeScale != 0.0001f)
            {
                enemy.Spine.Skeleton.ScaleX =
                    enemy.state.LookAngle > 90f &&
                    enemy.state.LookAngle < 270f
                        ? 1f
                        : -1f;
            }

            AudioManager.Instance.PlayOneShot(
                enemy.AttackSpitSFX,
                enemy.gameObject);
            enemy.Spine.AnimationState.SetAnimation(
                0,
                enemy.AttackAnimation,
                false);
            enemy.Spine.AnimationState.AddAnimation(
                0,
                enemy.IdleAnimation,
                true,
                0f);

            var timeBefore = 0f;
            while (timeBefore < enemy.delayBeforeShot)
            {
                if (enemy == null)
                {
                    yield break;
                }
                if (!IsEnabled)
                {
                    ForceCompleteAttack(enemy);
                    yield break;
                }

                timeBefore += Time.deltaTime *
                    enemy.Spine.timeScale;
                yield return null;
            }

            if (enemy == null)
            {
                yield break;
            }
            if (!IsEnabled)
            {
                ForceCompleteAttack(enemy);
                yield break;
            }

            target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null)
            {
                ForceCompleteAttack(enemy);
                yield break;
            }

            var origin = enemy.transform.position;
            origin.z = 0f;
            var landingPoints = CreateRandomLandingPoints(
                enemy,
                origin);

            for (var index = 0;
                 index < BombsPerVolley;
                 index++)
            {
                SpawnBomb(
                    enemy,
                    landingPoints[index],
                    target);
            }

            var timeAfter = 0f;
            while (timeAfter < enemy.delayAfterShot)
            {
                if (enemy == null)
                {
                    yield break;
                }
                if (!IsEnabled)
                {
                    ForceCompleteAttack(enemy);
                    yield break;
                }

                timeAfter += Time.deltaTime *
                    enemy.Spine.timeScale;
                yield return null;
            }

            Attacking(enemy) = false;
            enemy.StartCoroutine(
                MovementRoutine(enemy));
        }

        private static Vector3[] CreateRandomLandingPoints(
            EnemyBulbLamb enemy,
            Vector3 origin)
        {
            var points = new Vector3[BombsPerVolley];
            var minimumRadius = Mathf.Clamp(
                enemy.minBombRange,
                0f,
                MaximumLandingRadius);
            var maximumRadius = Mathf.Clamp(
                Mathf.Min(
                    enemy.maxBombRange,
                    MaximumLandingRadius),
                minimumRadius,
                MaximumLandingRadius);
            var minimumRadiusSquared =
                minimumRadius * minimumRadius;
            var maximumRadiusSquared =
                maximumRadius * maximumRadius;

            for (var index = 0;
                 index < BombsPerVolley;
                 index++)
            {
                var placed = false;
                for (var attempt = 0;
                     attempt < LandingPlacementAttempts;
                     attempt++)
                {
                    var radius = Mathf.Sqrt(
                        UnityEngine.Random.Range(
                            minimumRadiusSquared,
                            maximumRadiusSquared));
                    var angle = UnityEngine.Random.Range(
                        0f,
                        Mathf.PI * 2f);
                    var candidate = origin + new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius,
                        0f);
                    if (HasLandingSpacing(
                        points,
                        index,
                        candidate))
                    {
                        points[index] = candidate;
                        placed = true;
                        break;
                    }
                }

                if (!placed)
                {
                    var radius = Mathf.Lerp(
                        minimumRadius,
                        maximumRadius,
                        0.85f);
                    var angle =
                        UnityEngine.Random.Range(
                            0f,
                            Mathf.PI * 2f) +
                        index * 2.39996323f;
                    points[index] = origin + new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius,
                        0f);
                }
            }

            return points;
        }

        private static bool HasLandingSpacing(
            Vector3[] points,
            int pointCount,
            Vector3 candidate)
        {
            var minimumSpacingSquared =
                MinimumLandingSpacing *
                MinimumLandingSpacing;
            for (var index = 0;
                 index < pointCount;
                 index++)
            {
                if ((points[index] - candidate)
                    .sqrMagnitude < minimumSpacingSquared)
                {
                    return false;
                }
            }

            return true;
        }

        private static void MarkSlam(EnemyBulbLamb enemy)
        {
            if (!IsEnabled || enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            state.SlamSequence++;
            state.PendingSlamSequence =
                state.SlamSequence;
            state.NextPeriodicSlamAt =
                Time.time + PeriodicSlamInterval;
            var impactDelay = Mathf.Max(
                0f,
                enemy.delayBeforeSlam +
                enemy.slamPrepareDuration +
                enemy.slamDuration);
            enemy.StartCoroutine(
                WaitForSlamImpact(
                    enemy,
                    state.PendingSlamSequence,
                    impactDelay));
            Plugin.DebugLog(
                "[3B72.0] Bulb Lamb slam scheduled: " +
                $"impactDelay={impactDelay:F2}s, " +
                $"nextPeriodicSlam={PeriodicSlamInterval:F1}s.");
        }

        private static void ClearSlam(EnemyBulbLamb enemy)
        {
            if (enemy == null)
            {
                return;
            }

            EnemyState state;
            if (States.TryGetValue(enemy, out state))
            {
                state.PendingSlamSequence = 0;
            }
        }

        private static IEnumerator WaitForSlamImpact(
            EnemyBulbLamb enemy,
            int sequence,
            float delay)
        {
            var elapsed = 0f;
            while (elapsed < delay)
            {
                if (enemy == null ||
                    !enemy.gameObject.activeInHierarchy)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            EnemyState state;
            if (enemy == null ||
                !States.TryGetValue(enemy, out state) ||
                state.PendingSlamSequence != sequence)
            {
                yield break;
            }

            state.PendingSlamSequence = 0;
            ForceExplodeAll(enemy);
        }

        internal static void TickPeriodicSlam(
            EnemyBulbLamb enemy)
        {
            if (!IsEnabled || enemy == null)
            {
                return;
            }

            EnemyState state;
            if (!States.TryGetValue(enemy, out state) ||
                Time.time < state.NextPeriodicSlamAt ||
                !GameManager.RoomActive ||
                enemy.state == null ||
                enemy.state.CURRENT_STATE !=
                    StateMachine.State.Idle ||
                Attacking(enemy) ||
                enemy.Spine.AnimationName ==
                    enemy.AttackAnimation)
            {
                return;
            }

            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null)
            {
                state.NextPeriodicSlamAt = Time.time +
                    PeriodicSlamInterval;
                return;
            }

            enemy.StopAllCoroutines();
            enemy.ClearPaths();
            CurrentAttackRoutine(enemy) =
                enemy.StartCoroutine(
                    AttackSlamRoutine(enemy));
            state.NextPeriodicSlamAt = Time.time +
                PeriodicSlamInterval;
            Plugin.DebugLog(
                "[3B72.0] Bulb Lamb periodic slam triggered.");
        }

        private static void MarkLastSpawnedBomb(
            EnemyBulbLamb enemy)
        {
            var projectiles = ActiveProjectiles(enemy);
            if (projectiles == null ||
                projectiles.Count == 0)
            {
                return;
            }

            var bomb = projectiles[
                projectiles.Count - 1];
            if (bomb == null)
            {
                return;
            }

            var marker = bomb.GetComponent<
                EnemyBulbLambBombMarker>();
            if (marker == null)
            {
                marker = bomb.gameObject.AddComponent<
                    EnemyBulbLambBombMarker>();
            }
            marker.Configure(
                bomb,
                BombExplodeTimer(bomb),
                enemy.mortarTrajectoryDuration,
                enemy.transform.position);
        }

        internal static void Trace(string message)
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
                        "3b72.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private static void LogBombExplosionAt(Vector3 position)
        {
            var bombs = new List<KnockableMortarBomb>(
                KnockableMortarBomb.KnockableMortarBombs);
            EnemyBulbLambBombMarker closestMarker = null;
            var closestDistanceSquared = 0.25f * 0.25f;
            for (var index = 0; index < bombs.Count; index++)
            {
                var bomb = bombs[index];
                if (bomb == null ||
                    !bomb.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var marker = bomb.GetComponent<
                    EnemyBulbLambBombMarker>();
                if (marker == null ||
                    marker.HasLoggedExplosion)
                {
                    continue;
                }

                var distanceSquared =
                    (bomb.transform.position - position)
                        .sqrMagnitude;
                if (distanceSquared <= closestDistanceSquared)
                {
                    closestDistanceSquared = distanceSquared;
                    closestMarker = marker;
                }
            }

            if (closestMarker != null)
            {
                closestMarker.LogExplosion(position);
            }
        }

        private static void ForceExplodeAll(
            EnemyBulbLamb triggeringEnemy)
        {
            if (!IsEnabled)
            {
                return;
            }

            var wasAttacking =
                triggeringEnemy != null &&
                Attacking(triggeringEnemy);
            if (triggeringEnemy != null && wasAttacking)
            {
                Attacking(triggeringEnemy) = false;
            }

            try
            {
                var bombs = new List<KnockableMortarBomb>(
                    KnockableMortarBomb.KnockableMortarBombs);
                var forced = 0;
                var skippedAirborne = 0;
                for (var index = 0;
                     index < bombs.Count;
                     index++)
                {
                    var bomb = bombs[index];
                    if (bomb == null ||
                        !bomb.gameObject.activeInHierarchy ||
                        BombIsExploding(bomb))
                    {
                        continue;
                    }

                    var marker = bomb.GetComponent<
                        EnemyBulbLambBombMarker>();
                    if (marker == null)
                    {
                        continue;
                    }
                    if (!marker.IsLanded)
                    {
                        skippedAirborne++;
                        continue;
                    }
                    marker.MarkForcedExplosionRequested();

                    try
                    {
                        bomb.StopAllCoroutines();
                        BombExplodeTimer(bomb) = 0f;
                        bomb.StartCoroutine(
                            DelayedExplodeCharge(bomb));
                        forced++;
                    }
                    catch (Exception exception)
                    {
                        Plugin.Log?.LogError(
                            "[3B72.0] Could not force Bulb Lamb " +
                            $"bomb {bomb.name}: {exception}");
                    }
                }

                Trace(
                    "event=slamForce " +
                    $"forced={forced} " +
                    $"skippedAirborne={skippedAirborne}.");
                Plugin.DebugLog(
                    "[3B72.0] Bulb Lamb slam force-exploded " +
                    $"{forced} landed owner bombs; " +
                    $"skipped {skippedAirborne} airborne bombs.");
            }
            finally
            {
                if (triggeringEnemy != null &&
                    wasAttacking)
                {
                    Attacking(triggeringEnemy) = true;
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            nameof(EnemyBulbLamb.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(
                EnemyBulbLamb __instance)
            {
                Apply(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            nameof(EnemyBulbLamb.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(
                EnemyBulbLamb __instance)
            {
                Restore(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            "AttackSlamRoutine")]
        private static class AttackSlamRoutinePatch
        {
            private static void Prefix(
                EnemyBulbLamb __instance)
            {
                MarkSlam(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            "CleanupAttackState")]
        private static class CleanupAttackStatePatch
        {
            private static void Postfix(
                EnemyBulbLamb __instance)
            {
                ClearSlam(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            "ShootProjectileRoutine")]
        private static class ShootProjectileRoutinePatch
        {
            private static bool Prefix(
                EnemyBulbLamb __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || __instance == null)
                {
                    return true;
                }

                __result = BurstBombRoutine(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            "ClampProjectileTargetPosition")]
        private static class ClampProjectileTargetPositionPatch
        {
            private static bool Prefix(
                Vector3 target,
                ref Vector3 __result)
            {
                if (!IsEnabled ||
                    !TestRoomController.IsInTestRoom)
                {
                    return true;
                }

                __result = target;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyBulbLamb),
            "SpawnBomb")]
        private static class SpawnBombPatch
        {
            private static void Prefix(
                EnemyBulbLamb __instance,
                out float __state)
            {
                __state = __instance != null
                    ? __instance.bombExplodeDelay
                    : 0f;
                if (!IsEnabled || __instance == null)
                {
                    return;
                }

                __instance.bombExplodeDelay =
                    UnityEngine.Random.Range(
                        MinimumExplodeDelay,
                        MaximumExplodeDelay);
                Plugin.DebugLog(
                    "[3B72.0] Bulb Lamb bomb delay: " +
                    $"{__instance.bombExplodeDelay:F2}s after landing.");
            }

            private static void Postfix(
                EnemyBulbLamb __instance,
                float __state)
            {
                if (__instance == null)
                {
                    return;
                }

                __instance.bombExplodeDelay = __state;
                if (!IsEnabled)
                {
                    return;
                }

                MarkLastSpawnedBomb(__instance);
            }
        }

        [HarmonyPatch(
            typeof(Explosion),
            nameof(Explosion.CreateExplosion))]
        private static class BombExplosionLoggingPatch
        {
            private static void Prefix(
                Vector3 position)
            {
                if (!IsEnabled)
                {
                    return;
                }

                LogBombExplosionAt(position);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyBulbLambBombMarker :
        MonoBehaviour
    {
        private KnockableMortarBomb bomb;
        private float spawnedAt;
        private float spawnedAtRealtime;
        private float configuredDelayAfterLanding;
        private float trajectoryDuration;
        private Vector3 spawnOrigin;
        private bool loggedExplosion;
        private bool forcedExplosionRequested;
        private bool landed;
        private float airborneTime;

        internal bool HasLoggedExplosion
        {
            get { return loggedExplosion; }
        }

        internal bool IsLanded
        {
            get { return landed; }
        }

        internal void MarkForcedExplosionRequested()
        {
            forcedExplosionRequested = true;
        }

        internal void Configure(
            KnockableMortarBomb target,
            float delayAfterLanding,
            float moveDuration,
            Vector3 origin)
        {
            bomb = target;
            spawnedAt = Time.time;
            spawnedAtRealtime = Time.realtimeSinceStartup;
            configuredDelayAfterLanding = delayAfterLanding;
            trajectoryDuration = moveDuration;
            spawnOrigin = origin;
            spawnOrigin.z = 0f;
            loggedExplosion = false;
            forcedExplosionRequested = false;
            landed = trajectoryDuration <= 0f;
            airborneTime = 0f;
            EnemyBulbLambBombBarrageMechanic.Trace(
                "event=spawn " +
                $"bombId={GetInstanceID()} " +
                $"configuredAfterLanding={configuredDelayAfterLanding:F3}s " +
                $"trajectory={trajectoryDuration:F3}s " +
                $"position={target.transform.position} " +
                $"origin={spawnOrigin} " +
                $"distanceFromOrigin=" +
                $"{Vector3.Distance(spawnOrigin, target.transform.position):F3} " +
                $"scaledTime={spawnedAt:F3} " +
                $"realtime={spawnedAtRealtime:F3}.");
        }

        private void Update()
        {
            if (landed ||
                loggedExplosion ||
                bomb == null ||
                PlayerRelic.TimeFrozen)
            {
                return;
            }

            airborneTime += Time.deltaTime;
            if (airborneTime < trajectoryDuration)
            {
                return;
            }

            landed = true;
            EnemyBulbLambBombBarrageMechanic.Trace(
                "event=land " +
                $"bombId={GetInstanceID()} " +
                $"trajectory={trajectoryDuration:F3}s " +
                $"elapsed={airborneTime:F3}s " +
                $"totalSinceSpawn=" +
                $"{Time.time - spawnedAt:F3}s " +
                $"totalRealtime=" +
                $"{Time.realtimeSinceStartup - spawnedAtRealtime:F3}s " +
                $"scaledTime={Time.time:F3} " +
                $"realtime={Time.realtimeSinceStartup:F3}.");
        }

        internal void LogExplosion(Vector3 position)
        {
            if (loggedExplosion)
            {
                return;
            }

            loggedExplosion = true;
            var total = Time.time - spawnedAt;
            var totalRealtime =
                Time.realtimeSinceStartup - spawnedAtRealtime;
            var estimatedAfterLanding = Mathf.Max(
                0f,
                total - trajectoryDuration);
            EnemyBulbLambBombBarrageMechanic.Trace(
                "event=explode " +
                $"bombId={GetInstanceID()} " +
                $"configuredAfterLanding={configuredDelayAfterLanding:F3}s " +
                $"estimatedAfterLanding={estimatedAfterLanding:F3}s " +
                $"totalSinceSpawn={total:F3}s " +
                $"totalRealtime={totalRealtime:F3}s " +
                $"position={position} " +
                $"scaledTime={Time.time:F3} " +
                $"realtime={Time.realtimeSinceStartup:F3} " +
                $"hit={bomb != null && bomb.IsHit} " +
                $"forced={forcedExplosionRequested}.");
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyBulbLambSlamPulse :
        MonoBehaviour
    {
        private EnemyBulbLamb owner;

        internal void Configure(EnemyBulbLamb slamOwner)
        {
            owner = slamOwner;
            enabled = owner != null;
        }

        private void Update()
        {
            EnemyBulbLambBombBarrageMechanic
                .TickPeriodicSlam(owner);
        }
    }
}
