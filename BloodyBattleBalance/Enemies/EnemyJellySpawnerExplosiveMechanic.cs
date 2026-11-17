using BloodyBattleBalance.GameModes;
using DG.Tweening;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyJellySpawnerExplosiveMechanic
    {
        private const string TargetName =
            "Enemy Forest Jelly Spawner Explosive";
        private const string Sequence84Address =
            "b6be01f32253c5d4284c5156a9f47535";
        private const string Sequence85Address =
            "d86f2679e7cf24493a62d5a336cd92fc";
        private const string Sequence89Address =
            "baa8e68fc6e374399a374bd5e4499cec";

        private sealed class MarkerRequest
        {
            internal MarkerRequest(Vector3 position, string label)
            {
                Position = position;
                Label = label;
            }

            internal Vector3 Position { get; }
            internal string Label { get; }
        }

        private sealed class SpawnerState
        {
            internal Coroutine Extra84Routine;
            internal Coroutine MarkerRoutine;
            internal bool NativeSpawningObserved;
            internal bool TeleportActive;
            internal bool TeleportEndpointQueued;
            internal Vector3 TeleportStart;
            internal readonly List<MarkerRequest> PendingMarkers =
                new List<MarkerRequest>(2);
        }

        private static readonly Dictionary<
            int,
            AsyncOperationHandle<GameObject>> PrefabHandles =
                new Dictionary<int, AsyncOperationHandle<GameObject>>();

        private static readonly HashSet<int> FailedPrefabLoads =
            new HashSet<int>();

        private static readonly ConditionalWeakTable<
            EnemyBlueJellySpawner,
            SpawnerState> SpawnerStates =
                new ConditionalWeakTable<
                    EnemyBlueJellySpawner,
                    SpawnerState>();

        private static readonly List<EnemyBlueJellySpawner> ActiveSpawners =
            new List<EnemyBlueJellySpawner>(4);

        private static readonly AccessTools.FieldRef<
            EnemyChaser,
            Health> TargetObject =
                AccessTools.FieldRefAccess<EnemyChaser, Health>(
                    "targetObject");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            bool> Spawning =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, bool>(
                    "spawning");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            bool> Teleporting =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, bool>(
                    "teleporting");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            float> SpawnDuration =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, float>(
                    "spawnDuration");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            float> SpawnSpitOutForce =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, float>(
                    "spawnSpitOutForce");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            float> GrowSpeed =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, float>(
                    "growSpeed");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            Ease> GrowEase =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, Ease>(
                    "growEase");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            int> SpawnedAmount =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, int>(
                    "spawnedAmount");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            List<UnitObject>> SpawnedEnemies =
                AccessTools.FieldRefAccess<
                    EnemyBlueJellySpawner,
                    List<UnitObject>>(
                        "spawnedEnemies");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            bool> IsSpawnablesIncreasingDamageMultiplier =
                AccessTools.FieldRefAccess<EnemyBlueJellySpawner, bool>(
                    "isSpawnablesIncreasingDamageMultiplier");

        private static readonly AccessTools.FieldRef<
            EnemyBlueJellySpawner,
            AssetReferenceGameObject[]> SpawnableEnemies =
                AccessTools.FieldRefAccess<
                    EnemyBlueJellySpawner,
                    AssetReferenceGameObject[]>(
                        "spawnableEnemies");

        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            EnsurePrefabsLoading();
            Plugin.DebugLog(
                "[3B55.0] Sequence 87 strengthening armed: " +
                "extraSummon=84, teleportMarks=89.");
            Trace(
                "module initialized: extraSummon=84, " +
                "teleportMarks=89.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                CancelAllPending("difficulty disabled");
                return;
            }

            EnsurePrefabsLoading();
        }

        internal static void Shutdown()
        {
            initialized = false;
            CancelAllPending("plugin shutdown");
            ActiveSpawners.Clear();

            foreach (var handle in PrefabHandles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            PrefabHandles.Clear();
            FailedPrefabLoads.Clear();
        }

        private static SpawnerState GetState(
            EnemyBlueJellySpawner spawner)
        {
            return SpawnerStates.GetOrCreateValue(spawner);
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
                        "3b55.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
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
            EnemyBlueJellySpawner spawner)
        {
            if (spawner == null || spawner.gameObject == null)
            {
                return false;
            }

            if (string.Equals(
                    NormalizeTargetName(spawner.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal))
            {
                return true;
            }

            var spawnableEnemies = SpawnableEnemies(spawner);
            return spawnableEnemies != null &&
                spawnableEnemies.Length == 1 &&
                spawnableEnemies[0] != null &&
                string.Equals(
                    spawnableEnemies[0].AssetGUID,
                    Sequence85Address,
                    StringComparison.Ordinal);
        }

        private static void EnsurePrefabsLoading()
        {
            if (!initialized)
            {
                return;
            }

            LoadPrefab(84, Sequence84Address);
            LoadPrefab(89, Sequence89Address);
        }

        private static void LoadPrefab(int sequence, string address)
        {
            if (PrefabHandles.ContainsKey(sequence) ||
                FailedPrefabLoads.Contains(sequence))
            {
                return;
            }

            var handle =
                Addressables.LoadAssetAsync<GameObject>(address);
            PrefabHandles[sequence] = handle;
            handle.Completed += operation =>
                OnPrefabLoaded(sequence, address, operation);
        }

        private static void OnPrefabLoaded(
            int sequence,
            string address,
            AsyncOperationHandle<GameObject> handle)
        {
            if (!initialized)
            {
                return;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                FailedPrefabLoads.Add(sequence);
                PrefabHandles.Remove(sequence);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }

                Debug.LogError(
                    "[3B55.0] Could not load sequence " +
                    $"{sequence} for sequence 87: {address}.");
                Trace(
                    $"prefab load failed: sequence={sequence}, " +
                    $"address={address}.");
                return;
            }

            Plugin.DebugLog(
                "[3B55.0] Sequence 87 prefab loaded: " +
                $"sequence={sequence}, address={address}.");
            Trace(
                $"prefab loaded: sequence={sequence}, " +
                $"address={address}.");
        }

        private static bool TryGetPrefab(
            int sequence,
            out GameObject prefab)
        {
            AsyncOperationHandle<GameObject> handle;
            if (PrefabHandles.TryGetValue(sequence, out handle) &&
                handle.Status == AsyncOperationStatus.Succeeded &&
                handle.Result != null)
            {
                prefab = handle.Result;
                return true;
            }

            prefab = null;
            return false;
        }

        private static void ResetSpawner(
            EnemyBlueJellySpawner spawner)
        {
            var state = GetState(spawner);
            CancelPending(spawner, state, "spawner enabled");
            state.NativeSpawningObserved = false;
            state.TeleportActive = false;
            state.TeleportEndpointQueued = false;
        }

        private static void BeginExtra84(
            EnemyBlueJellySpawner spawner,
            SpawnerState state)
        {
            if (state.Extra84Routine != null)
            {
                return;
            }

            EnsurePrefabsLoading();
            state.Extra84Routine =
                spawner.StartCoroutine(
                    SpawnExtra84IE(spawner, state));
        }

        private static IEnumerator SpawnExtra84IE(
            EnemyBlueJellySpawner spawner,
            SpawnerState state)
        {
            var waited = 0f;
            while (waited < SpawnDuration(spawner))
            {
                if (!IsEnabled ||
                    !IsTarget(spawner) ||
                    Teleporting(spawner) ||
                    !Spawning(spawner))
                {
                    state.Extra84Routine = null;
                    yield break;
                }

                waited +=
                    Time.deltaTime * spawner.Spine.timeScale;
                if (waited < SpawnDuration(spawner))
                {
                    yield return null;
                }
            }

            while (IsEnabled &&
                IsTarget(spawner) &&
                !Teleporting(spawner) &&
                Spawning(spawner) &&
                !TryGetPrefab(84, out _))
            {
                if (FailedPrefabLoads.Contains(84))
                {
                    Debug.LogError(
                        "[3B55.0] Sequence 87 extra 84 skipped: " +
                        "prefab load failed.");
                    state.Extra84Routine = null;
                    yield break;
                }

                yield return null;
            }

            GameObject prefab;
            if (!IsEnabled ||
                !IsTarget(spawner) ||
                Teleporting(spawner) ||
                !Spawning(spawner) ||
                !TryGetPrefab(84, out prefab))
            {
                state.Extra84Routine = null;
                yield break;
            }

            var direction =
                UnityEngine.Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector3.right;
            }

            if (SpawnSummoned84(spawner, prefab, direction))
            {
                Plugin.DebugLog(
                    "[3B55.0] Sequence 87 extra 84 summoned: " +
                    $"position={spawner.transform.position}, " +
                    $"direction={direction}.");
                Trace(
                    "extra 84 summoned: " +
                    $"enemy={spawner.name}, " +
                    $"position={spawner.transform.position}, " +
                    $"direction={direction}.");
            }

            state.Extra84Routine = null;
        }

        private static bool SpawnSummoned84(
            EnemyBlueJellySpawner spawner,
            GameObject prefab,
            Vector3 direction)
        {
            GameObject spawned = null;
            try
            {
                var spawnPosition = spawner.transform.position;
                spawned = ObjectPool.Spawn(
                    prefab,
                    spawner.transform.parent,
                    spawnPosition,
                    Quaternion.identity,
                    true,
                    true);
                spawned.transform.position = spawnPosition;

                var exploder =
                    spawned.GetComponent<EnemyExploder>();
                if (exploder == null || exploder.health == null)
                {
                    Debug.LogError(
                        "[3B55.0] Sequence 84 summon produced " +
                        "an invalid enemy.");
                    spawned.Recycle();
                    return false;
                }

                exploder.givePath(
                    spawnPosition + direction * 5f,
                    null,
                    false,
                    false);

                Health.DieAction onSpawnedDied = null;
                onSpawnedDied = (
                    attacker,
                    attackLocation,
                    victim,
                    attackType,
                    attackFlags) =>
                {
                    if (victim != null)
                    {
                        victim.OnDie -= onSpawnedDied;
                    }
                    if (spawner == null)
                    {
                        return;
                    }

                    SpawnedAmount(spawner) =
                        Mathf.Max(
                            0,
                            SpawnedAmount(spawner) - 1);
                };
                exploder.health.OnDie += onSpawnedDied;
                exploder.health.CanIncreaseDamageMultiplier =
                    IsSpawnablesIncreasingDamageMultiplier(spawner);

                var rounds = EnemyRoundsBase.Instance;
                if (rounds != null)
                {
                    rounds.AddEnemyToRound(exploder.health);
                }

                var chest = Interaction_Chest.Instance;
                if (chest != null)
                {
                    chest.AddEnemy(exploder.health);
                }

                var growSpeed = GrowSpeed(spawner);
                if (growSpeed != 0f)
                {
                    exploder.Spine.transform.localScale =
                        Vector3.zero;
                    exploder.Spine.transform
                        .DOScale(1f, growSpeed)
                        .SetEase(GrowEase(spawner));
                }

                var knockbackAngle =
                    Mathf.Atan2(direction.y, direction.x);
                exploder.DoKnockBack(
                    knockbackAngle,
                    SpawnSpitOutForce(spawner),
                    0.75f,
                    true);

                SpawnedAmount(spawner) =
                    SpawnedAmount(spawner) + 1;

                var loot =
                    exploder.GetComponent<DropLootOnDeath>();
                if (loot != null)
                {
                    loot.GiveXP = false;
                }

                SpawnedEnemies(spawner).Add(exploder);
                return true;
            }
            catch (Exception exception)
            {
                if (spawned != null)
                {
                    spawned.Recycle();
                }

                Debug.LogError(
                    "[3B55.0] Sequence 87 extra 84 spawn " +
                    $"failed: {exception}");
                return false;
            }
        }

        private static void TrackTeleport(
            EnemyBlueJellySpawner spawner)
        {
            var state = GetState(spawner);
            var position = spawner.transform.position;

            if (Teleporting(spawner))
            {
                if (!state.TeleportActive)
                {
                    state.TeleportActive = true;
                    state.TeleportEndpointQueued = false;
                    state.TeleportStart = position;
                    CancelExtra84(
                        spawner,
                        state,
                        "teleport interrupted summon");
                    QueueMarker(
                        spawner,
                        state,
                        position,
                        "teleport-start");
                }

                return;
            }

            if (!state.TeleportActive)
            {
                return;
            }

            var distanceFromStart =
                Vector3.Distance(
                    position,
                    state.TeleportStart);
            if (!state.TeleportEndpointQueued &&
                distanceFromStart > 0.1f)
            {
                state.TeleportEndpointQueued = true;
                QueueMarker(
                    spawner,
                    state,
                    position,
                    "teleport-end");
            }
            else if (!state.TeleportEndpointQueued)
            {
                Plugin.DebugLog(
                    "[3B55.0] Sequence 87 teleport had no " +
                    "positional displacement; endpoint 89 " +
                    "skipped: " +
                    $"enemy={spawner.name}, " +
                    $"distance={distanceFromStart:F3}.");
            }

            state.TeleportActive = false;
        }

        private static void QueueMarker(
            EnemyBlueJellySpawner spawner,
            SpawnerState state,
            Vector3 position,
            string label)
        {
            state.PendingMarkers.Add(
                new MarkerRequest(position, label));
            EnsureMarkerPump(spawner, state);
        }

        private static void EnsureMarkerPump(
            EnemyBlueJellySpawner spawner,
            SpawnerState state)
        {
            if (state.MarkerRoutine == null)
            {
                state.MarkerRoutine =
                    spawner.StartCoroutine(
                        SpawnQueuedMarkersIE(spawner, state));
            }
        }

        private static IEnumerator SpawnQueuedMarkersIE(
            EnemyBlueJellySpawner spawner,
            SpawnerState state)
        {
            while (state.PendingMarkers.Count > 0)
            {
                if (!IsEnabled ||
                    !IsTarget(spawner) ||
                    !spawner.gameObject.activeInHierarchy)
                {
                    state.PendingMarkers.Clear();
                    break;
                }

                if (!TryGetPrefab(89, out _))
                {
                    if (FailedPrefabLoads.Contains(89))
                    {
                        Debug.LogError(
                            "[3B55.0] Sequence 87 teleport 89 " +
                            "skipped: prefab load failed.");
                        state.PendingMarkers.Clear();
                        break;
                    }

                    yield return null;
                    continue;
                }

                var request = state.PendingMarkers[0];
                state.PendingMarkers.RemoveAt(0);
                GameObject prefab;
                if (!TryGetPrefab(89, out prefab))
                {
                    continue;
                }

                SpawnTeleport89(
                    spawner,
                    prefab,
                    request.Position,
                    request.Label);
            }

            state.MarkerRoutine = null;
        }

        private static bool SpawnTeleport89(
            EnemyBlueJellySpawner spawner,
            GameObject prefab,
            Vector3 position,
            string label)
        {
            GameObject spawned = null;
            try
            {
                spawned = ObjectPool.Spawn(
                    prefab,
                    spawner.transform.parent,
                    position,
                    Quaternion.identity,
                    true,
                    true);
                spawned.transform.position = position;

                var exploder =
                    spawned.GetComponent<EnemyExploder>();
                if (exploder == null || exploder.health == null)
                {
                    Debug.LogError(
                        "[3B55.0] Sequence 87 teleport marker " +
                        $"({label}) produced an invalid enemy.");
                    spawned.Recycle();
                    return false;
                }

                var rounds = EnemyRoundsBase.Instance;
                if (rounds != null)
                {
                    rounds.AddEnemyToRound(exploder.health);
                }

                var chest = Interaction_Chest.Instance;
                if (chest != null)
                {
                    chest.AddEnemy(exploder.health);
                }

                Plugin.DebugLog(
                    "[3B55.0] Sequence 87 teleport marker: " +
                    $"{label}, sequence=89, " +
                    $"position={position}.");
                Trace(
                    "teleport 89 spawned: " +
                    $"label={label}, enemy={spawner.name}, " +
                    $"position={position}.");
                return true;
            }
            catch (Exception exception)
            {
                if (spawned != null)
                {
                    spawned.Recycle();
                }

                Debug.LogError(
                    "[3B55.0] Sequence 87 teleport marker " +
                    $"({label}) failed: {exception}");
                return false;
            }
        }

        private static void CancelExtra84(
            EnemyBlueJellySpawner spawner,
            SpawnerState state,
            string reason)
        {
            if (state.Extra84Routine == null)
            {
                return;
            }

            spawner.StopCoroutine(state.Extra84Routine);
            state.Extra84Routine = null;
            Plugin.DebugLog(
                "[3B55.0] Sequence 87 extra 84 canceled: " +
                $"enemy={spawner.name}, reason={reason}.");
            Trace(
                "extra 84 canceled: " +
                $"enemy={spawner.name}, reason={reason}.");
        }

        private static void CancelPending(
            EnemyBlueJellySpawner spawner,
            SpawnerState state,
            string reason)
        {
            CancelExtra84(spawner, state, reason);

            if (state.MarkerRoutine != null)
            {
                spawner.StopCoroutine(state.MarkerRoutine);
                state.MarkerRoutine = null;
            }

            if (state.PendingMarkers.Count > 0)
            {
                Plugin.DebugLog(
                    "[3B55.0] Sequence 87 pending teleport 89 " +
                    $"canceled: count={state.PendingMarkers.Count}, " +
                    $"reason={reason}.");
                Trace(
                    "pending teleport 89 canceled: " +
                    $"enemy={spawner.name}, " +
                    $"count={state.PendingMarkers.Count}, " +
                    $"reason={reason}.");
                state.PendingMarkers.Clear();
            }
        }

        private static void CancelAllPending(string reason)
        {
            for (var index = ActiveSpawners.Count - 1;
                 index >= 0;
                 index--)
            {
                var spawner = ActiveSpawners[index];
                if (spawner == null)
                {
                    ActiveSpawners.RemoveAt(index);
                    continue;
                }

                var state = GetState(spawner);
                CancelPending(spawner, state, reason);
                state.TeleportActive = false;
                state.TeleportEndpointQueued = false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyBlueJellySpawner),
            nameof(EnemyBlueJellySpawner.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyBlueJellySpawner __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                ResetSpawner(__instance);
                if (!ActiveSpawners.Contains(__instance))
                {
                    ActiveSpawners.Add(__instance);
                }

                EnsurePrefabsLoading();
                Plugin.DebugLog(
                    "[3B55.0] Sequence 87 armed: " +
                    $"enemy={__instance.name}, " +
                    $"bloody={IsEnabled}.");
                var spawnableEnemies =
                    SpawnableEnemies(__instance);
                Trace(
                    "target 87 enabled: " +
                    $"enemy={__instance.name}, " +
                    $"bloody={IsEnabled}, " +
                    $"spawnEntries=" +
                    $"{spawnableEnemies?.Length ?? 0}, " +
                    $"firstGuid=" +
                    $"{(spawnableEnemies != null && spawnableEnemies.Length > 0 && spawnableEnemies[0] != null ? spawnableEnemies[0].AssetGUID : "<none>")}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyBlueJellySpawner),
            nameof(EnemyBlueJellySpawner.Update))]
        private static class UpdatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyBlueJellySpawner __instance)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return;
                }

                var state = GetState(__instance);
                var spawning = Spawning(__instance);
                if (!spawning)
                {
                    state.NativeSpawningObserved = false;
                }
                else if (!state.NativeSpawningObserved)
                {
                    state.NativeSpawningObserved = true;
                    if (!Teleporting(__instance))
                    {
                        BeginExtra84(__instance, state);
                    }
                }

                TrackTeleport(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyExploder),
            nameof(EnemyExploder.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyExploder __instance)
            {
                var spawner =
                    __instance as EnemyBlueJellySpawner;
                if (spawner == null || !IsTarget(spawner))
                {
                    return;
                }

                var state = GetState(spawner);
                CancelPending(
                    spawner,
                    state,
                    "spawner disabled");
                state.NativeSpawningObserved = false;
                state.TeleportActive = false;
                state.TeleportEndpointQueued = false;
                ActiveSpawners.Remove(spawner);
            }
        }
    }
}
