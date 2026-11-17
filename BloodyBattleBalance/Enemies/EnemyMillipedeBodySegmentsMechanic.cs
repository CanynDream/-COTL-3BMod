using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine.Unity;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyMillipedeBodySegmentsMechanic
    {
        private const string TargetName =
            "Enemy Forest Millipede";
        private const string PoisonPrefabAddress =
            "Assets/Prefabs/Enemies/Misc/Trap Poison.prefab";
        private const int OriginalTailCount = 8;
        private const float RegrowthSeconds = 5f;

        private sealed class TailNode
        {
            internal GameObject GameObject;
            internal Transform Transform;
            internal FollowAsTail Follow;
            internal Health[] HealthParts;
            internal SkeletonAnimation[] Spines;
            internal SimpleSpineFlash[] Flashes;
            internal ColliderEvents[] ColliderEvents;
            internal Renderer[] Renderers;
            internal bool[] RendererEnabled;
            internal Collider2D[] Colliders;
            internal bool[] ColliderEnabled;
            internal bool Hidden;
        }

        private sealed class TailPoisonZone
        {
            internal Transform Root;
            internal Vector3 Position;
            internal bool Spawned;
            internal TrapPoison Poison;
        }

        private sealed class BodyState
        {
            internal bool Ready;
            internal bool Dying;
            internal bool AllowInternalDeath;
            internal int VisibleTailCount;
            internal Health HeadHealth;
            internal SkeletonAnimation HeadSpine;
            internal SimpleSpineFlash HeadFlash;
            internal float NextAttackGateTraceAt;
            internal int LastAttackGateTailCount = -1;
            internal bool LastAttackGateResult;
            internal bool RegrowthPending;
            internal float NextRegrowthAt;
            internal readonly List<TailNode> Tails =
                new List<TailNode>(OriginalTailCount);
            internal readonly List<TailPoisonZone> PoisonZones =
                new List<TailPoisonZone>(OriginalTailCount);
        }

        private sealed class AttackDedupeState
        {
            internal float AttackTime = float.NaN;
            internal readonly HashSet<EnemyMillipedeSpiker> Targets =
                new HashSet<EnemyMillipedeSpiker>();
        }

        private static readonly ConditionalWeakTable<
            EnemyMillipedeSpiker,
            BodyState> States =
                new ConditionalWeakTable<
                    EnemyMillipedeSpiker,
                    BodyState>();

        private static readonly ConditionalWeakTable<
            PlayerFarming,
            AttackDedupeState> AttackStates =
                new ConditionalWeakTable<
                    PlayerFarming,
                    AttackDedupeState>();

        private static readonly ConditionalWeakTable<
            FollowAsTail,
            TailNode> TailNodes =
                new ConditionalWeakTable<
                    FollowAsTail,
                    TailNode>();

        private static readonly HashSet<EnemyMillipedeSpiker> Tracked =
            new HashSet<EnemyMillipedeSpiker>();

        private static readonly HashSet<TrapPoison> ManagedPoison =
            new HashSet<TrapPoison>();

        private static readonly FieldInfo BodyPartsField =
            AccessTools.Field(
                typeof(EnemyMillipede),
                "bodyParts");

        private static readonly FieldInfo SpinesField =
            AccessTools.Field(
                typeof(EnemyMillipede),
                "spines");

        private static readonly FieldInfo FlashesField =
            AccessTools.Field(
                typeof(EnemyMillipede),
                "flashes");

        private static readonly FieldInfo ColliderEventsField =
            AccessTools.Field(
                typeof(EnemyMillipede),
                "colliderEvents");

        private static readonly FieldInfo AttackDistanceField =
            AccessTools.Field(
                typeof(EnemyMillipedeSpiker),
                "attackDistance");

        private static readonly FieldInfo AttackingField =
            AccessTools.Field(
                typeof(EnemyMillipedeSpiker),
                "attacking");

        private static bool initialized;
        private static bool poisonLoading;
        private static GameObject poisonPrefab;
        private static AsyncOperationHandle<GameObject> poisonHandle;

        private static bool IsEnabled =>
            initialized &&
            Plugin.EnablePausedEnemyPrototypes &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            EnsurePoisonPrefab();
            Plugin.DebugLog(
                "[3B60.2] Sequence 100 body health armed: " +
                "light=-1 tail, heavy=-2 tails, " +
                "persistent native poison.");
            Trace(
                "module initialized: light=1, heavy=2, " +
                "poison=Trap Poison.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled ||
                !Plugin.EnablePausedEnemyPrototypes)
            {
                RestoreAll(
                    !enabled
                        ? "difficulty disabled"
                        : "paused prototype disabled");
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            RestoreAll("plugin shutdown");
            Tracked.Clear();

            if (poisonHandle.IsValid())
            {
                Addressables.Release(poisonHandle);
            }
            poisonHandle = default(AsyncOperationHandle<GameObject>);
            poisonPrefab = null;
            poisonLoading = false;
        }

        private static BodyState GetState(
            EnemyMillipedeSpiker enemy)
        {
            var state = States.GetOrCreateValue(enemy);
            Tracked.Add(enemy);
            return state;
        }

        private static bool TryGetState(
            EnemyMillipedeSpiker enemy,
            out BodyState state)
        {
            if (enemy == null)
            {
                state = null;
                return false;
            }
            return States.TryGetValue(enemy, out state);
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

        private static bool IsTarget(
            EnemyMillipedeSpiker enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void InitializeBody(
            EnemyMillipedeSpiker enemy)
        {
            if (!IsTarget(enemy) ||
                enemy.Spine == null)
            {
                return;
            }

            var state = GetState(enemy);
            state.Ready = false;
            state.Dying = false;
            state.AllowInternalDeath = false;
            state.RegrowthPending = false;
            state.NextRegrowthAt = 0f;
            state.Tails.Clear();
            state.HeadHealth = enemy.health;
            state.HeadSpine = enemy.Spine;
            state.HeadFlash =
                enemy.Spine.GetComponent<SimpleSpineFlash>() ??
                enemy.Spine.GetComponentInChildren<
                    SimpleSpineFlash>(true);

            var remaining = new List<FollowAsTail>(
                enemy.GetComponentsInChildren<FollowAsTail>(true));
            var current = enemy.Spine.transform;
            while (remaining.Count > 0)
            {
                FollowAsTail next = null;
                for (var index = 0;
                     index < remaining.Count;
                     index++)
                {
                    var candidate = remaining[index];
                    if (candidate != null &&
                        candidate.FollowObject == current)
                    {
                        next = candidate;
                        remaining.RemoveAt(index);
                        break;
                    }
                }

                if (next == null)
                {
                    break;
                }

                state.Tails.Add(new TailNode
                {
                    GameObject = next.gameObject,
                    Transform = next.transform,
                    Follow = next,
                    HealthParts =
                        next.GetComponentsInChildren<Health>(true),
                    Spines =
                        next.GetComponentsInChildren<
                            SkeletonAnimation>(true),
                    Flashes =
                        next.GetComponentsInChildren<
                            SimpleSpineFlash>(true),
                    ColliderEvents =
                        next.GetComponentsInChildren<
                            ColliderEvents>(true),
                    Renderers =
                        next.GetComponentsInChildren<
                            Renderer>(true),
                    Colliders =
                        next.GetComponentsInChildren<
                            Collider2D>(true)
                });
                var tail = state.Tails[state.Tails.Count - 1];
                tail.RendererEnabled =
                    new bool[tail.Renderers.Length];
                for (var rendererIndex = 0;
                     rendererIndex < tail.Renderers.Length;
                     rendererIndex++)
                {
                    tail.RendererEnabled[rendererIndex] =
                        tail.Renderers[rendererIndex] != null &&
                        tail.Renderers[rendererIndex].enabled;
                }
                tail.ColliderEnabled =
                    new bool[tail.Colliders.Length];
                for (var colliderIndex = 0;
                     colliderIndex < tail.Colliders.Length;
                     colliderIndex++)
                {
                    tail.ColliderEnabled[colliderIndex] =
                        tail.Colliders[colliderIndex] != null &&
                        tail.Colliders[colliderIndex].enabled;
                }
                TailNodes.Remove(next);
                TailNodes.Add(next, tail);
                current = next.transform;
            }

            if (state.Tails.Count != OriginalTailCount)
            {
                Debug.LogError(
                    "[3B60.2] Sequence 100 tail chain was not " +
                    $"complete: found={state.Tails.Count}, " +
                    $"expected={OriginalTailCount}.");
                Trace(
                    "initialization failed: " +
                    $"tails={state.Tails.Count}/{OriginalTailCount}.");
                return;
            }

            state.VisibleTailCount = OriginalTailCount;
            state.Ready = true;
            RebuildNativeCaches(enemy, state);
            EnsurePoisonPrefab();
            Trace(
                "body initialized: " +
                $"object={enemy.GetInstanceID()}, " +
                $"tails={state.VisibleTailCount}.");
        }

        private static void RebuildNativeCaches(
            EnemyMillipedeSpiker enemy,
            BodyState state)
        {
            if (enemy == null ||
                state == null ||
                BodyPartsField == null ||
                SpinesField == null ||
                FlashesField == null ||
                ColliderEventsField == null)
            {
                return;
            }

            var bodyParts = new List<Health>(
                state.VisibleTailCount + 1);
            var spines = new List<SkeletonAnimation>(
                state.VisibleTailCount + 1);
            var flashes = new List<SimpleSpineFlash>(
                state.VisibleTailCount + 1);
            var colliderEvents = new List<ColliderEvents>();

            AddIfPresent(bodyParts, state.HeadHealth);
            AddIfPresent(spines, state.HeadSpine);
            AddIfPresent(flashes, state.HeadFlash);

            for (var tailIndex = 0;
                 tailIndex < state.Tails.Count;
                 tailIndex++)
            {
                var tail = state.Tails[tailIndex];
                if (tail == null)
                {
                    continue;
                }

                AddAllPresent(bodyParts, tail.HealthParts);
                AddAllPresent(spines, tail.Spines);
                AddAllPresent(flashes, tail.Flashes);
                AddAllPresent(
                    colliderEvents,
                    tail.ColliderEvents);
            }

            BodyPartsField.SetValue(
                enemy,
                bodyParts.ToArray());
            SpinesField.SetValue(enemy, spines);
            FlashesField.SetValue(enemy, flashes);
            ColliderEventsField.SetValue(
                enemy,
                colliderEvents.ToArray());

            Trace(
                "native cache rebuilt: " +
                $"object={enemy.GetInstanceID()}, " +
                $"visibleTails={state.VisibleTailCount}, " +
                $"bodyParts={bodyParts.Count}, " +
                $"spines={spines.Count}, " +
                $"colliderEvents={colliderEvents.Count}.");
        }

        private static void AddIfPresent<T>(
            List<T> destination,
            T value)
            where T : UnityEngine.Object
        {
            if (value != null)
            {
                destination.Add(value);
            }
        }

        private static void AddAllPresent<T>(
            List<T> destination,
            T[] source)
            where T : UnityEngine.Object
        {
            if (source == null)
            {
                return;
            }

            for (var index = 0;
                 index < source.Length;
                 index++)
            {
                AddIfPresent(destination, source[index]);
            }
        }

        private static void HideTailPresentation(
            TailNode tail)
        {
            if (tail == null)
            {
                return;
            }

            tail.Hidden = true;
            ForceHiddenPresentation(tail);
        }

        private static void ForceHiddenPresentation(
            TailNode tail)
        {
            for (var index = 0;
                 index < tail.Renderers.Length;
                 index++)
            {
                if (tail.Renderers[index] != null)
                {
                    tail.Renderers[index].enabled = false;
                }
            }
            for (var index = 0;
                 index < tail.Colliders.Length;
                 index++)
            {
                if (tail.Colliders[index] != null)
                {
                    tail.Colliders[index].enabled = false;
                }
            }
        }

        private static void RestoreTailPresentation(
            TailNode tail)
        {
            if (tail == null)
            {
                return;
            }

            tail.Hidden = false;
            for (var index = 0;
                 index < tail.Renderers.Length;
                 index++)
            {
                if (tail.Renderers[index] != null)
                {
                    tail.Renderers[index].enabled =
                        tail.RendererEnabled[index];
                }
            }
            for (var index = 0;
                 index < tail.Colliders.Length;
                 index++)
            {
                if (tail.Colliders[index] != null)
                {
                    tail.Colliders[index].enabled =
                        tail.ColliderEnabled[index];
                }
            }
        }

        private static void TraceAttackGate(
            EnemyMillipedeSpiker enemy,
            bool canAttack)
        {
            if (!Plugin.EnableRuntimeTraces ||
                !IsTarget(enemy))
            {
                return;
            }

            BodyState state;
            if (!TryGetState(enemy, out state))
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
                return;
            }

            var spines =
                SpinesField != null
                    ? SpinesField.GetValue(enemy)
                        as List<SkeletonAnimation>
                    : null;
            if (spines == null || spines.Count == 0)
            {
                return;
            }

            var center = Vector3.zero;
            var validSpines = 0;
            for (var index = 0;
                 index < spines.Count;
                 index++)
            {
                if (spines[index] == null)
                {
                    continue;
                }

                center += spines[index].transform.position;
                validSpines++;
            }
            if (validSpines == 0)
            {
                return;
            }
            center /= validSpines;

            var distance = Vector3.Distance(
                center,
                target.transform.position);
            var nearestVisibleDistance =
                GetNearestVisibleBodyDistance(
                    state,
                    target.transform.position);
            var attackDistance =
                AttackDistanceField != null
                    ? (float)AttackDistanceField.GetValue(enemy)
                    : -1f;
            var compacted =
                state.VisibleTailCount <
                state.Tails.Count;
            var now = Time.unscaledTime;
            var stateChanged =
                canAttack != state.LastAttackGateResult ||
                state.VisibleTailCount !=
                    state.LastAttackGateTailCount;
            if (!stateChanged &&
                now < state.NextAttackGateTraceAt)
            {
                return;
            }

            state.LastAttackGateResult = canAttack;
            state.LastAttackGateTailCount =
                state.VisibleTailCount;
            state.NextAttackGateTraceAt = now + 0.5f;
            Trace(
                "[DEBUG-3b602] attack gate: " +
                $"object={enemy.GetInstanceID()}, " +
                $"visibleTails={state.VisibleTailCount}, " +
                $"canAttack={canAttack}, " +
                $"mode=" +
                $"{(compacted ? "nearest-visible" : "native-center")}, " +
                $"centerDistance={distance:F3}, " +
                $"nearestVisibleDistance=" +
                $"{nearestVisibleDistance:F3}, " +
                $"attackDistance={attackDistance:F3}, " +
                $"center={center}, " +
                $"target={target.transform.position}, " +
                $"tracking=" +
                $"{EnemyMillipedeTrackingMechanic.IsTracking(enemy)}.");
        }

        private static float GetNearestVisibleBodyDistance(
            BodyState state,
            Vector3 targetPosition)
        {
            if (state == null)
            {
                return float.PositiveInfinity;
            }

            var nearest = float.PositiveInfinity;
            if (state.HeadSpine != null)
            {
                nearest = Vector3.Distance(
                    state.HeadSpine.transform.position,
                    targetPosition);
            }

            for (var index = 0;
                 index < state.VisibleTailCount;
                 index++)
            {
                var tail = state.Tails[index];
                if (tail == null ||
                    tail.Transform == null)
                {
                    continue;
                }

                nearest = Mathf.Min(
                    nearest,
                    Vector3.Distance(
                        tail.Transform.position,
                        targetPosition));
            }
            return nearest;
        }

        private static void TraceNativeAttackState(
            EnemyMillipedeSpiker enemy,
            string stage)
        {
            if (!Plugin.EnableRuntimeTraces ||
                !IsTarget(enemy))
            {
                return;
            }

            BodyState state;
            TryGetState(enemy, out state);
            var hiddenTails = 0;
            if (state != null)
            {
                for (var index = 0;
                     index < state.Tails.Count;
                     index++)
                {
                    if (state.Tails[index] != null &&
                        state.Tails[index].Hidden)
                    {
                        hiddenTails++;
                    }
                }
            }

            var bodyParts =
                BodyPartsField != null
                    ? BodyPartsField.GetValue(enemy)
                        as Health[]
                    : null;
            var spines =
                SpinesField != null
                    ? SpinesField.GetValue(enemy)
                        as List<SkeletonAnimation>
                    : null;
            var colliders =
                ColliderEventsField != null
                    ? ColliderEventsField.GetValue(enemy)
                        as ColliderEvents[]
                    : null;

            var activeSpines = 0;
            var activeSpikeAttachments = 0;
            var spineDetails = string.Empty;
            if (spines != null)
            {
                for (var index = 0;
                     index < spines.Count;
                     index++)
                {
                    var spine = spines[index];
                    if (spine == null)
                    {
                        spineDetails +=
                            $";s{index}=<null>";
                        continue;
                    }

                    if (spine.gameObject.activeInHierarchy)
                    {
                        activeSpines++;
                    }

                    var attachmentName = "<unreadable>";
                    try
                    {
                        var slot = spine.Skeleton != null
                            ? spine.Skeleton.FindSlot(
                                "Millipede_Spike")
                            : null;
                        attachmentName = slot == null
                            ? "<slot-missing>"
                            : slot.Attachment == null
                                ? "<none>"
                                : slot.Attachment.Name;
                        if (slot != null &&
                            slot.Attachment != null)
                        {
                            activeSpikeAttachments++;
                        }
                    }
                    catch
                    {
                    }

                    spineDetails +=
                        $";s{index}=" +
                        $"active:{spine.gameObject.activeInHierarchy}," +
                        $"spike:{attachmentName}";
                }
            }

            var activeColliderObjects = 0;
            var activeCollider2Ds = 0;
            var colliderDetails = string.Empty;
            if (colliders != null)
            {
                for (var index = 0;
                     index < colliders.Length;
                     index++)
                {
                    var colliderEvents = colliders[index];
                    if (colliderEvents == null)
                    {
                        colliderDetails +=
                            $";c{index}=<null>";
                        continue;
                    }

                    var activeInHierarchy =
                        colliderEvents.gameObject
                            .activeInHierarchy;
                    if (activeInHierarchy)
                    {
                        activeColliderObjects++;
                    }

                    var childColliders =
                        colliderEvents
                            .GetComponentsInChildren<
                                Collider2D>(true);
                    var activeChildren = 0;
                    for (var childIndex = 0;
                         childIndex < childColliders.Length;
                         childIndex++)
                    {
                        var child =
                            childColliders[childIndex];
                        if (child != null &&
                            child.enabled &&
                            child.gameObject
                                .activeInHierarchy)
                        {
                            activeChildren++;
                        }
                    }
                    activeCollider2Ds += activeChildren;

                    colliderDetails +=
                        $";c{index}=" +
                        $"{colliderEvents.name}," +
                        $"active:{activeInHierarchy}," +
                        $"collider2D:{activeChildren}/" +
                        $"{childColliders.Length}";
                }
            }

            Trace(
                $"[DEBUG-3b602] {stage}: " +
                $"object={enemy.GetInstanceID()}, " +
                $"visibleTails=" +
                $"{(state != null ? state.VisibleTailCount : -1)}, " +
                $"hiddenTails={hiddenTails}, " +
                $"bodyParts={(bodyParts != null ? bodyParts.Length : -1)}, " +
                $"spines={(spines != null ? spines.Count : -1)}, " +
                $"activeSpines={activeSpines}, " +
                $"spikeAttachments={activeSpikeAttachments}, " +
                $"activeColliderObjects={activeColliderObjects}, " +
                $"activeCollider2Ds={activeCollider2Ds}" +
                $"{spineDetails}{colliderDetails}.");
        }

        private static void RemoveTails(
            EnemyMillipedeSpiker enemy,
            BodyState state,
            int amount,
            string source)
        {
            if (!state.Ready ||
                state.Dying ||
                amount <= 0)
            {
                return;
            }

            var remainingToRemove =
                Mathf.Min(amount, state.VisibleTailCount);
            var removedPositions = new List<Vector3>(
                remainingToRemove);
            for (var index = 0;
                 index < remainingToRemove;
                 index++)
            {
                var tailIndex =
                    state.VisibleTailCount - 1 - index;
                var tail = state.Tails[tailIndex];
                if (tail == null ||
                    tail.GameObject == null)
                {
                    continue;
                }

                removedPositions.Add(tail.Transform.position);
                HideTailPresentation(tail);
            }

            state.VisibleTailCount -=
                removedPositions.Count;
            RebuildNativeCaches(enemy, state);
            state.RegrowthPending =
                state.VisibleTailCount > 0 &&
                state.VisibleTailCount <
                    state.Tails.Count;
            state.NextRegrowthAt = state.RegrowthPending
                ? Time.time + RegrowthSeconds
                : 0f;

            for (var index = 0;
                 index < removedPositions.Count;
                 index++)
            {
                SpawnPoisonZone(
                    enemy,
                    state,
                    removedPositions[index]);
            }

            Trace(
                "[DEBUG-3b602] tails removed: " +
                $"object={enemy.GetInstanceID()}, " +
                $"source={source}, " +
                $"count={removedPositions.Count}, " +
                $"remaining={state.VisibleTailCount}.");
            if (state.RegrowthPending)
            {
                Trace(
                    "tail regrowth timer: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"visibleTails={state.VisibleTailCount}, " +
                    $"next={state.NextRegrowthAt:F3}.");
            }

            EnemyMillipedeTrackingMechanic
                .NotifyPlayerWeaponHit(
                    enemy,
                    "player weapon removed tails");

        }

        private static void MaintainRegrowth(
            EnemyMillipedeSpiker enemy,
            BodyState state)
        {
            if (enemy == null ||
                state == null ||
                !state.Ready ||
                state.Dying ||
                !IsEnabled ||
                !GameManager.RoomActive)
            {
                return;
            }

            if (state.VisibleTailCount >=
                state.Tails.Count)
            {
                state.RegrowthPending = false;
                return;
            }
            if (!state.RegrowthPending ||
                Time.time < state.NextRegrowthAt)
            {
                return;
            }

            var tail =
                state.Tails[state.VisibleTailCount];
            if (tail == null ||
                tail.GameObject == null)
            {
                state.RegrowthPending = false;
                return;
            }

            RestoreTailPresentation(tail);
            state.VisibleTailCount++;
            RebuildNativeCaches(enemy, state);
            state.RegrowthPending =
                state.VisibleTailCount <
                state.Tails.Count;
            state.NextRegrowthAt =
                state.RegrowthPending
                    ? Time.time + RegrowthSeconds
                    : 0f;
            Trace(
                "tail regrown: " +
                $"object={enemy.GetInstanceID()}, " +
                $"visibleTails={state.VisibleTailCount}, " +
                $"next=" +
                $"{(state.RegrowthPending ? state.NextRegrowthAt : 0f):F3}.");
        }

        private static void BeginHeadDeath(
            EnemyMillipedeSpiker enemy,
            BodyState state,
            GameObject attacker,
            Vector3 attackLocation,
            Health.AttackTypes attackType)
        {
            if (enemy == null ||
                enemy.health == null ||
                state == null ||
                state.Dying)
            {
                return;
            }

            state.AllowInternalDeath = true;
            try
            {
                enemy.health.DealDamage(
                    enemy.health.CurrentHP,
                    attacker != null
                        ? attacker
                        : enemy.gameObject,
                    attackLocation,
                    false,
                    attackType,
                    true,
                    Health.AttackFlags.ForceKill);
            }
            finally
            {
                state.AllowInternalDeath = false;
            }
        }

        private static bool IsDuplicateAttack(
            PlayerFarming player,
            PlayerWeapon weapon,
            EnemyMillipedeSpiker enemy)
        {
            if (player == null || enemy == null)
            {
                return true;
            }

            var attackTime = weapon != null
                ? weapon.TimeOfAttack
                : Time.unscaledTime;
            var state =
                AttackStates.GetOrCreateValue(player);
            if (!Mathf.Approximately(
                    state.AttackTime,
                    attackTime))
            {
                state.AttackTime = attackTime;
                state.Targets.Clear();
            }
            return !state.Targets.Add(enemy);
        }

        private static PlayerFarming FindDirectPlayerAttacker(
            GameObject attacker,
            out bool thrownWeapon)
        {
            thrownWeapon = false;
            if (attacker == null)
            {
                return null;
            }

            var player =
                attacker.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player =
                    attacker.GetComponentInParent<PlayerFarming>();
            }
            if (player != null)
            {
                return player;
            }

            var thrownAxe =
                attacker.GetComponentInParent<ThrownAxe>();
            if (thrownAxe != null)
            {
                thrownWeapon = true;
                return thrownAxe.playerFarming;
            }

            var thrownDagger =
                attacker.GetComponentInParent<ThrownDagger>();
            if (thrownDagger != null)
            {
                var owner = thrownDagger.GetOwner();
                if (owner != null)
                {
                    player =
                        owner.GetComponent<PlayerFarming>();
                    if (player == null)
                    {
                        player =
                            owner.GetComponentInParent<
                                PlayerFarming>();
                    }
                }
                thrownWeapon = player != null;
                return player;
            }

            return null;
        }

        private static bool TryReadPlayerWeaponHit(
            GameObject attacker,
            Health.AttackTypes attackType,
            out PlayerFarming player,
            out PlayerWeapon weapon,
            out bool heavy)
        {
            player = FindDirectPlayerAttacker(
                attacker,
                out var thrownWeapon);
            weapon = player != null
                ? player.playerWeapon
                : null;
            heavy =
                attackType == Health.AttackTypes.Heavy ||
                thrownWeapon ||
                weapon != null &&
                weapon.DoingHeavyAttack;

            if (player == null ||
                weapon == null)
            {
                return false;
            }
            if (heavy)
            {
                return true;
            }

            switch (attackType)
            {
                case Health.AttackTypes.Melee:
                case Health.AttackTypes.Bullet:
                case Health.AttackTypes.NoKnockBack:
                    return true;
                default:
                    return false;
            }
        }

        private static void EnsurePoisonPrefab()
        {
            if (poisonPrefab != null || poisonLoading)
            {
                return;
            }

            poisonLoading = true;
            poisonHandle =
                Addressables.LoadAssetAsync<GameObject>(
                    PoisonPrefabAddress);
            poisonHandle.Completed +=
                handle =>
                {
                    poisonLoading = false;
                    if (handle.Status ==
                        AsyncOperationStatus.Succeeded)
                    {
                        poisonPrefab = handle.Result;
                        Trace(
                            "poison prefab loaded: " +
                            PoisonPrefabAddress);
                    }
                    else
                    {
                        Debug.LogError(
                            "[3B60.2] Could not load native " +
                            $"poison prefab: {PoisonPrefabAddress}.");
                        Trace(
                            "poison prefab load failed: " +
                            handle.Status);
                    }
                };
        }

        private static void SpawnPoisonZone(
            EnemyMillipedeSpiker enemy,
            BodyState state,
            Vector3 position)
        {
            if (enemy == null ||
                state == null ||
                enemy.transform.parent == null)
            {
                return;
            }

            var root = new GameObject(
                $"3B60.2 Tail Poison {state.PoisonZones.Count + 1}");
            root.transform.SetParent(enemy.transform.parent, false);
            root.transform.position = position;

            var zone = new TailPoisonZone
            {
                Root = root.transform,
                Position = position
            };
            state.PoisonZones.Add(zone);
            MaintainPoisonZone(zone);
        }

        private static void MaintainPoisonZones(
            BodyState state)
        {
            if (state == null)
            {
                return;
            }

            EnsurePoisonPrefab();
            for (var index = 0;
                 index < state.PoisonZones.Count;
                 index++)
            {
                var zone = state.PoisonZones[index];
                if (zone != null && !zone.Spawned)
                {
                    MaintainPoisonZone(zone);
                }
            }
        }

        private static void MaintainPoisonZone(
            TailPoisonZone zone)
        {
            if (zone == null ||
                zone.Spawned ||
                poisonPrefab == null ||
                zone.Root == null)
            {
                return;
            }

            var instance = UnityEngine.Object.Instantiate(
                poisonPrefab,
                zone.Position,
                Quaternion.identity,
                zone.Root);
            var poison = instance.GetComponent<TrapPoison>();
            if (poison == null)
            {
                UnityEngine.Object.Destroy(instance);
                Debug.LogError(
                    "[3B60.2] Native Trap Poison prefab had no " +
                    "TrapPoison component.");
                return;
            }

            poison.team = Health.Team.Team2;
            poison.lifetime = float.MaxValue;
            ManagedPoison.Add(poison);
            zone.Poison = poison;
            zone.Spawned = true;
            Trace(
                "[DEBUG-3b602] poison spawned: " +
                $"position={zone.Position}, " +
                $"managed={ManagedPoison.Count}.");
        }

        private static void ClearPoisonZones(
            BodyState state)
        {
            if (state == null)
            {
                return;
            }

            for (var index = 0;
                 index < state.PoisonZones.Count;
                 index++)
            {
                var zone = state.PoisonZones[index];
                if (zone == null)
                {
                    continue;
                }

                if (zone.Poison != null)
                {
                    ManagedPoison.Remove(zone.Poison);
                    UnityEngine.Object.Destroy(
                        zone.Poison.gameObject);
                }
                if (zone.Root != null)
                {
                    UnityEngine.Object.Destroy(
                        zone.Root.gameObject);
                }
            }
            state.PoisonZones.Clear();
        }

        private static void ResetBody(
            EnemyMillipedeSpiker enemy,
            BodyState state,
            string reason)
        {
            if (enemy == null ||
                state == null)
            {
                return;
            }

            ClearPoisonZones(state);
            for (var index = 0;
                 index < state.Tails.Count;
                 index++)
            {
                RestoreTailPresentation(
                    state.Tails[index]);
            }

            state.VisibleTailCount = state.Tails.Count;
            state.Dying = false;
            state.AllowInternalDeath = false;
            state.RegrowthPending = false;
            state.NextRegrowthAt = 0f;
            RebuildNativeCaches(enemy, state);
            Tracked.Remove(enemy);
            Trace(
                "body restored: " +
                $"object={enemy.GetInstanceID()}, " +
                $"reason={reason}.");
        }

        private static void RestoreAll(string reason)
        {
            var snapshot =
                new List<EnemyMillipedeSpiker>();
            foreach (var enemy in Tracked)
            {
                snapshot.Add(enemy);
            }

            for (var index = 0;
                 index < snapshot.Count;
                 index++)
            {
                var enemy = snapshot[index];
                if (enemy == null)
                {
                    continue;
                }

                BodyState state;
                if (States.TryGetValue(enemy, out state))
                {
                    ResetBody(enemy, state, reason);
                }
                States.Remove(enemy);
            }
            Tracked.Clear();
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
                        "3b60.2-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipede),
            nameof(EnemyMillipede.Awake))]
        private static class EnemyAwakePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipede __instance)
            {
                if (!IsEnabled ||
                    !IsTarget(
                        __instance as EnemyMillipedeSpiker))
                {
                    return;
                }

                InitializeBody(
                    __instance as EnemyMillipedeSpiker);
            }
        }

        [HarmonyPatch(
            typeof(FollowAsTail),
            "Update")]
        private static class FollowAsTailVisibilityPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                FollowAsTail __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                TailNode tail;
                if (TailNodes.TryGetValue(
                        __instance,
                        out tail) &&
                    tail.Hidden)
                {
                    ForceHiddenPresentation(tail);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipedeSpiker),
            "CanAttack")]
        private static class EnemyAttackRangePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyMillipedeSpiker __instance,
                ref bool __result)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return true;
                }

                BodyState state;
                if (!TryGetState(
                        __instance,
                        out state) ||
                    !state.Ready ||
                    state.VisibleTailCount >=
                        state.Tails.Count)
                {
                    return true;
                }

                var attacking =
                    AttackingField != null &&
                    (bool)AttackingField.GetValue(
                        __instance);
                var target =
                    __instance.GetClosestTarget(
                        false,
                        true,
                        true,
                        false);
                if (attacking || target == null)
                {
                    __result = false;
                    return false;
                }

                var attackDistance =
                    AttackDistanceField != null
                        ? (float)AttackDistanceField
                            .GetValue(__instance)
                        : -1f;
                var nearestDistance =
                    GetNearestVisibleBodyDistance(
                        state,
                        target.transform.position);
                __result =
                    attackDistance >= 0f &&
                    nearestDistance < attackDistance;
                TraceAttackGate(
                    __instance,
                    __result);
                return false;
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipedeSpiker __instance,
                bool __result)
            {
                if (IsEnabled &&
                    IsTarget(__instance))
                {
                    TraceAttackGate(
                        __instance,
                        __result);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipede),
            nameof(EnemyMillipede.EnableDamageColliders))]
        private static class EnemyEnableDamageCollidersPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipede __instance)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsEnabled || !IsTarget(enemy))
                {
                    return;
                }

                TraceNativeAttackState(
                    enemy,
                    "native spike attack");
            }
        }

        [HarmonyPatch(
            typeof(UnitObject),
            nameof(UnitObject.OnDisable))]
        private static class EnemyOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                UnitObject __instance)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsTarget(enemy))
                {
                    return;
                }

                BodyState state;
                if (TryGetState(enemy, out state))
                {
                    if (state.Dying)
                    {
                        ClearPoisonZones(state);
                    }
                    else
                    {
                        ResetBody(
                            enemy,
                            state,
                            "component disabled");
                    }
                }
                States.Remove(enemy);
                Tracked.Remove(enemy);
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipedeSpiker),
            nameof(EnemyMillipedeSpiker.Update))]
        private static class EnemyUpdatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipedeSpiker __instance)
            {
                BodyState state;
                if (TryGetState(__instance, out state) &&
                    state.Ready)
                {
                    MaintainRegrowth(
                        __instance,
                        state);
                    MaintainPoisonZones(state);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipede),
            nameof(EnemyMillipede.OnDie))]
        private static class EnemyOnDiePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyMillipede __instance)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsTarget(enemy))
                {
                    return;
                }

                BodyState state;
                if (TryGetState(enemy, out state))
                {
                    state.Dying = true;
                    ClearPoisonZones(state);
                    Trace(
                        "head died; poison cleared: " +
                        $"object={enemy.GetInstanceID()}.");
                }
            }
        }

        [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
        private static class BodyDamageImmunityPatch
        {
            [HarmonyPriority(Priority.First)]
            [HarmonyPrefix]
            private static bool Prefix(
                Health __instance,
                GameObject Attacker,
                Vector3 AttackLocation,
                Health.AttackTypes AttackType,
                Health.AttackFlags AttackFlags)
            {
                if (!IsEnabled ||
                    __instance == null)
                {
                    return true;
                }

                var enemy =
                    __instance.GetComponent<
                        EnemyMillipedeSpiker>() ??
                    __instance.GetComponentInParent<
                        EnemyMillipedeSpiker>();
                if (!IsTarget(enemy))
                {
                    return true;
                }

                BodyState state;
                if (!TryGetState(enemy, out state) ||
                    !state.Ready)
                {
                    return true;
                }
                if (state.Dying ||
                    state.AllowInternalDeath ||
                    AttackFlags.HasFlag(
                        Health.AttackFlags.ForceKill))
                {
                    return true;
                }

                PlayerFarming player;
                PlayerWeapon weapon;
                bool heavy;
                if (TryReadPlayerWeaponHit(
                        Attacker,
                        AttackType,
                        out player,
                        out weapon,
                        out heavy) &&
                    !IsDuplicateAttack(
                        player,
                        weapon,
                        enemy))
                {
                    RemoveTails(
                        enemy,
                        state,
                        heavy ? 2 : 1,
                        heavy
                            ? "heavy weapon"
                            : "normal weapon");
                    enemy.OnHit(
                        Attacker,
                        AttackLocation,
                        AttackType,
                        false);
                    if (state.VisibleTailCount <= 0 &&
                        !state.Dying)
                    {
                        BeginHeadDeath(
                            enemy,
                            state,
                            Attacker,
                            AttackLocation,
                            AttackType);
                    }
                }

                return false;
            }
        }

        [HarmonyPatch(typeof(TrapPoison), "DespawnPoison")]
        private static class PersistentPoisonPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                TrapPoison __instance)
            {
                return __instance == null ||
                    !ManagedPoison.Contains(__instance);
            }
        }
    }
}
