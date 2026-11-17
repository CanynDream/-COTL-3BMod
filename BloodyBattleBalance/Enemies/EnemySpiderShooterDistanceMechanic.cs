using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderShooterDistanceMechanic
    {
        private const float EmergencyInnerDistance = 2.25f;
        private const float EmergencyOuterDistance = 5.75f;
        private const float ComfortMinimumDistance = 2.75f;
        private const float ComfortMaximumDistance = 5.25f;
        private const float RepositionExitMinimum = 3.25f;
        private const float RepositionExitMaximum = 4.75f;
        private const float WanderMinimumRadius = 3f;
        private const float WanderMaximumRadius = 4.8f;
        private const float RepositionMinimumRadius = 3.35f;
        private const float RepositionMaximumRadius = 4.5f;
        private const float MinimumModeDuration = 0.4f;
        private const float PlayerMoveRefreshDistance = 0.75f;
        private const float NoProgressRefreshSeconds = 0.4f;
        private const float ReachedDistance = 0.3f;
        private const float PathRefreshCooldown = 0.2f;
        private const float PinnedRetrySeconds = 0.8f;
        private const float CornerProbeRadius = 0.3f;

        private static readonly float[] CornerOffsets =
        {
            0f,
            30f,
            -30f,
            60f,
            -60f,
            90f,
            -90f,
            120f,
            -120f,
            150f,
            -150f,
            180f
        };

        private enum DistanceMode
        {
            None,
            Reposition,
            WanderMove,
            WanderHold,
            Pinned
        }

        private sealed class DistanceState
        {
            internal DistanceMode Mode;
            internal float ModeStartedAt;
            internal float NextDecisionAt;
            internal float NextPathAt;
            internal float NextRetryAt;
            internal float WaypointDeadline;
            internal float LastProgressAt;
            internal Vector3 LastPosition;
            internal Vector3 LastPlayerPosition;
            internal Vector3 Waypoint;
            internal bool HasWaypoint;
            internal System.Random Random;
        }

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Scorpion Shooter Big", true },
                { "Enemy Scorpion Shooter Medium", true },
                { "Enemy Scorpion Shooter Medium Variant", true }
            };

        private static readonly ConditionalWeakTable<
            EnemySpiderShooter,
            DistanceState> States =
                new ConditionalWeakTable<
                    EnemySpiderShooter,
                    DistanceState>();

        private static readonly HashSet<EnemySpiderShooter> Active =
            new HashSet<EnemySpiderShooter>();

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B45.0] Scorpion Shooter safety movement armed: " +
                "targets=104/105/106, " +
                $"emergency={EmergencyInnerDistance:F2}/" +
                $"{EmergencyOuterDistance:F2}, " +
                $"comfort={ComfortMinimumDistance:F2}/" +
                $"{ComfortMaximumDistance:F2}, " +
                "wander=organic.");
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

        private static DistanceState GetState(
            EnemySpiderShooter enemy)
        {
            var state = States.GetOrCreateValue(enemy);
            if (state.Random == null)
            {
                state.Random = new System.Random(
                    enemy.GetInstanceID() * 397 ^
                    unchecked((int)DateTime.UtcNow.Ticks));
            }
            return state;
        }

        private static bool IsTarget(
            EnemySpiderShooter enemy)
        {
            return enemy != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        private static bool IsPlayerTarget(
            EnemySpiderShooter enemy)
        {
            return enemy.TargetEnemy != null &&
                enemy.TargetEnemy.team == Health.Team.PlayerTeam;
        }

        private static bool IsCombatState(
            EnemySpiderShooter enemy)
        {
            return !enemy.Attacking &&
                enemy.state != null &&
                (enemy.state.CURRENT_STATE ==
                    StateMachine.State.Idle ||
                 enemy.state.CURRENT_STATE ==
                    StateMachine.State.Moving);
        }

        private static bool IsActive(
            EnemySpiderShooter enemy)
        {
            return IsTarget(enemy) &&
                enemy.health != null &&
                enemy.health.CurrentHP > 0f &&
                IsPlayerTarget(enemy) &&
                IsCombatState(enemy) &&
                BloodyBattleDifficulty.IsEnabled &&
                GameManager.RoomActive;
        }

        private static void MaintainDistance(
            EnemySpiderShooter enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!IsActive(enemy))
            {
                if (enemy.Attacking ||
                    enemy.TargetEnemy == null ||
                    enemy.state == null ||
                    enemy.state.CURRENT_STATE !=
                        StateMachine.State.Idle &&
                    enemy.state.CURRENT_STATE !=
                        StateMachine.State.Moving)
                {
                    state.Mode = DistanceMode.None;
                }
                else
                {
                    ResetEnemy(enemy);
                }
                return;
            }

            Active.Add(enemy);
            var now = Time.time;
            var enemyPosition = enemy.transform.position;
            var target = enemy.TargetEnemy;
            var targetPosition = target.transform.position;
            var distance = Vector3.Distance(
                enemyPosition,
                targetPosition);

            if ((enemyPosition - state.LastPosition).sqrMagnitude >
                0.03f * 0.03f)
            {
                state.LastProgressAt = now;
                state.LastPosition = enemyPosition;
            }

            var urgent =
                distance < EmergencyInnerDistance ||
                distance > EmergencyOuterDistance;
            if (urgent &&
                (state.Mode == DistanceMode.None ||
                 state.Mode == DistanceMode.WanderHold ||
                 state.Mode == DistanceMode.WanderMove ||
                 state.Mode == DistanceMode.Pinned))
            {
                StartReposition(
                    enemy,
                    state,
                    targetPosition,
                    now);
            }
            else if (state.Mode == DistanceMode.None)
            {
                EnterHold(
                    enemy,
                    state,
                    targetPosition,
                    now);
            }
            else if (state.Mode == DistanceMode.Reposition)
            {
                var settled =
                    distance >= RepositionExitMinimum &&
                    distance <= RepositionExitMaximum;
                if (settled &&
                    now - state.ModeStartedAt >=
                        MinimumModeDuration)
                {
                    EnterHold(
                        enemy,
                        state,
                        targetPosition,
                        now);
                }
                else if (ShouldRefreshPath(
                    state,
                    targetPosition,
                    now))
                {
                    StartReposition(
                        enemy,
                        state,
                        targetPosition,
                        now);
                }
            }
            else if (state.Mode == DistanceMode.WanderMove)
            {
                var reached =
                    Vector3.Distance(
                        enemyPosition,
                        state.Waypoint) <= ReachedDistance;
                if (reached ||
                    now >= state.WaypointDeadline)
                {
                    EnterHold(
                        enemy,
                        state,
                        targetPosition,
                        now);
                }
                else if (ShouldRefreshPath(
                    state,
                    targetPosition,
                    now))
                {
                    StartWander(
                        enemy,
                        state,
                        targetPosition,
                        now);
                }
            }
            else if (state.Mode == DistanceMode.WanderHold)
            {
                MaintainHold(enemy, state);
                if (now >= state.NextDecisionAt)
                {
                    StartWander(
                        enemy,
                        state,
                        targetPosition,
                        now);
                }
            }
            else if (state.Mode == DistanceMode.Pinned)
            {
                MaintainHold(enemy, state);
                if (now >= state.NextRetryAt)
                {
                    if (distance < EmergencyInnerDistance ||
                        distance > EmergencyOuterDistance)
                    {
                        StartReposition(
                            enemy,
                            state,
                            targetPosition,
                            now);
                    }
                    else
                    {
                        StartWander(
                            enemy,
                            state,
                            targetPosition,
                            now);
                    }
                }
            }

            enemy.state.LookAngle = Utils.GetAngle(
                enemyPosition,
                targetPosition);
        }

        private static void StartReposition(
            EnemySpiderShooter enemy,
            DistanceState state,
            Vector3 playerPosition,
            float now)
        {
            if (now < state.NextPathAt)
            {
                return;
            }

            if (!TryChooseDestination(
                    enemy,
                    playerPosition,
                    true,
                    state,
                    out var destination))
            {
                EnterPinned(enemy, state, now);
                return;
            }

            state.Mode = DistanceMode.Reposition;
            state.ModeStartedAt = now;
            state.NextPathAt = now + PathRefreshCooldown;
            state.WaypointDeadline = now + 3f;
            state.LastProgressAt = now;
            state.LastPosition = enemy.transform.position;
            state.LastPlayerPosition = playerPosition;
            state.Waypoint = destination;
            state.HasWaypoint = true;
            GiveMoveCommand(enemy, destination);
        }

        private static void StartWander(
            EnemySpiderShooter enemy,
            DistanceState state,
            Vector3 playerPosition,
            float now)
        {
            if (now < state.NextPathAt)
            {
                return;
            }

            if (!TryChooseDestination(
                    enemy,
                    playerPosition,
                    false,
                    state,
                    out var destination))
            {
                EnterPinned(enemy, state, now);
                return;
            }

            state.Mode = DistanceMode.WanderMove;
            state.ModeStartedAt = now;
            state.NextPathAt = now + PathRefreshCooldown;
            state.WaypointDeadline = now + 2.5f;
            state.LastProgressAt = now;
            state.LastPosition = enemy.transform.position;
            state.LastPlayerPosition = playerPosition;
            state.Waypoint = destination;
            state.HasWaypoint = true;
            GiveMoveCommand(enemy, destination);
        }

        private static void GiveMoveCommand(
            EnemySpiderShooter enemy,
            Vector3 destination)
        {
            enemy.givePath(
                destination,
                enemy.TargetEnemy.gameObject,
                false,
                false);
            enemy.speed =
                enemy.maxSpeed *
                enemy.SpeedMultiplier;
        }

        private static void EnterHold(
            EnemySpiderShooter enemy,
            DistanceState state,
            Vector3 playerPosition,
            float now)
        {
            MaintainHold(enemy, state);
            state.Mode = DistanceMode.WanderHold;
            state.ModeStartedAt = now;
            state.LastPlayerPosition = playerPosition;
            state.NextDecisionAt =
                now + Range(state.Random, 0.6f, 1.2f);
            state.NextPathAt = now;
            state.HasWaypoint = false;
        }

        private static void EnterPinned(
            EnemySpiderShooter enemy,
            DistanceState state,
            float now)
        {
            MaintainHold(enemy, state);
            state.Mode = DistanceMode.Pinned;
            state.ModeStartedAt = now;
            state.NextRetryAt = now + PinnedRetrySeconds;
            state.HasWaypoint = false;
        }

        private static void MaintainHold(
            EnemySpiderShooter enemy,
            DistanceState state)
        {
            enemy.ClearPaths();
            enemy.speed = 0f;
            if (enemy.rb != null)
            {
                enemy.rb.velocity = Vector2.zero;
            }
            if (enemy.state != null)
            {
                enemy.state.CURRENT_STATE =
                    StateMachine.State.Idle;
            }
        }

        private static bool ShouldRefreshPath(
            DistanceState state,
            Vector3 playerPosition,
            float now)
        {
            if (now < state.NextPathAt)
            {
                return false;
            }

            return
                !state.HasWaypoint ||
                Vector3.Distance(
                    playerPosition,
                    state.LastPlayerPosition) >=
                    PlayerMoveRefreshDistance ||
                now - state.LastProgressAt >=
                    NoProgressRefreshSeconds;
        }

        private static bool TryChooseDestination(
            EnemySpiderShooter enemy,
            Vector3 playerPosition,
            bool cornerAware,
            DistanceState state,
            out Vector3 destination)
        {
            var enemyPosition = enemy.transform.position;
            var away = enemyPosition - playerPosition;
            if (away.sqrMagnitude < 0.001f)
            {
                away = Vector3.right;
            }

            var baseAngle = Mathf.Atan2(away.y, away.x) *
                Mathf.Rad2Deg;
            for (var attempt = 0;
                 attempt < CornerOffsets.Length;
                 attempt++)
            {
                float offset;
                if (cornerAware)
                {
                    offset = CornerOffsets[attempt];
                }
                else if (attempt < 8)
                {
                    offset = Range(
                        state.Random,
                        -80f,
                        80f);
                }
                else
                {
                    offset = CornerOffsets[
                        attempt - 8];
                }

                var radius = cornerAware
                    ? Range(
                        state.Random,
                        RepositionMinimumRadius,
                        RepositionMaximumRadius)
                    : Range(
                        state.Random,
                        WanderMinimumRadius,
                        WanderMaximumRadius);
                var angle =
                    (baseAngle + offset) *
                    Mathf.Deg2Rad;
                var candidate =
                    playerPosition +
                    new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius);
                if (!HasClearApproach(
                        enemy,
                        candidate))
                {
                    continue;
                }

                destination = candidate;
                return true;
            }

            destination = enemyPosition;
            return false;
        }

        private static bool HasClearApproach(
            EnemySpiderShooter enemy,
            Vector3 destination)
        {
            var origin = enemy.transform.position;
            var delta = destination - origin;
            var distance = delta.magnitude;
            if (distance <= 0.05f)
            {
                return true;
            }

            var hits = Physics2D.CircleCastAll(
                origin,
                CornerProbeRadius,
                delta / distance,
                distance,
                enemy.layerToCheck);
            for (var index = 0;
                 index < hits.Length;
                 index++)
            {
                var collider = hits[index].collider;
                if (collider == null ||
                    collider.transform == enemy.transform ||
                    collider.transform.IsChildOf(
                        enemy.transform))
                {
                    continue;
                }
                if (collider.GetComponentInParent<Health>() != null)
                {
                    continue;
                }
                return false;
            }
            return true;
        }

        private static float Range(
            System.Random random,
            float minimum,
            float maximum)
        {
            return minimum +
                (float)random.NextDouble() *
                (maximum - minimum);
        }

        private static void ResetEnemy(
            EnemySpiderShooter enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            enemy.ClearPaths();
            enemy.speed = 0f;
            if (enemy.rb != null)
            {
                enemy.rb.velocity = Vector2.zero;
            }
            state.Mode = DistanceMode.None;
            state.NextDecisionAt = 0f;
            state.NextPathAt = 0f;
            state.NextRetryAt = 0f;
            state.WaypointDeadline = 0f;
            state.LastProgressAt = 0f;
            state.HasWaypoint = false;
            Active.Remove(enemy);
        }

        private static void RestoreAll(string reason)
        {
            var enemies =
                new EnemySpiderShooter[Active.Count];
            Active.CopyTo(enemies);
            foreach (var enemy in enemies)
            {
                ResetEnemy(enemy);
            }
            Active.Clear();
        }

        private static bool ShouldBlockNativeWander(
            EnemySpider enemy)
        {
            var shooter =
                enemy as EnemySpiderShooter;
            return IsTarget(shooter) &&
                States.TryGetValue(shooter, out var state) &&
                (state.Mode == DistanceMode.WanderHold ||
                 state.Mode == DistanceMode.Pinned) &&
                BloodyBattleDifficulty.IsEnabled &&
                GameManager.RoomActive;
        }

        private static string NormalizeTargetName(
            string rawName)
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
            if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace >= 0)
                {
                    name = name.Substring(firstSpace + 1).TrimStart();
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

        [HarmonyPatch(
            typeof(EnemySpider),
            "LateUpdate")]
        private static class LateUpdatePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                var shooter =
                    __instance as EnemySpiderShooter;
                if (shooter != null)
                {
                    MaintainDistance(shooter);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            "GetNewTargetPosition")]
        private static class RandomTargetPatch
        {
            private static bool Prefix(EnemySpider __instance)
            {
                return !ShouldBlockNativeWander(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            "Flee")]
        private static class FleePatch
        {
            private static bool Prefix(EnemySpider __instance)
            {
                return !ShouldBlockNativeWander(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                var shooter =
                    __instance as EnemySpiderShooter;
                if (IsTarget(shooter))
                {
                    ResetEnemy(shooter);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                var shooter =
                    __instance as EnemySpiderShooter;
                if (IsTarget(shooter))
                {
                    ResetEnemy(shooter);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnDie))]
        private static class OnDiePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                var shooter =
                    __instance as EnemySpiderShooter;
                if (IsTarget(shooter))
                {
                    ResetEnemy(shooter);
                }
            }
        }
    }
}
