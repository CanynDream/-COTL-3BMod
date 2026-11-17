using BloodyBattleBalance.GameModes;
using DG.Tweening;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    // Sequence 86's serialized MonoScript is EnemyBlueJellySpawner.
    using EnemyJellySpawner = global::EnemyBlueJellySpawner;

    internal static class EnemyJellySpawnerStrengtheningMechanic
    {
        private const string TargetName =
            "Enemy Forest Jelly Spawner";
        private const string Sequence88Address =
            "5585ed755c6d642c2b028c56c86a0dc8";
        private const string Sequence89Address =
            "baa8e68fc6e374399a374bd5e4499cec";
        private const string Sequence90Address =
            "a6107eeab438246c587b2757bb611651";
        private const float ExplosionDamageMultiplier = 0.1f;

        private sealed class RoundDefinition
        {
            internal RoundDefinition(
                int roundNumber,
                int enemySequence,
                int count,
                string enemyName)
            {
                RoundNumber = roundNumber;
                EnemySequence = enemySequence;
                Count = count;
                EnemyName = enemyName;
            }

            internal int RoundNumber { get; }
            internal int EnemySequence { get; }
            internal int Count { get; }
            internal string EnemyName { get; }
        }

        private sealed class SpawnerState
        {
            internal int NextRoundIndex;
            internal int DiagnosticLogCount;
        }

        private static readonly RoundDefinition[] Rounds =
        {
            new RoundDefinition(
                1,
                89,
                5,
                "Enemy Forest Jellyfish Exploder Baby"),
            new RoundDefinition(
                2,
                88,
                3,
                "Enemy Forest Jellyfish Exploder"),
            new RoundDefinition(
                3,
                90,
                1,
                "Enemy Forest Jellyfish Exploder Big")
        };

        private static readonly Dictionary<
            int,
            AsyncOperationHandle<GameObject>> PrefabHandles =
                new Dictionary<int, AsyncOperationHandle<GameObject>>();

        private static readonly HashSet<int> FailedPrefabLoads =
            new HashSet<int>();

        private static readonly ConditionalWeakTable<
            EnemyJellySpawner,
            SpawnerState> SpawnerStates =
                new ConditionalWeakTable<
                    EnemyJellySpawner,
                    SpawnerState>();

        private static readonly List<EnemyJellySpawner> ActiveSpawners =
            new List<EnemyJellySpawner>(4);

        private static readonly AccessTools.FieldRef<
            EnemyChaser,
            Health> TargetObject =
                AccessTools.FieldRefAccess<EnemyChaser, Health>(
                    "targetObject");

        private static readonly AccessTools.FieldRef<
            EnemyChaser,
            bool> InRange =
                AccessTools.FieldRefAccess<EnemyChaser, bool>(
                    "inRange");

        private static readonly AccessTools.FieldRef<
            EnemyChaser,
            GameManager> GameManagerField =
                AccessTools.FieldRefAccess<EnemyChaser, GameManager>(
                    "gm");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            bool> Spawning =
                AccessTools.FieldRefAccess<EnemyJellySpawner, bool>(
                    "spawning");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            bool> Charging =
                AccessTools.FieldRefAccess<EnemyJellySpawner, bool>(
                    "charging");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            bool> Attacking =
                AccessTools.FieldRefAccess<EnemyJellySpawner, bool>(
                    "attacking");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            bool> Teleporting =
                AccessTools.FieldRefAccess<EnemyJellySpawner, bool>(
                    "teleporting");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            int> SpawnedAmount =
                AccessTools.FieldRefAccess<EnemyJellySpawner, int>(
                    "spawnedAmount");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            Coroutine> SpawnRoutine =
                AccessTools.FieldRefAccess<EnemyJellySpawner, Coroutine>(
                    "spawnRoutine");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> SpawnTime =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "spawnTime");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> SpawnDuration =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "spawnDuration");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> SpawnCooldown =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "spawnCooldown");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> TargetMinSpawnRadius =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "targetMinSpawnRadius");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> RandomSpawnMinDelay =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "randomSpawnMinDelay");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> RandomSpawnMaxDelay =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "randomSpawnMaxDelay");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> GrowSpeed =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "growSpeed");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            float> SpawnSpitOutForce =
                AccessTools.FieldRefAccess<EnemyJellySpawner, float>(
                    "spawnSpitOutForce");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            bool> IsSpawnablesIncreasingDamageMultiplier =
                AccessTools.FieldRefAccess<EnemyJellySpawner, bool>(
                    "isSpawnablesIncreasingDamageMultiplier");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            Ease> GrowEase =
                AccessTools.FieldRefAccess<EnemyJellySpawner, Ease>(
                    "growEase");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            string> SpawnAnimation =
                AccessTools.FieldRefAccess<EnemyJellySpawner, string>(
                    "spawnAnimation");

        private static readonly AccessTools.FieldRef<
            EnemyExploder,
            string> IdleAnimation =
                AccessTools.FieldRefAccess<EnemyExploder, string>(
                    "idleAnimation");

        private static readonly AccessTools.FieldRef<
            EnemyExploder,
            string> AnticipationAnimation =
                AccessTools.FieldRefAccess<EnemyExploder, string>(
                    "anticipationAnimation");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            List<UnitObject>> SpawnedEnemies =
                AccessTools.FieldRefAccess<
                    EnemyJellySpawner,
                    List<UnitObject>>(
                        "spawnedEnemies");

        private static readonly AccessTools.FieldRef<
            EnemyJellySpawner,
            AssetReferenceGameObject[]> SpawnableEnemies =
                AccessTools.FieldRefAccess<
                    EnemyJellySpawner,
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
                "[3B54.0] Sequence 86 strengthening armed: " +
                "rounds=89x5,88x3,90x1; " +
                $"explosionDamageMultiplier={ExplosionDamageMultiplier:F2}.");
            TraceLifecycle(
                "[DEBUG-3B54-LIFECYCLE] module initialized.");
        }

        internal static void TraceLifecycle(string message)
        {
            Plugin.DebugLog(message);
            Trace(message);
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                CancelAllCustomRounds("difficulty disabled");
                return;
            }

            EnsurePrefabsLoading();
            foreach (var spawner in ActiveSpawners)
            {
                if (spawner != null)
                {
                    GetState(spawner).NextRoundIndex = 0;
                }
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            CancelAllCustomRounds("plugin shutdown");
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
            EnemyJellySpawner spawner)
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
                        "3b54.0-runtime.log"),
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
            EnemyJellySpawner spawner)
        {
            if (spawner == null ||
                spawner.gameObject == null)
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

            var spawnableEnemies =
                SpawnableEnemies(spawner);
            return spawnableEnemies != null &&
                spawnableEnemies.Length == 1 &&
                spawnableEnemies[0] != null &&
                string.Equals(
                    spawnableEnemies[0].AssetGUID,
                    Sequence89Address,
                    StringComparison.Ordinal);
        }

        private static bool IsTarget(Health health)
        {
            return health != null &&
                IsTarget(
                    health.GetComponent<EnemyJellySpawner>());
        }

        private static void EnsurePrefabsLoading()
        {
            if (!initialized)
            {
                return;
            }

            LoadPrefab(88, Sequence88Address);
            LoadPrefab(89, Sequence89Address);
            LoadPrefab(90, Sequence90Address);
        }

        private static void LoadPrefab(
            int sequence,
            string address)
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
                OnPrefabLoaded(
                    sequence,
                    address,
                    operation);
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
                    "[3B54.0] Could not load sequence " +
                    $"{sequence} for sequence 86 rounds: {address}.");
                return;
            }

            Plugin.DebugLog(
                "[3B54.0] Sequence 86 round prefab loaded: " +
                $"sequence={sequence}, address={address}, " +
                "poolCreated=false, createOnFirstSpawn=true.");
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

        private static bool AnyPrefabLoadFailed()
        {
            return FailedPrefabLoads.Count > 0;
        }

        private static void ResetRound(
            EnemyJellySpawner spawner)
        {
            var state = GetState(spawner);
            state.NextRoundIndex = 0;
            state.DiagnosticLogCount = 0;
        }

        private static void BeginCustomRound(
            EnemyJellySpawner spawner)
        {
            var state = GetState(spawner);
            if (state.NextRoundIndex < 0 ||
                state.NextRoundIndex >= Rounds.Length)
            {
                state.NextRoundIndex = 0;
            }

            Spawning(spawner) = true;
            var routine = spawner.StartCoroutine(
                SpawnRoundIE(
                    spawner,
                    state,
                    Rounds[state.NextRoundIndex]));
            SpawnRoutine(spawner) = routine;
        }

        private static IEnumerator SpawnRoundIE(
            EnemyJellySpawner spawner,
            SpawnerState state,
            RoundDefinition round)
        {
            spawner.ClearPaths();
            Spawning(spawner) = true;
            spawner.Spine.AnimationState.SetAnimation(
                0,
                AnticipationAnimation(spawner),
                true);

            var waited = 0f;
            while ((waited +=
                    Time.deltaTime * spawner.Spine.timeScale) <
                SpawnDuration(spawner))
            {
                yield return null;
            }

            GameObject prefab;
            if (!TryGetPrefab(round.EnemySequence, out prefab))
            {
                Debug.LogError(
                    "[3B54.0] Sequence 86 round aborted: " +
                    $"round={round.RoundNumber}, " +
                    $"sequence={round.EnemySequence}, " +
                    "prefabReady=false.");
                FinishRound(
                    spawner,
                    state,
                    round,
                    0,
                    false);
                yield break;
            }

            Plugin.DebugLog(
                "[3B54.0] Sequence 86 round spawning: " +
                $"round={round.RoundNumber}/3, " +
                $"sequence={round.EnemySequence}, " +
                $"requested={round.Count}, " +
                $"enemy={round.EnemyName}.");

            var target = TargetObject(spawner);
            var baseAngle = target != null
                ? Utils.GetAngle(
                    spawner.transform.position,
                    target.transform.position)
                : spawner.state.facingAngle;
            AudioManager.Instance.PlayOneShot(
                "event:/enemy/chaser_boss/chaser_boss_egg_spawn",
                spawner.transform.position);

            var createdCount = 0;
            for (var index = 0; index < round.Count; index++)
            {
                var angle =
                    baseAngle +
                    GetEqualCircleOffset(index, round.Count);
                var radians = angle * Mathf.Deg2Rad;
                var direction = new Vector3(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians),
                    0f);
                Trace(
                    "[DEBUG-3B54-DIRECTION] " +
                    $"round={round.RoundNumber}, index={index}, " +
                    $"count={round.Count}, angle={angle:F2}.");
                if (SpawnOne(
                        spawner,
                        prefab,
                        round.EnemySequence,
                        direction))
                {
                    createdCount++;
                }
            }

            state.NextRoundIndex =
                (state.NextRoundIndex + 1) % Rounds.Length;
            var cooldown = SpawnCooldown(spawner);
            SetNextSpawnTimeAfterCooldown(
                spawner,
                cooldown);
            var nextRound =
                Rounds[state.NextRoundIndex];
            Plugin.DebugLog(
                "[3B54.0] Sequence 86 round committed: " +
                $"round={round.RoundNumber}/3, " +
                $"requested={round.Count}, " +
                $"created={createdCount}, " +
                $"nextRound={nextRound.RoundNumber}, " +
                $"nextSequence={nextRound.EnemySequence}, " +
                $"nextCount={nextRound.Count}.");

            spawner.Spine.AnimationState.SetAnimation(
                0,
                SpawnAnimation(spawner),
                false);
            spawner.Spine.AnimationState.AddAnimation(
                0,
                IdleAnimation(spawner),
                true,
                0f);

            waited = 0f;
            while ((waited +=
                    Time.deltaTime * spawner.Spine.timeScale) <
                cooldown)
            {
                yield return null;
            }

            FinishRound(
                spawner,
                state,
                round,
                createdCount,
                true);
        }

        private static bool SpawnOne(
            EnemyJellySpawner spawner,
            GameObject prefab,
            int sequence,
            Vector3 direction)
        {
            GameObject spawned = null;
            try
            {
                var spawnPosition =
                    spawner.transform.position;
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
                        "[3B54.0] Sequence 86 spawned an " +
                        $"invalid sequence {sequence} enemy.");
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
                    "[3B54.0] Sequence 86 spawn failed: " +
                    $"sequence={sequence}, exception={exception}");
                return false;
            }
        }

        private static float GetEqualCircleOffset(
            int index,
            int count)
        {
            if (index == 0 || count <= 1)
            {
                return 0f;
            }

            var step = 360f / count;
            var pairIndex = (index + 1) / 2;
            var sign = index % 2 == 1 ? 1f : -1f;
            return sign * pairIndex * step;
        }

        private static void FinishRound(
            EnemyJellySpawner spawner,
            SpawnerState state,
            RoundDefinition round,
            int createdCount,
            bool complete)
        {
            if (spawner == null)
            {
                return;
            }

            spawner.state.CURRENT_STATE =
                StateMachine.State.Idle;
            if (!complete)
            {
                SetNextSpawnTime(spawner);
            }
            Spawning(spawner) = false;
            SpawnRoutine(spawner) = null;

            if (complete)
            {
                var nextRound = Rounds[state.NextRoundIndex];
                Plugin.DebugLog(
                    "[3B54.0] Sequence 86 round complete: " +
                    $"round={round.RoundNumber}/3, " +
                    $"sequence={round.EnemySequence}, " +
                    $"requested={round.Count}, " +
                    $"created={createdCount}, " +
                    $"nextRound={nextRound.RoundNumber}, " +
                    $"nextSequence={nextRound.EnemySequence}, " +
                    $"nextCount={nextRound.Count}.");
            }

            if (createdCount != round.Count)
            {
                Debug.LogError(
                    "[3B54.0] Sequence 86 round count mismatch: " +
                    $"round={round.RoundNumber}, " +
                    $"requested={round.Count}, " +
                    $"created={createdCount}.");
            }
        }

        private static void SetNextSpawnTime(
            EnemyJellySpawner spawner)
        {
            var manager = GameManagerField(spawner);
            if (manager == null)
            {
                return;
            }

            SpawnTime(spawner) =
                manager.CurrentTime +
                UnityEngine.Random.Range(
                    RandomSpawnMinDelay(spawner),
                    RandomSpawnMaxDelay(spawner));
        }

        private static void SetNextSpawnTimeAfterCooldown(
            EnemyJellySpawner spawner,
            float cooldown)
        {
            var manager = GameManagerField(spawner);
            if (manager == null)
            {
                return;
            }

            SpawnTime(spawner) =
                manager.CurrentTime +
                cooldown +
                UnityEngine.Random.Range(
                    RandomSpawnMinDelay(spawner),
                    RandomSpawnMaxDelay(spawner));
        }

        private static void CancelCustomRound(
            EnemyJellySpawner spawner,
            string reason)
        {
            if (spawner == null)
            {
                return;
            }

            if (!Spawning(spawner))
            {
                return;
            }

            var routine = SpawnRoutine(spawner);
            if (routine != null)
            {
                spawner.StopCoroutine(routine);
            }

            SpawnRoutine(spawner) = null;
            Spawning(spawner) = false;
            LogCanceledRound(spawner, reason);
        }

        private static void LogCanceledRound(
            EnemyJellySpawner spawner,
            string reason)
        {
            Plugin.DebugLog(
                "[3B54.0] Sequence 86 custom round canceled: " +
                $"enemy={spawner.name}, reason={reason}.");
        }

        private static void CancelAllCustomRounds(string reason)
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

                CancelCustomRound(spawner, reason);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellySpawner),
            nameof(EnemyJellySpawner.OnEnable))]
        private static class ResetOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellySpawner __instance)
            {
                var spawnableEnemies =
                    SpawnableEnemies(__instance);
                Trace(
                    "[DEBUG-3B54-ENABLE-ENTER] " +
                    $"enemy={__instance.name}, " +
                    $"normalized={NormalizeTargetName(__instance.name)}, " +
                    $"target={IsTarget(__instance)}, " +
                    $"spawnEntries=" +
                    $"{spawnableEnemies?.Length ?? 0}, " +
                    $"firstGuid=" +
                    $"{(spawnableEnemies != null && spawnableEnemies.Length > 0 && spawnableEnemies[0] != null ? spawnableEnemies[0].AssetGUID : "<none>")}, " +
                    $"bloody={IsEnabled}.");

                if (!IsTarget(__instance))
                {
                    return;
                }

                ResetRound(__instance);
                if (!ActiveSpawners.Contains(__instance))
                {
                    ActiveSpawners.Add(__instance);
                }

                Plugin.DebugLog(
                    "[DEBUG-3B54-ENABLE] " +
                    $"enemy={__instance.name}, " +
                    $"normalized={NormalizeTargetName(__instance.name)}, " +
                    $"target={IsTarget(__instance)}, " +
                    $"bloody={IsEnabled}.");
                Trace(
                    "[DEBUG-3B54-ENABLE] " +
                    $"enemy={__instance.name}, " +
                    $"normalized={NormalizeTargetName(__instance.name)}, " +
                    $"target={IsTarget(__instance)}, " +
                    $"bloody={IsEnabled}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellySpawner),
            nameof(EnemyJellySpawner.Update))]
        private static class InterceptNativeSpawnDecisionPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(
                EnemyJellySpawner __instance)
            {
                var state = GetState(__instance);
                if (state.DiagnosticLogCount < 8)
                {
                    state.DiagnosticLogCount++;
                    var spawnableEnemies =
                        SpawnableEnemies(__instance);
                    Plugin.DebugLog(
                        "[DEBUG-3B54-UPDATE-ENTER] " +
                        $"enemy={__instance.name}, " +
                        $"normalized={NormalizeTargetName(__instance.name)}, " +
                        $"target={IsTarget(__instance)}, " +
                        $"spawnEntries=" +
                        $"{spawnableEnemies?.Length ?? 0}, " +
                        $"firstGuid=" +
                        $"{(spawnableEnemies != null && spawnableEnemies.Length > 0 && spawnableEnemies[0] != null ? spawnableEnemies[0].AssetGUID : "<none>")}, " +
                        $"bloody={IsEnabled}.");
                    Trace(
                        "[DEBUG-3B54-UPDATE-ENTER] " +
                        $"enemy={__instance.name}, " +
                        $"normalized={NormalizeTargetName(__instance.name)}, " +
                        $"target={IsTarget(__instance)}, " +
                        $"spawnEntries=" +
                        $"{spawnableEnemies?.Length ?? 0}, " +
                        $"firstGuid=" +
                        $"{(spawnableEnemies != null && spawnableEnemies.Length > 0 && spawnableEnemies[0] != null ? spawnableEnemies[0].AssetGUID : "<none>")}, " +
                        $"bloody={IsEnabled}.");
                }

                if (!IsEnabled ||
                    !IsTarget(__instance) ||
                    Spawning(__instance) ||
                    Charging(__instance) ||
                    Attacking(__instance) ||
                    Teleporting(__instance) ||
                    !InRange(__instance) ||
                    !GameManager.RoomActive)
                {
                    return;
                }

                var manager = GameManagerField(__instance);
                var target = TargetObject(__instance);
                if (manager == null ||
                    target == null ||
                    manager.CurrentTime <= SpawnTime(__instance))
                {
                    return;
                }

                if (state.DiagnosticLogCount < 8)
                {
                    state.DiagnosticLogCount++;
                    Plugin.DebugLog(
                        "[DEBUG-3B54-UPDATE] spawn decision: " +
                        $"enemy={__instance.name}, " +
                        $"normalized={NormalizeTargetName(__instance.name)}, " +
                        $"target={IsTarget(__instance)}, " +
                        $"bloody={IsEnabled}, " +
                        $"targetObject={target != null}, " +
                        $"minimumRadius={TargetMinSpawnRadius(__instance):F2}, " +
                        $"prefab88={TryGetPrefab(88, out _)}, " +
                        $"prefab89={TryGetPrefab(89, out _)}, " +
                        $"prefab90={TryGetPrefab(90, out _)}.");
                }

                var minimumRadius =
                    TargetMinSpawnRadius(__instance);
                if (minimumRadius > 0f &&
                    Vector3.Distance(
                        __instance.transform.position,
                        target.transform.position) <= minimumRadius)
                {
                    return;
                }

                EnsurePrefabsLoading();
                if (!TryGetPrefab(88, out _) ||
                    !TryGetPrefab(89, out _) ||
                    !TryGetPrefab(90, out _))
                {
                    if (!AnyPrefabLoadFailed())
                    {
                        Plugin.DebugLog(
                            "[DEBUG-3B54-UPDATE] " +
                            "waiting for prefabs.");
                    }
                    return;
                }

                Plugin.DebugLog(
                    "[DEBUG-3B54-UPDATE] " +
                    "starting custom round before native Update.");
                BeginCustomRound(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyExploder),
            nameof(EnemyExploder.OnDisable))]
        private static class RemoveOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyExploder __instance)
            {
                var spawner =
                    __instance as EnemyJellySpawner;
                if (spawner == null ||
                    !IsTarget(spawner))
                {
                    return;
                }

                CancelCustomRound(
                    spawner,
                    "spawner disabled");
                ActiveSpawners.Remove(spawner);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellySpawner),
            "SpawnEnemy")]
        private static class ReplaceSpawnEnemyPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyJellySpawner __instance)
            {
                var state = GetState(__instance);
                if (state.DiagnosticLogCount < 8)
                {
                    state.DiagnosticLogCount++;
                    Plugin.DebugLog(
                        "[DEBUG-3B54-SPAWN] enter: " +
                        $"enemy={__instance.name}, " +
                        $"normalized={NormalizeTargetName(__instance.name)}, " +
                        $"target={IsTarget(__instance)}, " +
                        $"bloody={IsEnabled}, " +
                        $"spawning={Spawning(__instance)}, " +
                        $"charging={Charging(__instance)}, " +
                        $"attacking={Attacking(__instance)}, " +
                        $"teleporting={Teleporting(__instance)}, " +
                        $"targetObject={TargetObject(__instance) != null}, " +
                        $"minimumRadius={TargetMinSpawnRadius(__instance):F2}, " +
                        $"prefab88={TryGetPrefab(88, out _)}, " +
                        $"prefab89={TryGetPrefab(89, out _)}, " +
                        $"prefab90={TryGetPrefab(90, out _)}.");
                }

                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return true;
                }

                if (Spawning(__instance) ||
                    Charging(__instance) ||
                    Attacking(__instance) ||
                    Teleporting(__instance))
                {
                    return false;
                }

                var target = TargetObject(__instance);
                if (target == null)
                {
                    return false;
                }

                var minimumRadius =
                    TargetMinSpawnRadius(__instance);
                if (minimumRadius > 0f &&
                    Vector3.Distance(
                        __instance.transform.position,
                        target.transform.position) <= minimumRadius)
                {
                    return false;
                }

                EnsurePrefabsLoading();
                if (!TryGetPrefab(88, out _) ||
                    !TryGetPrefab(89, out _) ||
                    !TryGetPrefab(90, out _))
                {
                    if (AnyPrefabLoadFailed())
                    {
                        Debug.LogWarning(
                            "[DEBUG-3B54-SPAWN] " +
                            "prefab load failure branch.");
                        Debug.LogWarning(
                            "[3B54.0] Sequence 86 round " +
                            "prefabs unavailable; falling back " +
                            "to native random spawning.");
                        return true;
                    }

                    Plugin.DebugLog(
                        "[DEBUG-3B54-SPAWN] " +
                        "waiting for prefab readiness.");
                    return false;
                }

                BeginCustomRound(__instance);
                return false;
            }
        }

        [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
        private static class ReduceExplosionDamagePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                Health __instance,
                ref float Damage,
                GameObject Attacker,
                Health.AttackTypes AttackType,
                bool dealDamageImmediately)
            {
                if (!IsEnabled ||
                    !dealDamageImmediately ||
                    AttackType != Health.AttackTypes.Heavy ||
                    Attacker == null ||
                    Attacker.GetComponent<Explosion>() == null ||
                    !IsTarget(__instance))
                {
                    return;
                }

                var originalDamage = Damage;
                Damage *= ExplosionDamageMultiplier;
                Plugin.DebugLog(
                    "[3B54.0] Sequence 86 explosion damage " +
                    "reduced: " +
                    $"incoming={originalDamage:F3}, " +
                    $"applied={Damage:F3}, " +
                    $"attacker={Attacker.name}.");
            }
        }
    }
}
