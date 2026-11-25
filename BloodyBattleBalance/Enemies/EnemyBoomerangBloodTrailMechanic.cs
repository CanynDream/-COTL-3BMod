using BloodyBattleBalance.GameModes;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyBoomerangBloodTrailMechanic
    {
        private const string BloodVisualPrefabPath =
            "Assets/Prefabs/Enemies/Misc/Goop Blood.prefab";
        internal const float SpawnIntervalSeconds = 0.20f;
        internal const float MinimumSpawnDistance = 0.40f;
        private const float PuddleLifetimeSeconds = 4f;
        private const float PuddleScale = 1.10f;

        private static readonly AccessTools.FieldRef<
            EnemyBoomerangHopper,
            Projectile> CurrentBoomerang =
                AccessTools.FieldRefAccess<
                    EnemyBoomerangHopper,
                    Projectile>(
                        "currentBoomerang");

        private static readonly AccessTools.FieldRef<
            TrapPoison,
            bool> PoisonIsDespawning =
                AccessTools.FieldRefAccess<TrapPoison, bool>(
                    "isDespawning");

        private static readonly List<EnemyBoomerangBloodTrail> ActiveTrails =
            new List<EnemyBoomerangBloodTrail>(8);
        private static readonly List<EnemyBoomerangBloodPuddle> ActivePuddles =
            new List<EnemyBoomerangBloodPuddle>(64);
        private static readonly HashSet<string> TraceOnceKeys =
            new HashSet<string>();

        private static AsyncOperationHandle<GameObject> bloodVisualHandle;
        private static GameObject bloodVisualTemplate;
        private static bool bloodVisualLoadStarted;
        private static bool poisonPoolLoadStarted;
        private static bool shuttingDown;
        private static Action<TrapPoison> despawnPoison;

        internal static void Initialize()
        {
            shuttingDown = false;
            EnsureSharedBloodPoolAssets();
            try
            {
                despawnPoison = AccessTools
                    .Method(typeof(TrapPoison), "DespawnPoison")
                    .CreateDelegate(typeof(Action<TrapPoison>)) as
                    Action<TrapPoison>;
            }
            catch (Exception exception)
            {
                despawnPoison = null;
                Plugin.Log?.LogError(
                    "[3B71.1] Could not resolve TrapPoison cleanup: " +
                    exception);
            }

            Plugin.DebugLog(
                "[3B71.1] Boomerang blood trail armed: " +
                $"interval={SpawnIntervalSeconds:F2}s, " +
                $"lifetime={PuddleLifetimeSeconds:F2}s, " +
                $"scale={PuddleScale:F2}.");
            Plugin.Log?.LogInfo(
                "[3B71.1-DIAG] initialize: " +
                $"activeMode={BloodyBattleDifficulty.IsEnabled}, " +
                $"trapPool={(TrapPoison.trapPoisonGO != null)}, " +
                $"bloodTemplate={(bloodVisualTemplate != null)}, " +
                $"despawnHook={(despawnPoison != null)}.");
            Trace(
                "initialize: " +
                $"activeMode={BloodyBattleDifficulty.IsEnabled}, " +
                $"trapPool={(TrapPoison.trapPoisonGO != null)}, " +
                $"bloodTemplate={(bloodVisualTemplate != null)}, " +
                $"despawnHook={(despawnPoison != null)}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                StopAndCleanupAll();
            }
        }

        internal static void Shutdown()
        {
            StopAndCleanupAll();
            shuttingDown = true;
            bloodVisualTemplate = null;
            bloodVisualLoadStarted = false;
            poisonPoolLoadStarted = false;
            if (bloodVisualHandle.IsValid())
            {
                Addressables.Release(bloodVisualHandle);
            }
            bloodVisualHandle = default(AsyncOperationHandle<GameObject>);
        }

        private static void LoadBloodVisual()
        {
            if (bloodVisualLoadStarted ||
                bloodVisualTemplate != null)
            {
                return;
            }

            try
            {
                bloodVisualLoadStarted = true;
                bloodVisualHandle =
                    Addressables.LoadAssetAsync<GameObject>(
                        BloodVisualPrefabPath);
                bloodVisualHandle.Completed += OnBloodVisualLoaded;
            }
            catch (Exception exception)
            {
                bloodVisualLoadStarted = false;
                Plugin.Log?.LogError(
                    "[3B71.1] Could not start blood visual load: " +
                    exception);
            }
        }

        private static void EnsurePoisonPool()
        {
            if (poisonPoolLoadStarted ||
                TrapPoison.trapPoisonGO != null)
            {
                return;
            }

            try
            {
                poisonPoolLoadStarted = true;
                TrapPoison.Preload(32, false);
            }
            catch (Exception exception)
            {
                poisonPoolLoadStarted = false;
                Plugin.Log?.LogError(
                    "[3B71.1] Could not preload TrapPoison: " +
                    exception);
            }
        }

        private static void OnBloodVisualLoaded(
            AsyncOperationHandle<GameObject> handle)
        {
            if (shuttingDown)
            {
                return;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                Plugin.Log?.LogError(
                    "[3B71.1] Could not load blood visual template " +
                    $"{BloodVisualPrefabPath}.");
                bloodVisualLoadStarted = false;
                return;
            }

            bloodVisualTemplate = handle.Result;
            Plugin.DebugLog(
                "[3B71.1] Blood visual template loaded.");
            Trace("blood template loaded.");
        }

        internal static void Configure(
            EnemyBoomerangHopper owner,
            Projectile projectile)
        {
            if (!BloodyBattleDifficulty.IsEnabled ||
                owner == null ||
                projectile == null)
            {
                TraceGate(
                    "configure-rejected",
                    "configure rejected: " +
                    $"activeMode={BloodyBattleDifficulty.IsEnabled}, " +
                    $"owner={(owner != null)}, " +
                    $"projectile={(projectile != null)}.");
                return;
            }

            EnsurePoisonPool();
            LoadBloodVisual();
            Trace(
                "configure accepted: " +
                $"owner={owner.name}, projectile={projectile.name}, " +
                $"trapPool={(TrapPoison.trapPoisonGO != null)}, " +
                $"bloodTemplate={(bloodVisualTemplate != null)}.");
            var trail = projectile.GetComponent<
                EnemyBoomerangBloodTrail>();
            if (trail == null)
            {
                trail = projectile.gameObject.AddComponent<
                    EnemyBoomerangBloodTrail>();
            }

            trail.Configure(owner, projectile);
        }

        internal static void RegisterTrail(
            EnemyBoomerangBloodTrail trail)
        {
            if (trail != null && !ActiveTrails.Contains(trail))
            {
                ActiveTrails.Add(trail);
            }
        }

        internal static void UnregisterTrail(
            EnemyBoomerangBloodTrail trail)
        {
            ActiveTrails.Remove(trail);
        }

        internal static void RegisterPuddle(
            EnemyBoomerangBloodPuddle puddle)
        {
            if (puddle != null && !ActivePuddles.Contains(puddle))
            {
                ActivePuddles.Add(puddle);
            }
        }

        internal static void UnregisterPuddle(
            EnemyBoomerangBloodPuddle puddle)
        {
            ActivePuddles.Remove(puddle);
        }

        internal static bool CanSpawn()
        {
            return !shuttingDown &&
                BloodyBattleDifficulty.IsEnabled &&
                bloodVisualTemplate != null &&
                TrapPoison.trapPoisonGO != null;
        }

        internal static void EnsureSharedBloodPoolAssets()
        {
            EnsurePoisonPool();
            LoadBloodVisual();
        }

        internal static bool SpawnPuddle(
            Vector3 position,
            Transform parent)
        {
            return SpawnSharedBloodPool(
                position,
                parent,
                "boomerang");
        }

        internal static bool SpawnSharedBloodPool(
            Vector3 position,
            Transform parent,
            string source)
        {
            return SpawnSharedBloodPool(
                position,
                parent,
                source,
                true);
        }

        internal static bool SpawnSharedBloodPool(
            Vector3 position,
            Transform parent,
            string source,
            bool requireWalkableArea)
        {
            GameObject ignored;
            return TrySpawnSharedBloodPool(
                position,
                parent,
                source,
                requireWalkableArea,
                PuddleLifetimeSeconds,
                PuddleScale,
                out ignored);
        }

        internal static bool SpawnPersistentSharedBloodPool(
            Vector3 position,
            Transform parent,
            string source,
            float scale,
            out GameObject spawnedRoot)
        {
            return TrySpawnSharedBloodPool(
                position,
                parent,
                source,
                true,
                float.MaxValue,
                scale,
                out spawnedRoot);
        }

        internal static bool DespawnPersistentSharedBloodPool(
            GameObject root,
            string source)
        {
            if (root == null)
            {
                return false;
            }

            var poison = root.GetComponent<TrapPoison>();
            if (poison == null)
            {
                root.Recycle();
                return false;
            }

            if (poison.collider != null)
            {
                poison.collider.enabled = false;
            }
            if (!PoisonIsDespawning(poison) &&
                despawnPoison != null)
            {
                despawnPoison(poison);
            }

            var puddle = root.GetComponent<
                EnemyBoomerangBloodPuddle>();
            if (puddle != null)
            {
                puddle.BeginDespawnCleanup(
                    poison.despawnDuration);
            }
            else
            {
                root.Recycle();
                return false;
            }

            Trace(
                "persistent blood pool despawn started: " +
                $"source={source}, " +
                $"poolId={root.GetInstanceID()}, " +
                $"duration={poison.despawnDuration:F2}s.");
            return true;
        }

        private static bool TrySpawnSharedBloodPool(
            Vector3 position,
            Transform parent,
            string source,
            bool requireWalkableArea,
            float lifetime,
            float scale,
            out GameObject spawnedRoot)
        {
            spawnedRoot = null;
            if (shuttingDown)
            {
                TraceGate("spawn-shutdown", "spawn blocked: shutting down.");
                return false;
            }
            if (!BloodyBattleDifficulty.IsEnabled)
            {
                TraceGate(
                    "spawn-mode-off",
                    "spawn blocked: active mode off.");
                return false;
            }
            if (parent == null)
            {
                TraceGate(
                    "spawn-parent-null",
                    "spawn blocked: projectile parent is null.");
                return false;
            }
            if (bloodVisualTemplate == null)
            {
                TraceGate(
                    "spawn-template-null",
                    "spawn blocked: Goop Blood template not loaded.");
                return false;
            }
            if (TrapPoison.trapPoisonGO == null)
            {
                TraceGate(
                    "spawn-trap-pool-null",
                    "spawn blocked: TrapPoison pool not loaded.");
                return false;
            }
            if (!CanSpawn())
            {
                return false;
            }

            position.z = 0f;
            if (requireWalkableArea &&
                TestRoom.TestRoomController.IsInTestRoom)
            {
                Bounds testRoomBounds;
                if (TestRoom.TestRoomController.TryGetWalkableBounds(
                        out testRoomBounds) &&
                    !testRoomBounds.Contains(position))
                {
                    TraceGate(
                        "spawn-outside-test-room-bounds",
                        "spawn blocked: position outside test-room bounds.");
                    return false;
                }
            }
            else if (requireWalkableArea)
            {
                Vector3 ignored;
                if (BiomeGenerator.Instance == null ||
                    BiomeGenerator.Instance.CurrentRoom == null ||
                    !BiomeGenerator.PointWithinIsland(
                        position,
                        out ignored,
                        true))
                {
                    TraceGate(
                        "spawn-outside-island",
                        "spawn blocked: position outside island or room is null.");
                    return false;
                }
            }

            var spawned = ObjectPool.Spawn(
                TrapPoison.trapPoisonGO,
                parent,
                position,
                Quaternion.identity,
                true,
                true);
            if (spawned == null)
            {
                TraceGate(
                    "spawn-pool-null",
                    "spawn blocked: ObjectPool returned null.");
                return false;
            }

            spawned.transform.position = position;
            spawnedRoot = spawned;
            var poison = spawned.GetComponent<TrapPoison>();
            var bloodVisual = FindBloodVisual(
                bloodVisualTemplate);
            if (poison == null || bloodVisual == null)
            {
                TraceGate(
                    "spawn-components-missing",
                    "spawn failed: " +
                    $"poison={(poison != null)}, " +
                    $"bloodVisual={(bloodVisual != null)}.");
                spawned.Recycle();
                spawnedRoot = null;
                return false;
            }

            var puddle = spawned.GetComponent<
                EnemyBoomerangBloodPuddle>();
            if (puddle == null)
            {
                puddle = spawned.AddComponent<
                    EnemyBoomerangBloodPuddle>();
            }
            puddle.Configure(poison, bloodVisual);
            poison.lifetime = lifetime;
            poison.transform.localScale =
                Vector3.one * scale;
            TraceGate(
                "spawn-success-" + source,
                "first shared blood puddle spawned: " +
                $"source={source}, " +
                $"position={position}, " +
                $"lifetime={PuddleLifeTimeLabel(lifetime)}, " +
                $"scale={scale:F2}.");
            return true;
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
                        "3b71.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private static void TraceGate(
            string key,
            string message)
        {
            if (TraceOnceKeys.Add(key))
            {
                Trace(message);
            }
        }

        private static string PuddleLifeTimeLabel(
            float lifetime)
        {
            return lifetime >= float.MaxValue
                ? "persistent"
                : $"{lifetime:F2}s";
        }

        private static Transform FindBloodVisual(
            GameObject template)
        {
            if (template == null)
            {
                return null;
            }

            var component = template.GetComponent<GoopBlood>();
            if (component != null && component.graphics != null)
            {
                return component.graphics;
            }

            return template.transform.Find("Graphics");
        }

        private static void StopAndCleanupAll()
        {
            var trails = new List<EnemyBoomerangBloodTrail>(
                ActiveTrails);
            for (var index = 0; index < trails.Count; index++)
            {
                if (trails[index] != null)
                {
                    trails[index].StopTrail();
                }
            }

            var puddles = new List<EnemyBoomerangBloodPuddle>(
                ActivePuddles);
            for (var index = 0; index < puddles.Count; index++)
            {
                var puddle = puddles[index];
                if (puddle == null)
                {
                    continue;
                }

                var poison = puddle.Poison;
                puddle.CleanupNow();
                if (poison == null)
                {
                    continue;
                }

                poison.collider.enabled = false;
                if (!PoisonIsDespawning(poison) &&
                    despawnPoison != null)
                {
                    despawnPoison(poison);
                }
            }

            ActiveTrails.Clear();
            ActivePuddles.Clear();
        }

        [HarmonyPatch(
            typeof(EnemyBoomerangHopper),
            "ThrowBoomerang")]
        private static class ThrowBoomerangPatch
        {
            private static void Prefix(
                EnemyBoomerangHopper __instance)
            {
                EnemyBoomerangBloodTrailMechanic.Trace(
                    "ThrowBoomerang prefix entered: " +
                    $"enemy={__instance?.name}, " +
                    $"activeMode={BloodyBattleDifficulty.IsEnabled}.");
            }

            private static void Postfix(
                EnemyBoomerangHopper __instance)
            {
                var projectile = CurrentBoomerang(__instance);
                EnemyBoomerangBloodTrailMechanic.Trace(
                    "ThrowBoomerang postfix: " +
                    $"enemy={__instance?.name}, " +
                    $"projectile={(projectile != null)}, " +
                    $"projectileName={projectile?.name}, " +
                    $"activeMode={BloodyBattleDifficulty.IsEnabled}.");
                Configure(
                    __instance,
                    projectile);
            }
        }

        [HarmonyPatch(
            typeof(EnemyBoomerangHopper),
            nameof(EnemyBoomerangHopper.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(
                EnemyBoomerangHopper __instance)
            {
                EnemyBoomerangBloodTrailMechanic.Trace(
                    "target OnEnable: " +
                    $"enemy={__instance?.name}, " +
                    $"activeMode={BloodyBattleDifficulty.IsEnabled}.");
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyBoomerangBloodTrail : MonoBehaviour
    {
        private EnemyBoomerangHopper owner;
        private Projectile projectile;
        private float spawnTimer;
        private Vector3 lastSpawnPosition;
        private bool active;
        private bool listeningForDestroy;
        private bool loggedFirstUpdate;
        private bool loggedMovementGate;

        internal void Configure(
            EnemyBoomerangHopper trailOwner,
            Projectile trailProjectile)
        {
            StopListeningForProjectileDestroy();
            owner = trailOwner;
            projectile = trailProjectile;
            spawnTimer = 0f;
            lastSpawnPosition = projectile != null
                ? projectile.transform.position
                : Vector3.zero;
            active =
                BloodyBattleDifficulty.IsEnabled &&
                owner != null &&
                projectile != null;

            if (active)
            {
                StartListeningForProjectileDestroy();
                EnemyBoomerangBloodTrailMechanic.RegisterTrail(this);
                EnemyBoomerangBloodTrailMechanic.Trace(
                    "trail attached and active: " +
                    $"owner={owner.name}, projectile={projectile.name}.");
                Plugin.DebugLog(
                    "[3B71.1] Blood trail attached: " +
                    $"owner={owner.name}, " +
                    $"projectile={projectile.name}.");
            }
        }

        private void Update()
        {
            if (!active ||
                !BloodyBattleDifficulty.IsEnabled ||
                projectile == null)
            {
                return;
            }

            if (!loggedFirstUpdate)
            {
                loggedFirstUpdate = true;
                EnemyBoomerangBloodTrailMechanic.Trace(
                    "trail Update running: " +
                    $"projectile={projectile.name}, " +
                    $"position={projectile.transform.position}, " +
                    $"parent={(projectile.transform.parent != null)}.");
            }

            spawnTimer += Time.deltaTime;
            if (spawnTimer <
                EnemyBoomerangBloodTrailMechanic
                    .SpawnIntervalSeconds)
            {
                return;
            }

            spawnTimer = 0f;
            var position = projectile.transform.position;
            if (Vector3.Distance(
                    position,
                    lastSpawnPosition) <
                EnemyBoomerangBloodTrailMechanic
                    .MinimumSpawnDistance)
            {
                if (!loggedMovementGate)
                {
                    loggedMovementGate = true;
                    EnemyBoomerangBloodTrailMechanic.Trace(
                        "spawn waiting for movement: " +
                        $"distance={Vector3.Distance(position, lastSpawnPosition):F3}, " +
                        $"required={EnemyBoomerangBloodTrailMechanic.MinimumSpawnDistance:F2}.");
                }
                return;
            }

            if (EnemyBoomerangBloodTrailMechanic.SpawnPuddle(
                    position,
                    projectile.transform.parent))
            {
                lastSpawnPosition = position;
            }
        }

        internal void StopTrail()
        {
            active = false;
            spawnTimer = 0f;
            StopListeningForProjectileDestroy();
            EnemyBoomerangBloodTrailMechanic.UnregisterTrail(this);
        }

        private void StartListeningForProjectileDestroy()
        {
            if (listeningForDestroy || projectile == null)
            {
                return;
            }

            projectile.OnDestroyProjectile.AddListener(
                OnProjectileDestroyed);
            listeningForDestroy = true;
        }

        private void StopListeningForProjectileDestroy()
        {
            if (!listeningForDestroy || projectile == null)
            {
                listeningForDestroy = false;
                return;
            }

            projectile.OnDestroyProjectile.RemoveListener(
                OnProjectileDestroyed);
            listeningForDestroy = false;
        }

        private void OnProjectileDestroyed()
        {
            EnemyBoomerangBloodTrailMechanic.Trace(
                "projectile destroy event: trail stopping.");
            StopTrail();
        }

        private void OnDisable()
        {
            StopTrail();
        }

        private void OnDestroy()
        {
            StopTrail();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyBoomerangBloodPuddle : MonoBehaviour
    {
        private TrapPoison poison;
        private Transform originalGraphic;
        private GameObject nativePuddle;
        private GameObject nativeGoop;
        private bool originalPuddleActive;
        private bool originalGoopActive;
        private GameObject bloodVisual;
        private Vector3 originalRootScale;
        private float originalLifetime;
        private bool configured;
        private Coroutine despawnCleanupRoutine;

        internal TrapPoison Poison
        {
            get { return poison; }
        }

        internal void Configure(
            TrapPoison targetPoison,
            Transform bloodVisualSource)
        {
            CleanupNow();
            poison = targetPoison;
            if (poison == null || bloodVisualSource == null)
            {
                return;
            }

            originalGraphic = poison.graphic;
            originalRootScale = poison.transform.localScale;
            originalLifetime = poison.lifetime;
            var puddleTransform =
                poison.transform.Find("Puddle");
            var goopTransform =
                poison.transform.Find("Goop");
            nativePuddle = puddleTransform != null
                ? puddleTransform.gameObject
                : null;
            nativeGoop = goopTransform != null
                ? goopTransform.gameObject
                : null;
            originalPuddleActive =
                nativePuddle != null &&
                nativePuddle.activeSelf;
            originalGoopActive =
                nativeGoop != null &&
                nativeGoop.activeSelf;

            if (nativePuddle != null)
            {
                nativePuddle.SetActive(false);
            }
            if (nativeGoop != null)
            {
                nativeGoop.SetActive(false);
            }

            bloodVisual = UnityEngine.Object.Instantiate(
                bloodVisualSource.gameObject,
                poison.transform,
                false);
            bloodVisual.name = "3B71.1 Blood Visual";
            bloodVisual.transform.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    UnityEngine.Random.Range(0f, 360f));

            var particles =
                bloodVisual.GetComponentsInChildren<
                    ParticleSystem>(true);
            for (var index = 0;
                 index < particles.Length;
                 index++)
            {
                particles[index].Play(true);
            }

            poison.graphic = bloodVisual.transform;
            configured = true;
            EnemyBoomerangBloodTrailMechanic.RegisterPuddle(this);
        }

        internal void CleanupNow()
        {
            EnemyBoomerangBloodTrailMechanic.UnregisterPuddle(this);
            if (bloodVisual != null)
            {
                bloodVisual.SetActive(false);
                UnityEngine.Object.Destroy(bloodVisual);
                bloodVisual = null;
            }

            if (poison != null)
            {
                poison.graphic = originalGraphic;
                poison.lifetime = originalLifetime;
                poison.transform.localScale = originalRootScale;
            }
            if (nativePuddle != null)
            {
                nativePuddle.SetActive(originalPuddleActive);
            }
            if (nativeGoop != null)
            {
                nativeGoop.SetActive(originalGoopActive);
            }

            configured = false;
        }

        internal void BeginDespawnCleanup(float delay)
        {
            if (despawnCleanupRoutine != null)
            {
                StopCoroutine(despawnCleanupRoutine);
            }
            despawnCleanupRoutine =
                StartCoroutine(
                    DespawnCleanupRoutine(delay));
        }

        private IEnumerator DespawnCleanupRoutine(
            float delay)
        {
            yield return new WaitForSeconds(delay);
            despawnCleanupRoutine = null;
            if (gameObject != null &&
                gameObject.activeSelf)
            {
                gameObject.Recycle();
            }
        }

        private void OnDisable()
        {
            despawnCleanupRoutine = null;
            if (configured)
            {
                CleanupNow();
            }
        }

        private void OnDestroy()
        {
            despawnCleanupRoutine = null;
            if (configured)
            {
                CleanupNow();
            }
        }
    }
}
