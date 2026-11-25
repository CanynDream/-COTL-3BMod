using BloodyBattleBalance.TestRoom;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance
{
    internal sealed class BloodyBattleDebugMenuController : MonoBehaviour
    {
        private const float InitialSpawnRingRadius = 0.3f;
        private static BloodyBattleDebugMenuController instance;

        private readonly Dictionary<string, AsyncOperationHandle<GameObject>>
            spawnedEnemyAssetHandles =
                new Dictionary<string, AsyncOperationHandle<GameObject>>();

        private PlayerFarming currentPlayer;
        private TestRoom.TestRoomCheatMenu debugMenu;
        private TestRoom.TestRoomSpawnConsole spawnConsole;
        private GameObject menuObject;
        private GameObject spawnedEnemyRoot;
        private float nextCreateAttempt;
        private string lastGateDiagnostic;

        internal static void Initialize()
        {
            if (instance != null)
            {
                return;
            }

            var controllerObject =
                new GameObject("3BMod Bloody Battle Debug Menu Controller");
            DontDestroyOnLoad(controllerObject);
            instance = controllerObject
                .AddComponent<BloodyBattleDebugMenuController>();
            Plugin.Log?.LogInfo(
                "[3B65.0] formal debug controller created.");
        }

        internal static void Shutdown()
        {
            if (instance == null)
            {
                return;
            }

            var controllerObject = instance.gameObject;
            instance = null;
            if (controllerObject != null)
            {
                Destroy(controllerObject);
            }
        }

        internal static void Tick()
        {
            if (instance == null)
            {
                Initialize();
            }

            if (instance == null)
            {
                return;
            }

            instance.RunUpdate();
        }

        private void RunUpdate()
        {
            var developmentEnabled = Plugin.EnableTestRoom;
            var activeMode = GameModes.BloodyBattleDifficulty.IsEnabled;
            var inTestRoom = TestRoom.TestRoomController.IsInTestRoom;
            var inBossNormalRoom =
                TestRoom.TestRoomController.IsBossNormalRoomSession;
            var owner = PlayerFarming.Instance;
            var inDungeon =
                owner != null &&
                GameManager.IsDungeon(PlayerFarming.Location);
            LogGateState(
                developmentEnabled,
                activeMode,
                inTestRoom,
                owner != null,
                inDungeon);

            if (!developmentEnabled ||
                !activeMode ||
                inTestRoom ||
                inBossNormalRoom ||
                !inDungeon)
            {
                DestroyMenu();
                return;
            }

            if (owner == null)
            {
                DestroyMenu();
                return;
            }

            if (debugMenu != null &&
                debugMenu.IsReady &&
                currentPlayer == owner)
            {
                if (spawnConsole != null && spawnConsole.IsOpen)
                {
                    spawnConsole.HandleInput();
                    return;
                }

                debugMenu.HandleInput();
                if (debugMenu.ShouldBlockGameplayInput)
                {
                    return;
                }

                spawnConsole?.HandleInput();
                return;
            }

            if (Time.unscaledTime < nextCreateAttempt)
            {
                return;
            }

            nextCreateAttempt = Time.unscaledTime + 0.25f;
            CreateMenu(owner);
            debugMenu?.HandleInput();
        }

        private void CreateMenu(PlayerFarming owner)
        {
            DestroyMenu();

            currentPlayer = owner;
            menuObject = new GameObject("3BMod Bloody Battle Debug Menu");
            menuObject.transform.SetParent(transform, false);
            debugMenu = menuObject.AddComponent<TestRoom.TestRoomCheatMenu>();
            debugMenu.InitializeFormal(owner);
            Plugin.Log?.LogInfo(
                $"[3B65.0] formal debug menu initialize requested: " +
                $"isReady={debugMenu.IsReady}, " +
                $"player={owner.name}.");

            var spawnObject = new GameObject("3BMod Formal Spawn Console");
            spawnObject.transform.SetParent(menuObject.transform, false);
            spawnConsole = spawnObject.AddComponent<TestRoom.TestRoomSpawnConsole>();
            spawnConsole.Initialize(
                owner,
                IsSpawnConsoleReady,
                SpawnEnemyAtPlayer,
                SpawnDvdBarrierGroupAtPlayer,
                SpawnBarrierEyeGroupAtPlayer);

            Plugin.DebugLog(
                "3BMod created the formal-game Bloody Battle debug menu " +
                "and spawn console.");
        }

        private void DestroyMenu()
        {
            spawnConsole?.Shutdown();
            spawnConsole = null;
            StopAllCoroutines();
            DestroySpawnedEnemies();

            if (menuObject != null)
            {
                Destroy(menuObject);
            }

            menuObject = null;
            debugMenu = null;
            currentPlayer = null;
        }

        private void LogGateState(
            bool developmentEnabled,
            bool activeMode,
            bool inTestRoom,
            bool hasPlayer,
            bool inDungeon)
        {
            var key =
                $"development={developmentEnabled},active={activeMode}," +
                $"testRoom={inTestRoom},player={hasPlayer}," +
                $"dungeon={inDungeon}";
            if (lastGateDiagnostic == key)
            {
                return;
            }

            lastGateDiagnostic = key;
            Plugin.Log?.LogInfo(
                "[3B65.0] controller gate changed: " + key + ".");
        }

        private bool IsSpawnConsoleReady()
        {
            return
                Plugin.EnableTestRoom &&
                GameModes.BloodyBattleDifficulty.IsEnabled &&
                !TestRoom.TestRoomController.IsInTestRoom &&
                currentPlayer != null &&
                PlayerFarming.Instance != null &&
                GameManager.IsDungeon(PlayerFarming.Location);
        }

        internal void SpawnEnemyAtPlayer(
            string spawnLabel,
            EnemySpawnEntry entry,
            Vector3 position,
            int count,
            Action<string> report,
            Action<GameObject> configureSpawned = null)
        {
            if (count <= 0)
            {
                report?.Invoke("Spawn count must be a positive integer.");
                return;
            }

            if (!IsSpawnConsoleReady())
            {
                report?.Invoke("The formal-game spawn console is not ready.");
                return;
            }

            StartCoroutine(
                SpawnEnemyAtPlayerRoutine(
                    spawnLabel,
                    entry,
                    position,
                    count,
                    report,
                    configureSpawned));
        }

        internal void SpawnDvdBarrierGroupAtPlayer(
            Vector3 position,
            int count,
            Action<string> report)
        {
            SpawnEnemyAtPlayer(
                "DVD barrier group",
                EnemySpawnCatalog.DvdBarrierTrio,
                position,
                count,
                report,
                group => ConfigureBarrierEyeGroup(
                    group,
                    BarrierEyeVariant.Dvd));
        }

        internal void SpawnBarrierEyeGroupAtPlayer(
            Vector3 position,
            int count,
            BarrierEyeVariant variant,
            Action<string> report)
        {
            var variantName = variant == BarrierEyeVariant.Dvd
                ? "DVD"
                : "native";
            SpawnEnemyAtPlayer(
                $"{variantName} barrier eye group",
                EnemySpawnCatalog.BarrierEyes,
                position,
                count,
                report,
                group => ConfigureBarrierEyeGroup(
                    group,
                    variant));
        }

        private IEnumerator SpawnEnemyAtPlayerRoutine(
            string spawnLabel,
            EnemySpawnEntry entry,
            Vector3 position,
            int count,
            Action<string> report,
            Action<GameObject> configureSpawned)
        {
            AsyncOperationHandle<GameObject> handle;
            if (!spawnedEnemyAssetHandles.TryGetValue(
                    entry.AddressKey,
                    out handle))
            {
                handle = Addressables.LoadAssetAsync<GameObject>(
                    entry.AddressKey);
                spawnedEnemyAssetHandles[entry.AddressKey] = handle;
            }

            var timeout = Time.realtimeSinceStartup + 20f;
            while (!handle.IsDone &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            if (!handle.IsDone ||
                handle.Status != AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                var failureMessage =
                    $"Failed to load {spawnLabel} {entry.Name}: " +
                    $"done={handle.IsDone}, status={handle.Status}, " +
                    $"error={handle.OperationException}";
                Plugin.Log?.LogError(failureMessage);
                report?.Invoke(failureMessage);
                if (spawnedEnemyAssetHandles.TryGetValue(
                        entry.AddressKey,
                        out var failedHandle) &&
                    failedHandle.IsValid())
                {
                    Addressables.Release(failedHandle);
                }

                spawnedEnemyAssetHandles.Remove(entry.AddressKey);
                yield break;
            }

            if (spawnedEnemyRoot == null)
            {
                spawnedEnemyRoot =
                    new GameObject("3BMod Formal Spawned Enemies");
            }

            var spawnedCount = 0;
            var healthMessage = string.Empty;
            for (var instance = 1; instance <= count; instance++)
            {
                if (!IsSpawnConsoleReady() || spawnedEnemyRoot == null)
                {
                    report?.Invoke(
                        $"Spawn stopped after {spawnedCount}/{count} " +
                        $"{spawnLabel} {entry.Name}.");
                    yield break;
                }

                var spawnPosition = GetInitialSpawnPosition(
                    position,
                    instance,
                    count);
                var spawned = Instantiate(
                    handle.Result,
                    spawnPosition,
                    Quaternion.identity,
                    spawnedEnemyRoot.transform);
                spawned.name = count == 1
                    ? $"{spawnLabel} {entry.Name}"
                    : $"{spawnLabel} {entry.Name} ({instance}/{count})";
                spawned.transform.position = spawnPosition;
                configureSpawned?.Invoke(spawned);
                spawned
                    .AddComponent<TestRoomSpawnPlacementGuard>()
                    .Initialize(spawnPosition);

                var health = spawned.GetComponentInChildren<Health>(true);
                healthMessage = health != null
                    ? $", hp={health.HP:F1}/{health.totalHP:F1}"
                    : string.Empty;
                spawnedCount++;

                if (instance < count)
                {
                    yield return null;
                }
            }

            var spawnMessage = count == 1
                ? $"Spawned {spawnLabel} {entry.Name} at player{healthMessage}."
                : $"Spawned {spawnedCount} x {spawnLabel} {entry.Name} " +
                  $"at player{healthMessage}.";
            Plugin.DebugLog($"[3B65.0] {spawnMessage}");
            report?.Invoke(spawnMessage);
        }

        private static Vector3 GetInitialSpawnPosition(
            Vector3 playerPosition,
            int instance,
            int count)
        {
            if (count <= 1)
            {
                return playerPosition;
            }

            var angle =
                (instance - 1) *
                Mathf.PI *
                2f /
                count;
            return playerPosition +
                new Vector3(
                    Mathf.Cos(angle) * InitialSpawnRingRadius,
                    Mathf.Sin(angle) * InitialSpawnRingRadius,
                    0f);
        }

        private void ConfigureBarrierEyeGroup(
            GameObject group,
            BarrierEyeVariant variant)
        {
            var barriers =
                group.GetComponentsInChildren<BarrierEnemy>(true);
            foreach (var barrier in barriers)
            {
                if (barrier == null ||
                    barrier.gameObject.name.StartsWith(
                        "Enemy Barrier Eye",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                barrier.gameObject.SetActive(false);
                Destroy(barrier.gameObject);
            }

            if (variant != BarrierEyeVariant.Dvd)
            {
                return;
            }

            var bounds = new Bounds(
                group.transform.position,
                new Vector3(16f, 9f, 0f));
            group
                .AddComponent<DvdBarrierEyeGroup>()
                .Initialize(bounds);
            Plugin.DebugLog(
                $"[3B65.0] Prepared formal-game DVD barrier group at " +
                $"{group.transform.position}; bounds=16x9.");
        }

        private void DestroySpawnedEnemies()
        {
            if (spawnedEnemyRoot != null)
            {
                Destroy(spawnedEnemyRoot);
                spawnedEnemyRoot = null;
            }

            foreach (var handle in spawnedEnemyAssetHandles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            spawnedEnemyAssetHandles.Clear();
        }

        private void OnDestroy()
        {
            DestroyMenu();
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
