using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyArcherPredictiveAim
    {
        private const float ChargeDuration = 1f;
        private const float AimLockDuration = 0.18f;
        private const float ProjectileSpawnOffset = 0.5f;
        private const float MaxPredictionTime = 1f;
        private const float MinimumArrowSpeed = 0.01f;
        private const float MinimumVelocitySqrMagnitude = 0.000001f;

        private static readonly ConditionalWeakTable<EnemyArcher, AimState>
            AimStates =
                new ConditionalWeakTable<EnemyArcher, AimState>();

        private static readonly ConditionalWeakTable<GameObject, ArrowMotion>
            ArrowMotions =
                new ConditionalWeakTable<GameObject, ArrowMotion>();

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(typeof(EnemyArcher), "TargetObject");

        private static readonly MethodInfo OriginalShootArrowRoutine =
            AccessTools.Method(
                typeof(EnemyArcher),
                "ShootArrowRoutine",
                new[]
                {
                    typeof(float),
                    typeof(float),
                    typeof(bool)
                });

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        private static GameObject GetTarget(EnemyArcher archer)
        {
            return TargetObjectField?.GetValue(archer) as GameObject;
        }

        private static AimState GetState(EnemyArcher archer)
        {
            return AimStates.GetOrCreateValue(archer);
        }

        private static bool TryGetPlayerVelocity(
            GameObject target,
            out Vector2 velocity)
        {
            velocity = Vector2.zero;
            var player = target.GetComponent<PlayerFarming>() ??
                target.GetComponentInParent<PlayerFarming>();
            if (player == null ||
                player.state == null ||
                player.IsKnockedOut ||
                player.GoToAndStopping)
            {
                return false;
            }

            if (!IsPredictiveMovementState(player.state.CURRENT_STATE))
            {
                return false;
            }

            var controller = player.playerController;
            var playerUnit = controller?.unitObject;
            if (controller == null || playerUnit == null)
            {
                return false;
            }

            velocity = new Vector2(playerUnit.vx, playerUnit.vy);
            return velocity.sqrMagnitude > MinimumVelocitySqrMagnitude;
        }

        private static bool IsPredictiveMovementState(
            StateMachine.State state)
        {
            switch (state)
            {
                case StateMachine.State.Idle:
                case StateMachine.State.Moving:
                case StateMachine.State.Idle_Winter:
                case StateMachine.State.Moving_Winter:
                case StateMachine.State.Idle_CarryingBody:
                case StateMachine.State.Moving_CarryingBody:
                    return true;
                default:
                    return false;
            }
        }

        private static ArrowMotion GetArrowMotion(EnemyArcher archer)
        {
            if (archer.Arrow == null)
            {
                return null;
            }

            ArrowMotion cached;
            if (ArrowMotions.TryGetValue(archer.Arrow, out cached))
            {
                return cached;
            }

            var projectile = archer.Arrow.GetComponent<Projectile>() ??
                archer.Arrow.GetComponentInChildren<Projectile>(true);
            if (projectile == null)
            {
                return null;
            }

            var speed = Mathf.Abs(
                projectile.Speed * projectile.SpeedMultiplier);
            if (speed <= MinimumArrowSpeed)
            {
                return null;
            }

            var lifetime = projectile.LifeTime;
            if (float.IsNaN(lifetime) ||
                float.IsInfinity(lifetime) ||
                lifetime <= 0f)
            {
                lifetime = MaxPredictionTime;
            }

            var motion = new ArrowMotion(
                speed,
                Mathf.Min(lifetime, MaxPredictionTime));
            ArrowMotions.Add(archer.Arrow, motion);
            return motion;
        }

        private static float SolveInterceptTime(
            Vector2 offset,
            Vector2 targetVelocity,
            float arrowSpeed,
            float maximumTime)
        {
            var a =
                Vector2.Dot(targetVelocity, targetVelocity) -
                arrowSpeed * arrowSpeed;
            var b = 2f * Vector2.Dot(offset, targetVelocity);
            var c = Vector2.Dot(offset, offset);

            if (Mathf.Abs(a) < 0.0001f)
            {
                if (Mathf.Abs(b) < 0.0001f)
                {
                    return -1f;
                }

                var linearTime = -c / b;
                return IsValidInterceptTime(linearTime, maximumTime)
                    ? linearTime
                    : -1f;
            }

            var discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                return -1f;
            }

            var root = Mathf.Sqrt(discriminant);
            var first = (-b - root) / (2f * a);
            var second = (-b + root) / (2f * a);
            if (first > second)
            {
                var swap = first;
                first = second;
                second = swap;
            }

            if (IsValidInterceptTime(first, maximumTime))
            {
                return first;
            }

            return IsValidInterceptTime(second, maximumTime)
                ? second
                : -1f;
        }

        private static bool IsValidInterceptTime(
            float time,
            float maximumTime)
        {
            return time >= 0f &&
                time <= maximumTime &&
                !float.IsNaN(time) &&
                !float.IsInfinity(time);
        }

        private static bool TryBuildSolution(
            EnemyArcher archer,
            out AimSolution solution)
        {
            return TryBuildSolution(archer, 0f, out solution);
        }

        private static bool TryBuildSolution(
            EnemyArcher archer,
            float playerMovementUntilFire,
            out AimSolution solution)
        {
            solution = default(AimSolution);
            var target = GetTarget(archer);
            if (target == null)
            {
                return false;
            }

            var origin = archer.transform.position;
            var targetPosition = GetTargetCenter(target);
            var angle = Utils.GetAngle(origin, targetPosition);
            solution = new AimSolution(
                targetPosition,
                angle,
                Vector2.zero,
                0f,
                target);

            // Explicitly replace the movement velocity with zero when the
            // player is stationary or in a state where velocity is not a
            // stable straight-line prediction input.
            Vector2 targetVelocity;
            TryGetPlayerVelocity(target, out targetVelocity);

            var motion = GetArrowMotion(archer);
            if (motion == null)
            {
                var roomAdjusted = AdjustRoomAim(
                    archer,
                    origin,
                    target,
                    targetPosition,
                    targetVelocity,
                    out var roomLane);
                if (roomAdjusted != targetPosition)
                {
                    solution = new AimSolution(
                        roomAdjusted,
                        Utils.GetAngle(origin, roomAdjusted),
                        targetVelocity,
                        0f,
                        target,
                        roomLane);
                }

                return true;
            }

            var launchTargetPosition =
                (Vector2)targetPosition +
                targetVelocity * Mathf.Max(0f, playerMovementUntilFire);
            var launchOrigin = origin;
            var interceptTime = -1f;
            var predictedPosition = launchTargetPosition;
            for (var iteration = 0; iteration < 3; iteration++)
            {
                interceptTime = SolveInterceptTime(
                    launchTargetPosition - (Vector2)launchOrigin,
                    targetVelocity,
                    motion.Speed,
                    motion.MaximumTime);
                if (interceptTime < 0f)
                {
                    return true;
                }

                predictedPosition =
                    launchTargetPosition +
                    targetVelocity * interceptTime;
                var launchAngle = Utils.GetAngle(
                    launchOrigin,
                    new Vector3(
                        predictedPosition.x,
                        predictedPosition.y,
                        targetPosition.z));
                var radians = launchAngle * Mathf.Deg2Rad;
                launchOrigin = origin + new Vector3(
                    Mathf.Cos(radians) * ProjectileSpawnOffset,
                    Mathf.Sin(radians) * ProjectileSpawnOffset,
                    0f);
            }

            interceptTime = SolveInterceptTime(
                launchTargetPosition - (Vector2)launchOrigin,
                targetVelocity,
                motion.Speed,
                motion.MaximumTime);
            if (interceptTime < 0f)
            {
                return true;
            }

            predictedPosition =
                launchTargetPosition + targetVelocity * interceptTime;
            var predicted = new Vector3(
                predictedPosition.x,
                predictedPosition.y,
                targetPosition.z);
            predicted = AdjustRoomAim(
                archer,
                launchOrigin,
                target,
                predicted,
                targetVelocity,
                out var aimLane);
            var distance = Vector3.Distance(launchOrigin, predicted);
            if (distance > 0.01f &&
                !archer.CheckLineOfSightOnTarget(
                    target,
                    predicted,
                    distance,
                    true))
            {
                return true;
            }

            solution = new AimSolution(
                predicted,
                Utils.GetAngle(launchOrigin, predicted),
                targetVelocity,
                interceptTime,
                target,
                aimLane);
            return true;
        }

        private static Vector3 AdjustRoomAim(
            EnemyArcher archer,
            Vector3 launchOrigin,
            GameObject targetObject,
            Vector3 predicted,
            Vector2 targetVelocity,
            out int roomLane)
        {
            roomLane = 0;
            if (!EnemyArcherRoomCoordinator.TryAdjustAimPoint(
                    archer,
                    predicted,
                    targetVelocity,
                    out var adjusted,
                    out roomLane))
            {
                return predicted;
            }

            var distance = Vector3.Distance(launchOrigin, adjusted);
            if (distance > 0.01f &&
                !archer.CheckLineOfSightOnTarget(
                    targetObject,
                    adjusted,
                    distance,
                    true))
            {
                roomLane = 0;
                return predicted;
            }

            return adjusted;
        }

        private static Vector3 GetTargetCenter(GameObject target)
        {
            var health = target.GetComponent<Health>();
            var collider = health != null
                ? health.CircleCollider2D
                : null;
            if (collider != null && collider.enabled)
            {
                return collider.bounds.center;
            }

            return target.transform.position;
        }

        private static void ApplyAim(
            EnemyArcher archer,
            AimSolution solution)
        {
            archer.state.LookAngle = solution.Angle;
            if (archer.Spine != null &&
                archer.Spine.skeleton != null)
            {
                archer.Spine.skeleton.ScaleX =
                    solution.Angle > 90f && solution.Angle < 270f
                        ? 1f
                        : -1f;
            }

            if (archer.Aiming != null)
            {
                archer.Aiming.transform.eulerAngles =
                    new Vector3(0f, 0f, solution.Angle);
            }
        }

        private static bool TryGetLockedSolution(
            EnemyArcher archer,
            AimState state,
            out AimSolution solution)
        {
            solution = default(AimSolution);
            if (!state.Charging ||
                !state.Locked ||
                Time.frameCount - state.LastUpdatedFrame > 1)
            {
                return false;
            }

            var target = GetTarget(archer);
            if (target == null || target != state.LockedTarget)
            {
                return false;
            }

            var health = target.GetComponent<Health>();
            if (health != null &&
                (!health.enabled || health.CurrentHP <= 0f))
            {
                return false;
            }

            solution = state.LockedSolution;
            return true;
        }

        private static void UpdateVisualAim(
            EnemyArcher archer,
            AimState state,
            bool hasCharge)
        {
            if (!IsEnabled)
            {
                state.ResetCharge();
                return;
            }

            if (!hasCharge ||
                archer.Aiming == null ||
                !archer.Aiming.gameObject.activeSelf)
            {
                if (state.Charging)
                {
                    state.ResetCharge();
                }

                return;
            }

            if (!state.Charging)
            {
                state.BeginCharge();
            }
            else
            {
                state.Elapsed +=
                    Time.deltaTime *
                    Mathf.Max(0f, archer.Spine.timeScale);
            }

            if (state.Locked)
            {
                return;
            }

            var lockStart = ChargeDuration - AimLockDuration;
            var movementUntilFire = state.Elapsed < lockStart
                ? 0f
                : Mathf.Max(0f, ChargeDuration - state.Elapsed);

            AimSolution solution;
            if (!TryBuildSolution(
                    archer,
                    movementUntilFire,
                    out solution))
            {
                return;
            }

            if (state.Elapsed < lockStart)
            {
                ApplyAim(archer, solution);
                return;
            }

            state.Locked = true;
            state.LockedSolution = solution;
            state.LockedTarget = solution.Target;
            state.LastUpdatedFrame = Time.frameCount;
            ApplyAim(archer, solution);
            LogLockSample(archer, state, solution);
        }

        private static void LogLockSample(
            EnemyArcher archer,
            AimState state,
            AimSolution solution)
        {
            if (Time.unscaledTime < state.NextLogTime)
            {
                return;
            }

            state.NextLogTime = Time.unscaledTime + 2f;
            var leadDistance = Vector3.Distance(
                solution.Target.transform.position,
                solution.PredictedPosition);
            Plugin.DebugLog(
                "[3B32.2] Predictive aim locked: " +
                $"archer={archer.name}, " +
                $"arrowSpeed={GetArrowMotion(archer)?.Speed:F2}, " +
                $"playerVelocity={solution.TargetVelocity.x:F4}," +
                $"{solution.TargetVelocity.y:F4}, " +
                $"interceptTime={solution.InterceptTime:F3}, " +
                $"leadDistance={leadDistance:F3}, " +
                $"roomLane={solution.RoomLane}.");
            Plugin.DebugLog(
                "[3B32.2] Predictive aim locked: " +
                $"archer={archer.name}, " +
                $"arrowSpeed={GetArrowMotion(archer)?.Speed:F2}, " +
                $"playerVelocity={solution.TargetVelocity.x:F4}," +
                $"{solution.TargetVelocity.y:F4}, " +
                $"interceptTime={solution.InterceptTime:F3}, " +
                $"leadDistance={leadDistance:F3}, " +
                $"roomLane={solution.RoomLane}.");
        }

        private static bool TryGetPredictedSolution(
            EnemyArcher archer,
            out AimSolution solution)
        {
            var state = GetState(archer);
            return TryGetLockedSolution(archer, state, out solution) ||
                TryBuildSolution(archer, out solution);
        }

        internal static IEnumerator CreateCoverShootRoutine(
            EnemyArcher archer)
        {
            if (!IsEnabled || archer == null)
            {
                return null;
            }

            if (OriginalShootArrowRoutine == null)
            {
                Plugin.Log?.LogError(
                    "Could not resolve EnemyArcher " +
                    "ShootArrowRoutine method.");
                return null;
            }

            // The cover lease is installed before this call. The patch
            // Postfix recognizes it and wraps the iterator returned by the
            // patched factory, so the native routine is never invoked twice.
            return OriginalShootArrowRoutine.Invoke(
                archer,
                new object[] { 0f, 0.05f, true })
                as IEnumerator;
        }

        private static IEnumerator RunShootRoutine(
            EnemyArcher archer,
            IEnumerator original,
            bool hasCharge,
            EnemyArcherRoomCoordinator.ShootLease lease)
        {
            if (lease == null)
            {
                yield break;
            }

            while (!EnemyArcherRoomCoordinator.IsLeaseGranted(lease))
            {
                if (!EnemyArcherRoomCoordinator.IsLeaseUsable(lease))
                {
                    EnemyArcherRoomCoordinator.CancelShootLease(lease);
                    yield break;
                }

                yield return null;
            }

            var state = GetState(archer);
            state.ResetCharge();
            try
            {
                while (original.MoveNext())
                {
                    UpdateVisualAim(archer, state, hasCharge);
                    yield return original.Current;
                }
            }
            finally
            {
                state.ResetCharge();
                EnemyArcherRoomCoordinator.ReleaseShootLease(lease);
            }
        }

        private sealed class AimState
        {
            internal bool Charging;
            internal bool Locked;
            internal float Elapsed;
            internal int LastUpdatedFrame;
            internal GameObject LockedTarget;
            internal AimSolution LockedSolution;
            internal float NextLogTime;

            internal void BeginCharge()
            {
                Charging = true;
                Locked = false;
                Elapsed = 0f;
                LockedTarget = null;
                LockedSolution = default(AimSolution);
            }

            internal void ResetCharge()
            {
                Charging = false;
                Locked = false;
                Elapsed = 0f;
                LockedTarget = null;
                LockedSolution = default(AimSolution);
            }
        }

        private sealed class ArrowMotion
        {
            internal ArrowMotion(float speed, float maximumTime)
            {
                Speed = speed;
                MaximumTime = maximumTime;
            }

            internal float Speed { get; }
            internal float MaximumTime { get; }
        }

        private struct AimSolution
        {
            internal AimSolution(
                Vector3 predictedPosition,
                float angle,
                Vector2 targetVelocity,
                float interceptTime,
                GameObject target)
            {
                PredictedPosition = predictedPosition;
                Angle = angle;
                TargetVelocity = targetVelocity;
                InterceptTime = interceptTime;
                Target = target;
                RoomLane = 0;
            }

            internal AimSolution(
                Vector3 predictedPosition,
                float angle,
                Vector2 targetVelocity,
                float interceptTime,
                GameObject target,
                int roomLane)
            {
                PredictedPosition = predictedPosition;
                Angle = angle;
                TargetVelocity = targetVelocity;
                InterceptTime = interceptTime;
                Target = target;
                RoomLane = roomLane;
            }

            internal Vector3 PredictedPosition { get; }
            internal float Angle { get; }
            internal Vector2 TargetVelocity { get; }
            internal float InterceptTime { get; }
            internal GameObject Target { get; }
            internal int RoomLane { get; }
        }

        [HarmonyPatch(typeof(EnemyArcher), "AimAtTarget")]
        private static class AimAtTargetPatch
        {
            private static bool Prefix(EnemyArcher __instance)
            {
                if (!IsEnabled)
                {
                    return true;
                }

                AimSolution solution;
                if (!TryGetPredictedSolution(__instance, out solution))
                {
                    return true;
                }

                ApplyAim(__instance, solution);
                return false;
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), "ShootSingleArrow")]
        private static class ShootSingleArrowPatch
        {
            private static void Prefix(
                EnemyArcher __instance,
                ref float angle)
            {
                if (!IsEnabled)
                {
                    return;
                }

                AimSolution solution;
                if (!TryGetPredictedSolution(__instance, out solution))
                {
                    return;
                }

                // Preserve the per-arrow cone offset generated by the
                // original wave and move only its center to the prediction.
                var coneOffset = Mathf.DeltaAngle(
                    __instance.state.LookAngle,
                    angle);
                angle = Utils.Repeat(
                    solution.Angle + coneOffset,
                    360f);
            }
        }

        [HarmonyPatch]
        private static class ShootArrowRoutinePatch
        {
            private static MethodBase TargetMethod()
            {
                return OriginalShootArrowRoutine;
            }

            private static void Postfix(
                EnemyArcher __instance,
                bool hasCharge,
                ref IEnumerator __result)
            {
                if (!IsEnabled || __result == null)
                {
                    return;
                }

                Plugin.DebugLog(
                    "[3B33.3] ShootArrowRoutine intercepted: " +
                    $"archer={__instance.name}, hasCharge={hasCharge}, " +
                    "patch=sync-postfix.");

                var shootLease =
                    EnemyArcherRoomCoordinator.TakePreparedCoverLease(
                        __instance) ??
                    EnemyArcherRoomCoordinator.RequestNormalShoot(
                        __instance,
                        !hasCharge);
                __result = RunShootRoutine(
                    __instance,
                    __result,
                    hasCharge,
                    shootLease);
            }
        }
    }
}
