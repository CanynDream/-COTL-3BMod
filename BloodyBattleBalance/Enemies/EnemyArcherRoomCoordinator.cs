using BloodyBattleBalance.GameModes;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyArcherRoomCoordinator
    {
        private const bool EnableFormationSpread = true;
        private const int MaximumConcurrentShots = 2;
        private const float OwnCoverCooldownDuration = 5f;
        private const float RoomRetreatCoverInterval = 4f;
        private const float LeaseTimeout = 12f;
        private const float ArcherRefreshInterval = 0.25f;
        private const float FallbackRoomRadius = 18f;
        private const float AimLaneOffset = 1.15f;
        private const float MinimumFormationDistance = 4.5f;
        private const float MaximumFormationDistance = 6.5f;

        private static readonly Dictionary<GameObject, RoomState> RoomStates =
            new Dictionary<GameObject, RoomState>();

        private static readonly RoomState FallbackRoomState =
            new RoomState(null, false);

        private static readonly ConditionalWeakTable<EnemyArcher, LeaseHolder>
            LeaseHolders =
                new ConditionalWeakTable<EnemyArcher, LeaseHolder>();

        private static readonly ConditionalWeakTable<EnemyArcher, FormationState>
            FormationStates =
                new ConditionalWeakTable<EnemyArcher, FormationState>();

        private static readonly ConditionalWeakTable<EnemyArcher, ShotPacingState>
            ShotPacingStates =
                new ConditionalWeakTable<EnemyArcher, ShotPacingState>();

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(typeof(EnemyArcher), "TargetObject");

        private static readonly FieldInfo ArcherStateField =
            AccessTools.Field(typeof(EnemyArcher), "MyState");

        private static readonly FieldInfo ShootDelayField =
            AccessTools.Field(typeof(EnemyArcher), "ShootDelay");

        private static readonly FieldInfo LastArcherShotField =
            AccessTools.Field(typeof(EnemyArcher), "LastArcherShot");

        private static readonly MethodInfo TeleportMethod =
            AccessTools.Method(typeof(EnemyArcher), "Teleport");

        private static readonly MethodInfo DoWaitForTargetMethod =
            AccessTools.Method(
                typeof(EnemyArcher),
                "DoWaitForTarget");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            ResetRoomStates();
            Plugin.DebugLog("[3B33.3] EnemyArcher room coordinator initialized.");
            if (EnableFormationSpread)
            {
                Plugin.DebugLog(
                    "[3B33.3] Formation spread enabled for multiple " +
                    "archers targeting the same player.");
            }
        }

        internal static void Shutdown()
        {
            ResetRoomStates();
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            var archers = UnityEngine.Object.FindObjectsOfType<EnemyArcher>();
            for (var index = 0; index < archers.Length; index++)
            {
                ConfigureArcherShotPacing(archers[index], enabled);
            }
        }

        internal static void ConfigureArcherShotPacing(
            EnemyArcher archer)
        {
            ConfigureArcherShotPacing(archer, IsEnabled);
        }

        private static void ConfigureArcherShotPacing(
            EnemyArcher archer,
            bool enabled)
        {
            if (archer == null)
            {
                return;
            }

            var state = ShotPacingStates.GetOrCreateValue(archer);
            if (!state.Captured)
            {
                state.OriginalGlobalShotDelay =
                    archer.GlobalShotDelay;
                state.Captured = true;
            }

            archer.GlobalShotDelay = enabled
                ? 0f
                : state.OriginalGlobalShotDelay;
        }

        internal static ShootLease RequestNormalShoot(
            EnemyArcher archer,
            bool allowCustomAnimation)
        {
            Plugin.DebugLog(
                "[3B33.3] Fire token requested: " +
                $"archer={(archer != null ? archer.name : "<none>")}, " +
                $"available={IsArcherAvailable(archer)}, " +
                $"state={(archer != null && archer.state != null ? archer.state.CURRENT_STATE.ToString() : "<none>")}, " +
                $"allowCustomAnimation={allowCustomAnimation}.");
            if (!IsEnabled || !IsArcherAvailable(archer))
            {
                return null;
            }

            var room = GetRoomState(archer);
            var holder = LeaseHolders.GetOrCreateValue(archer);
            if (holder.Current != null &&
                !holder.Current.Released &&
                !holder.Current.Cancelled)
            {
                return holder.Current;
            }

            var lease = new ShootLease(
                archer,
                room,
                false,
                allowCustomAnimation);
            holder.Current = lease;
            room.Pending.Add(lease);
            room.Update(archer);
            return lease;
        }

        internal static ShootLease TakePreparedCoverLease(
            EnemyArcher archer)
        {
            if (archer == null)
            {
                return null;
            }

            var holder = LeaseHolders.GetOrCreateValue(archer);
            var lease = holder.Current;
            return lease != null &&
                lease.Cover &&
                lease.Granted &&
                !lease.Released &&
                !lease.Cancelled
                    ? lease
                    : null;
        }

        internal static bool TryGetShotLeaseStatus(
            EnemyArcher archer,
            out bool granted,
            out float pendingAge)
        {
            granted = false;
            pendingAge = 0f;
            if (archer == null)
            {
                return false;
            }

            var lease = LeaseHolders
                .GetOrCreateValue(archer)
                .Current;
            if (lease == null ||
                lease.Released ||
                lease.Cancelled)
            {
                return false;
            }

            granted = lease.Granted;
            pendingAge = Mathf.Max(
                0f,
                Time.unscaledTime - lease.RequestedAt);
            return true;
        }

        internal static bool IsLeaseGranted(ShootLease lease)
        {
            if (lease == null ||
                lease.Released ||
                lease.Cancelled)
            {
                return false;
            }

            if (!IsEnabled || !IsArcherAvailable(lease.Archer))
            {
                CancelShootLease(lease);
                return false;
            }

            lease.Room.Update(lease.Archer);
            return lease.Granted;
        }

        internal static bool IsLeaseUsable(ShootLease lease)
        {
            return lease != null &&
                !lease.Released &&
                !lease.Cancelled &&
                IsEnabled &&
                IsArcherAvailable(lease.Archer);
        }

        internal static void ReleaseShootLease(ShootLease lease)
        {
            if (lease == null || lease.Released)
            {
                return;
            }

            lease.Released = true;
            lease.Granted = false;
            lease.Room.Remove(lease);
            if (lease.Archer == null)
            {
                return;
            }

            var holder = LeaseHolders.GetOrCreateValue(lease.Archer);
            if (holder.Current == lease)
            {
                holder.Current = null;
            }

            if (!lease.Cover)
            {
                return;
            }

            holder.CoverCooldownUntil =
                Time.time + OwnCoverCooldownDuration;
            ShootDelayField?.SetValue(
                lease.Archer,
                Mathf.Max(
                    OwnCoverCooldownDuration,
                    lease.Archer.GlobalShotDelay));
            var gameManager = GameManager.GetInstance();
            if (gameManager != null)
            {
                LastArcherShotField?.SetValue(
                    null,
                    gameManager.CurrentTime);
            }

            Plugin.DebugLog(
                "[3B33.3] Cover fire ended: " +
                $"archer={lease.Archer.name}, " +
                $"cooldown={OwnCoverCooldownDuration:F0}s.");
            lease.Room.Update(lease.Archer);
        }

        internal static void CancelShootLease(ShootLease lease)
        {
            if (lease == null || lease.Released)
            {
                return;
            }

            lease.Cancelled = true;
            lease.Granted = false;
            lease.Room.Remove(lease);
            if (lease.Archer == null)
            {
                return;
            }

            var holder = LeaseHolders.GetOrCreateValue(lease.Archer);
            if (holder.Current == lease)
            {
                holder.Current = null;
            }
        }

        internal static bool TryAdjustAimPoint(
            EnemyArcher archer,
            Vector3 predicted,
            Vector2 targetVelocity,
            out Vector3 adjusted,
            out int aimLane)
        {
            adjusted = predicted;
            aimLane = 0;
            if (!IsEnabled || archer == null)
            {
                return false;
            }

            var holder = LeaseHolders.GetOrCreateValue(archer);
            var lease = holder.Current;
            if (lease == null ||
                !lease.Granted ||
                lease.Released ||
                lease.Cancelled)
            {
                return false;
            }

            aimLane = lease.AimLane;
            if (aimLane == 0)
            {
                return false;
            }

            var fromArcher = predicted - archer.transform.position;
            fromArcher.z = 0f;
            if (fromArcher.sqrMagnitude < 0.001f)
            {
                fromArcher = new Vector3(
                    targetVelocity.x,
                    targetVelocity.y,
                    0f);
            }

            if (fromArcher.sqrMagnitude < 0.001f)
            {
                aimLane = 0;
                return false;
            }

            var lateral = new Vector3(
                -fromArcher.y,
                fromArcher.x,
                0f).normalized;
            adjusted = predicted +
                lateral * (AimLaneOffset * Mathf.Sign(aimLane));
            adjusted.z = predicted.z;
            return true;
        }

        private static bool TryStartRetreatWithCover(
            EnemyArcher threatened)
        {
            if (TeleportMethod == null ||
                !IsReadyForMovementAction(threatened))
            {
                return false;
            }

            var target = GetTarget(threatened);
            if (target == null)
            {
                return false;
            }

            var room = GetRoomState(threatened);
            room.RefreshArchers(threatened, true);
            if (room.Archers.Count < 2 ||
                Time.time < room.NextRetreatCoverTime)
            {
                return false;
            }

            var cover = FindCoverArcher(
                room,
                threatened,
                target);
            try
            {
                TeleportMethod.Invoke(threatened, null);
                EnemyArcherMovementWatchdog.MarkRetreatStarted(
                    threatened);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }

            room.NextRetreatCoverTime =
                Time.time + RoomRetreatCoverInterval;
            if (cover == null)
            {
                Plugin.DebugLog(
                    "[3B33.3] Archer retreated without cover: " +
                    $"archer={threatened.name}, roomArchers=" +
                    $"{room.Archers.Count}, active=" +
                    $"{room.Active.Count}/" +
                    $"{MaximumConcurrentShots}.");
                return true;
            }

            ShootLease lease;
            if (!TryAcquireCoverLease(room, cover, out lease))
            {
                return true;
            }

            try
            {
                cover.StopAllCoroutines();
                var routine =
                    EnemyArcherPredictiveAim.CreateCoverShootRoutine(
                        cover);
                if (routine == null)
                {
                    CancelShootLease(lease);
                    RestartTargeting(cover);
                    return true;
                }

                cover.StartCoroutine(routine);
                Plugin.DebugLog(
                    "[3B33.3] Cover fire started: " +
                    $"retreat={threatened.name}, " +
                    $"cover={cover.name}, " +
                    $"active={room.Active.Count}/" +
                    $"{MaximumConcurrentShots}, " +
                    $"lane={lease.AimLane}.");
            }
            catch (Exception exception)
            {
                CancelShootLease(lease);
                RestartTargeting(cover);
                Debug.LogException(exception);
            }

            return true;
        }

        private static void RestartTargeting(EnemyArcher archer)
        {
            if (archer == null ||
                !archer.isActiveAndEnabled ||
                DoWaitForTargetMethod == null)
            {
                return;
            }

            try
            {
                DoWaitForTargetMethod.Invoke(archer, null);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static bool TryAcquireCoverLease(
            RoomState room,
            EnemyArcher cover,
            out ShootLease lease)
        {
            lease = null;
            if (!IsEnabled ||
                !IsArcherAvailable(cover) ||
                room.Active.Count >= MaximumConcurrentShots)
            {
                return false;
            }

            var holder = LeaseHolders.GetOrCreateValue(cover);
            if (holder.Current != null &&
                !holder.Current.Released &&
                !holder.Current.Cancelled)
            {
                return false;
            }

            if (Time.time < holder.CoverCooldownUntil ||
                !IsReadyForMovementAction(cover))
            {
                return false;
            }

            lease = new ShootLease(
                cover,
                room,
                true,
                false)
            {
                Granted = true,
                GrantedAt = Time.unscaledTime,
                AimLane = ChooseAimLane(room)
            };
            holder.Current = lease;
            room.Active.Add(lease);
            return true;
        }

        private static EnemyArcher FindCoverArcher(
            RoomState room,
            EnemyArcher threatened,
            GameObject target)
        {
            EnemyArcher best = null;
            var bestScore = float.MaxValue;
            for (var index = 0; index < room.Archers.Count; index++)
            {
                var candidate = room.Archers[index];
                if (candidate == threatened ||
                    !IsArcherAvailable(candidate) ||
                    GetTarget(candidate) != target ||
                    !IsReadyForMovementAction(candidate))
                {
                    continue;
                }

                var holder = LeaseHolders.GetOrCreateValue(candidate);
                if ((holder.Current != null &&
                     !holder.Current.Released &&
                     !holder.Current.Cancelled) ||
                    Time.time < holder.CoverCooldownUntil)
                {
                    continue;
                }

                var candidatePosition =
                    candidate.transform.position;
                var distance = Vector3.Distance(
                    candidatePosition,
                    target.transform.position);
                if (distance < 3f ||
                    distance > 8f ||
                    !candidate.CheckLineOfSightOnTarget(
                        target,
                        target.transform.position,
                        Mathf.Min(distance, candidate.VisionRange),
                        true))
                {
                    continue;
                }

                var threatenedSide = GetSideOfTarget(
                    threatened.transform.position,
                    target.transform.position);
                var candidateSide = GetSideOfTarget(
                    candidatePosition,
                    target.transform.position);
                var sidePenalty =
                    threatenedSide != 0 &&
                    candidateSide != 0 &&
                    threatenedSide != candidateSide
                        ? 0f
                        : 10f;
                var score = sidePenalty +
                    Mathf.Abs(distance - 5f);
                if (score < bestScore)
                {
                    best = candidate;
                    bestScore = score;
                }
            }

            return best;
        }

        private static float GetSideOfTarget(
            Vector3 position,
            Vector3 targetPosition)
        {
            var delta = position - targetPosition;
            if (Mathf.Abs(delta.x) < 0.01f &&
                Mathf.Abs(delta.y) < 0.01f)
            {
                return 0f;
            }

            return Mathf.Sign(delta.x);
        }

        private static int ChooseAimLane(RoomState room)
        {
            for (var index = 0; index < room.Active.Count; index++)
            {
                var active = room.Active[index];
                if (active == null ||
                    active.Released ||
                    active.Cancelled)
                {
                    continue;
                }

                if (active.AimLane == 0)
                {
                    return 1;
                }

                return active.AimLane > 0 ? -1 : 1;
            }

            return 0;
        }

        private static bool TryGetFormationPoint(
            EnemyArcher archer,
            Vector3 original,
            out Vector3 formation)
        {
            formation = original;
            var target = GetTarget(archer);
            if (target == null ||
                !IsReadyForMovementAction(archer))
            {
                return false;
            }

            var room = GetRoomState(archer);
            room.RefreshArchers(archer, false);
            if (room.Archers.Count < 2)
            {
                return false;
            }

            var index = room.Archers.IndexOf(archer);
            if (index < 0)
            {
                return false;
            }

            var targetPosition = target.transform.position;
            var averageDirection = Vector3.zero;
            for (var memberIndex = 0;
                 memberIndex < room.Archers.Count;
                 memberIndex++)
            {
                var member = room.Archers[memberIndex];
                if (member == null ||
                    !IsArcherAvailable(member))
                {
                    continue;
                }

                var delta =
                    member.transform.position - targetPosition;
                delta.z = 0f;
                if (delta.sqrMagnitude > 0.001f)
                {
                    averageDirection += delta.normalized;
                }
            }

            if (averageDirection.sqrMagnitude < 0.001f)
            {
                averageDirection = Vector3.right;
            }

            var baseAngle = Mathf.Atan2(
                averageDirection.y,
                averageDirection.x) * Mathf.Rad2Deg;
            var separation = Mathf.Clamp(
                240f / Mathf.Max(1, room.Archers.Count - 1),
                42f,
                100f);
            var centeredIndex =
                index - (room.Archers.Count - 1) * 0.5f;
            var angle =
                (baseAngle + centeredIndex * separation) *
                Mathf.Deg2Rad;
            var distance = Mathf.Clamp(
                archer.MaintainDistance + 1.5f,
                MinimumFormationDistance,
                MaximumFormationDistance);
            formation = targetPosition + new Vector3(
                Mathf.Cos(angle) * distance,
                Mathf.Sin(angle) * distance,
                archer.transform.position.z - targetPosition.z);
            if (!IsFormationReachable(archer, formation))
            {
                var state = FormationStates.GetOrCreateValue(archer);
                if (Time.unscaledTime >= state.NextLogTime)
                {
                    state.NextLogTime = Time.unscaledTime + 3f;
                    Debug.LogWarning(
                        "[3B33.3] Formation target rejected: " +
                        $"archer={archer.name}, " +
                        $"candidate={formation}, " +
                        $"fallback={original}.");
                }

                formation = original;
                return false;
            }

            var applied =
                Vector3.Distance(formation, original) > 0.25f;
            if (applied)
            {
                var state = FormationStates.GetOrCreateValue(archer);
                if (Time.unscaledTime >= state.NextLogTime)
                {
                    state.NextLogTime = Time.unscaledTime + 3f;
                    Plugin.DebugLog(
                        "[3B33.3] Formation target applied: " +
                        $"archer={archer.name}, " +
                        $"candidate={formation}, " +
                        $"native={original}, " +
                        $"roomArchers={room.Archers.Count}, " +
                        $"testRoom={TestRoom.TestRoomController.IsInTestRoom}.");
                }
            }

            return applied;
        }

        private static bool IsFormationReachable(
            EnemyArcher archer,
            Vector3 formation)
        {
            if (archer == null ||
                formation.sqrMagnitude < 0.001f)
            {
                return false;
            }

            // The test room has no NavGraph coverage for its custom world
            // coordinates. Its enemies already use the 3B33.4 direct-path
            // fallback, so the native A* reachability query would reject every
            // formation point despite the room floor being traversable.
            if (TestRoom.TestRoomController.IsInTestRoom)
            {
                return true;
            }

            try
            {
                return archer.IsPathPossible(
                    archer.transform.position,
                    formation);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static RoomState GetRoomState(EnemyArcher archer)
        {
            var root = GetRoomRoot(archer);
            if (root == null)
            {
                return FallbackRoomState;
            }

            RoomState state;
            if (!RoomStates.TryGetValue(root, out state))
            {
                state = new RoomState(root, true);
                RoomStates[root] = state;
            }

            return state;
        }

        private static GameObject GetRoomRoot(EnemyArcher archer)
        {
            var testRoomRoot =
                TestRoom.TestRoomController.TestRoomRootObject;
            if (testRoomRoot != null &&
                archer.transform.IsChildOf(testRoomRoot.transform))
            {
                return testRoomRoot;
            }

            var generator = BiomeGenerator.Instance;
            var currentRoom = generator?.CurrentRoom;
            return currentRoom?.GameObject;
        }

        private static bool IsArcherAvailable(EnemyArcher archer)
        {
            return archer != null &&
                archer.isActiveAndEnabled &&
                archer.health != null &&
                archer.health.HP > 0f &&
                archer.state != null;
        }

        private static bool IsReadyForMovementAction(EnemyArcher archer)
        {
            if (archer == null || archer.state == null)
            {
                return false;
            }

            var archerState = ArcherStateField?.GetValue(archer);
            return archerState != null &&
                archerState.ToString() == "Idle" &&
                IsMovementOrIdleState(
                    archer.state.CURRENT_STATE);
        }

        private static bool IsReadyToStartShoot(ShootLease lease)
        {
            var archer = lease?.Archer;
            if (!IsArcherAvailable(archer))
            {
                return false;
            }

            if (IsMovementOrIdleState(
                    archer.state.CURRENT_STATE))
            {
                return true;
            }

            if (!lease.AllowCustomAnimation)
            {
                return false;
            }

            // Dodge-triggered counter shots are created while the archer can
            // still be in a transient hit pose. The original iterator changes
            // the public state to CustomAnimation as soon as it starts, so the
            // token must not leave these requests pending forever.
            return archer.state.CURRENT_STATE ==
                    StateMachine.State.CustomAnimation ||
                archer.state.CURRENT_STATE == StateMachine.State.HitLeft ||
                archer.state.CURRENT_STATE == StateMachine.State.HitRight;
        }

        private static bool IsMovementOrIdleState(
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

        private static GameObject GetTarget(EnemyArcher archer)
        {
            return TargetObjectField?.GetValue(archer) as GameObject;
        }

        private static void ResetRoomStates()
        {
            foreach (var room in RoomStates.Values)
            {
                room.Reset();
            }

            RoomStates.Clear();
            FallbackRoomState.Reset();
        }

        internal sealed class ShootLease
        {
            internal ShootLease(
                EnemyArcher archer,
                RoomState room,
                bool cover,
                bool allowCustomAnimation)
            {
                Archer = archer;
                Room = room;
                Cover = cover;
                AllowCustomAnimation = allowCustomAnimation;
                RequestedAt = Time.unscaledTime;
            }

            internal EnemyArcher Archer { get; }
            internal RoomState Room { get; }
            internal bool Cover { get; }
            internal bool AllowCustomAnimation { get; }
            internal bool Granted;
            internal bool Released;
            internal bool Cancelled;
            internal int AimLane;
            internal float GrantedAt;
            internal float RequestedAt;
        }

        internal sealed class RoomState
        {
            internal RoomState(GameObject root, bool useRoot)
            {
                Root = root;
                UseRoot = useRoot;
            }

            internal GameObject Root { get; }
            internal bool UseRoot { get; }
            internal readonly List<ShootLease> Pending =
                new List<ShootLease>();
            internal readonly List<ShootLease> Active =
                new List<ShootLease>();
            internal readonly List<EnemyArcher> Archers =
                new List<EnemyArcher>();
            internal float NextArcherRefreshTime;
            internal float NextRetreatCoverTime;
            internal GameObject CachedTarget;

            internal void Update(EnemyArcher anchor)
            {
                for (var index = Active.Count - 1; index >= 0; index--)
                {
                    var lease = Active[index];
                    if (lease == null ||
                        lease.Released ||
                        lease.Cancelled ||
                        !IsArcherAvailable(lease.Archer) ||
                        Time.unscaledTime - lease.GrantedAt >
                        LeaseTimeout)
                    {
                        if (lease != null && !lease.Released)
                        {
                            ReleaseShootLease(lease);
                        }
                        else
                        {
                            Active.RemoveAt(index);
                        }
                    }
                }

                for (var index = Pending.Count - 1; index >= 0; index--)
                {
                    var lease = Pending[index];
                    if (lease == null ||
                        lease.Cancelled ||
                        lease.Released ||
                        !IsArcherAvailable(lease.Archer))
                    {
                        if (lease != null && !lease.Released)
                        {
                            lease.Cancelled = true;
                            if (lease.Archer != null)
                            {
                                var holder =
                                    LeaseHolders.GetOrCreateValue(
                                        lease.Archer);
                                if (holder.Current == lease)
                                {
                                    holder.Current = null;
                                }
                            }
                        }
                        Pending.RemoveAt(index);
                    }
                }

                while (Active.Count < MaximumConcurrentShots)
                {
                    ShootLease next = null;
                    for (var index = 0; index < Pending.Count; index++)
                    {
                        var lease = Pending[index];
                        var holder =
                            LeaseHolders.GetOrCreateValue(lease.Archer);
                        if (!lease.Granted &&
                            Time.time >= holder.CoverCooldownUntil &&
                            IsReadyToStartShoot(lease))
                        {
                            next = lease;
                            Pending.RemoveAt(index);
                            break;
                        }
                    }

                    if (next == null)
                    {
                        break;
                    }

                    next.Granted = true;
                    next.GrantedAt = Time.unscaledTime;
                    next.AimLane = ChooseAimLane(this);
                    Active.Add(next);
                    Plugin.DebugLog(
                        "[3B33.3] Fire token granted: " +
                        $"archer={next.Archer.name}, " +
                        $"kind={(next.Cover ? "cover" : "normal")}, " +
                        $"active={Active.Count}/" +
                        $"{MaximumConcurrentShots}, " +
                        $"lane={next.AimLane}.");
                }

                RefreshArchers(anchor, false);
            }

            internal void RefreshArchers(
                EnemyArcher anchor,
                bool force)
            {
                if (anchor == null)
                {
                    return;
                }

                var target = GetTarget(anchor);
                if (!force &&
                    Time.unscaledTime < NextArcherRefreshTime &&
                    target == CachedTarget)
                {
                    return;
                }

                CachedTarget = target;
                NextArcherRefreshTime =
                    Time.unscaledTime + ArcherRefreshInterval;
                Archers.Clear();
                if (!IsEnabled)
                {
                    return;
                }

                var all = UnityEngine.Object
                    .FindObjectsOfType<EnemyArcher>();
                for (var index = 0; index < all.Length; index++)
                {
                    var candidate = all[index];
                    if (!IsArcherAvailable(candidate) ||
                        GetTarget(candidate) != target)
                    {
                        continue;
                    }

                    if (UseRoot && Root != null)
                    {
                        if (!candidate.transform.IsChildOf(
                                Root.transform))
                        {
                            continue;
                        }
                    }
                    else if (target != null &&
                             Vector3.Distance(
                                 candidate.transform.position,
                                 anchor.transform.position) >
                             FallbackRoomRadius)
                    {
                        continue;
                    }

                    Archers.Add(candidate);
                }

                Archers.Sort(
                    (left, right) =>
                        left.GetInstanceID().CompareTo(
                            right.GetInstanceID()));
            }

            internal void Remove(ShootLease lease)
            {
                Pending.Remove(lease);
                Active.Remove(lease);
            }

            internal void Reset()
            {
                Pending.Clear();
                Active.Clear();
                Archers.Clear();
                CachedTarget = null;
                NextArcherRefreshTime = 0f;
                NextRetreatCoverTime = 0f;
            }
        }

        private sealed class LeaseHolder
        {
            internal ShootLease Current;
            internal float CoverCooldownUntil;
            internal float NextMissingTokenLogTime;
        }

        private sealed class FormationState
        {
            internal float NextLogTime;
        }

        private sealed class ShotPacingState
        {
            internal bool Captured;
            internal float OriginalGlobalShotDelay;
        }

        [HarmonyPatch(typeof(EnemyArcher), "CloseCombatAttack")]
        private static class CloseCombatRetreatPatch
        {
            private static bool Prefix(
                EnemyArcher __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled ||
                    !TryStartRetreatWithCover(__instance))
                {
                    return true;
                }

                // CloseCombatAttack is an iterator method. Returning false
                // without assigning __result makes ChasePlayer receive null
                // and throw from StartCoroutine.
                __result = EmptyCoroutine();
                return false;
            }

            private static IEnumerator EmptyCoroutine()
            {
                yield break;
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), "FindPath")]
        private static class FormationPathPatch
        {
            private static void Prefix(
                EnemyArcher __instance,
                ref Vector3 PointToCheck)
            {
                if (!EnableFormationSpread || !IsEnabled)
                {
                    return;
                }

                Vector3 formation;
                if (TryGetFormationPoint(
                        __instance,
                        PointToCheck,
                        out formation))
                {
                    PointToCheck = formation;
                }
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), nameof(EnemyArcher.OnDisable))]
        private static class ReleaseOnDisablePatch
        {
            private static void Postfix(EnemyArcher __instance)
            {
                var holder = LeaseHolders.GetOrCreateValue(__instance);
                if (holder.Current == null)
                {
                    return;
                }

                if (holder.Current.Cover)
                {
                    ReleaseShootLease(holder.Current);
                }
                else
                {
                    CancelShootLease(holder.Current);
                }
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), "InternalStopAllCoroutines")]
        private static class ReleaseOnCoroutinesStoppedPatch
        {
            private static void Postfix(EnemyArcher __instance)
            {
                var holder = LeaseHolders.GetOrCreateValue(__instance);
                if (holder.Current == null)
                {
                    return;
                }

                if (holder.Current.Cover)
                {
                    ReleaseShootLease(holder.Current);
                }
                else
                {
                    CancelShootLease(holder.Current);
                }
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), "ShootSingleArrow")]
        private static class ShootSingleArrowTokenGuardPatch
        {
            private static bool Prefix(EnemyArcher __instance)
            {
                if (!IsEnabled || __instance == null)
                {
                    return true;
                }

                var holder = LeaseHolders.GetOrCreateValue(__instance);
                var lease = holder.Current;
                if (lease != null &&
                    lease.Granted &&
                    !lease.Released &&
                    !lease.Cancelled)
                {
                    return true;
                }

                if (Time.unscaledTime >= holder.NextMissingTokenLogTime)
                {
                    holder.NextMissingTokenLogTime =
                        Time.unscaledTime + 2f;
                    Debug.LogWarning(
                        "[3B33.3] Blocked Archer arrow without token: " +
                        $"archer={__instance.name}, " +
                        $"state={__instance.state?.CURRENT_STATE}, " +
                        $"active={GetRoomState(__instance).Active.Count}/" +
                        $"{MaximumConcurrentShots}.");
                }

                return false;
            }
        }
    }
}
