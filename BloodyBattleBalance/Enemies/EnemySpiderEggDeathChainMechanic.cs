using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine.Unity;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderEggDeathChainMechanic
    {
        internal const float MinimumHatchSeconds = 3f;
        internal const float MaximumHatchSeconds = 7f;
        internal const float HatchHealthFloor = 8f;
        internal const float HatchHealthCeiling = 32f;

        private const string NativeEggSourcePrefabAddress =
            "7754119c0e64245479fc392c678c3a94";
        internal const string NativeEggChildName =
            "Spine GameObject (BreakableSpiderEgg)";

        private sealed class NextStage
        {
            internal NextStage(
                int sourceIndex,
                string sourceName,
                int nextIndex,
                string nextName,
                string nextAddress)
            {
                SourceIndex = sourceIndex;
                SourceName = sourceName;
                NextIndex = nextIndex;
                NextName = nextName;
                NextAddress = nextAddress;
            }

            internal int SourceIndex { get; }
            internal string SourceName { get; }
            internal int NextIndex { get; }
            internal string NextName { get; }
            internal string NextAddress { get; }
        }

        private sealed class DeathClaim
        {
        }

        private static readonly Dictionary<string, NextStage> Stages =
            new Dictionary<string, NextStage>(StringComparer.Ordinal)
            {
                {
                    "Enemy Dash Spider Big",
                    new NextStage(
                        97,
                        "Enemy Dash Spider Big",
                        98,
                        "Enemy Dash Spider Medium",
                        "03e02ff75816b874f9ab23619eb96cfb")
                },
                {
                    "Enemy Dash Spider Medium",
                    new NextStage(
                        98,
                        "Enemy Dash Spider Medium",
                        99,
                        "Enemy Dash Spider Small",
                        "e740eaac560ef7d4d860871a2a913cd1")
                },
                {
                    "Enemy Jump Spider Big",
                    new NextStage(
                        101,
                        "Enemy Jump Spider Big",
                        102,
                        "Enemy Jump Spider Medium",
                        "bc393b14ea1d3ec4fa650ebfa6fdddfa")
                },
                {
                    "Enemy Jump Spider Medium",
                    new NextStage(
                        102,
                        "Enemy Jump Spider Medium",
                        103,
                        "Enemy Jump Spider Small",
                        "20c54c1a21841d749b6c32e5eb7ad25d")
                },
                {
                    "Enemy Scorpion Shooter Big",
                    new NextStage(
                        104,
                        "Enemy Scorpion Shooter Big",
                        105,
                        "Enemy Scorpion Shooter Medium",
                        "dc1511ad0d720c34a8859040a3d1b023")
                }
            };

        private static readonly Dictionary<
            string,
            AsyncOperationHandle<GameObject>> PrefabHandles =
                new Dictionary<string, AsyncOperationHandle<GameObject>>(
                    StringComparer.Ordinal);

        private static readonly ConditionalWeakTable<Health, DeathClaim>
            DeathClaims =
                new ConditionalWeakTable<Health, DeathClaim>();

        private static readonly HashSet<SpiderEggHatchEntity> ActiveEggs =
            new HashSet<SpiderEggHatchEntity>();

        private static AsyncOperationHandle<GameObject>
            nativeEggSourceHandle;
        private static bool initialized;
        private static bool preloadStarted;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static float CalculateHatchDuration(
            float nextMaxHealth)
        {
            if (float.IsNaN(nextMaxHealth) ||
                float.IsInfinity(nextMaxHealth))
            {
                nextMaxHealth = HatchHealthFloor;
            }

            var healthProgress = Mathf.Clamp01(
                (nextMaxHealth - HatchHealthFloor) /
                (HatchHealthCeiling - HatchHealthFloor));
            return Mathf.Lerp(
                MinimumHatchSeconds,
                MaximumHatchSeconds,
                Mathf.Sqrt(healthProgress));
        }

        internal static void Initialize()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            Health.OnDieAny -= OnAnyHealthDied;
            Health.OnDieAny += OnAnyHealthDied;
            if (IsEnabled)
            {
                PreloadAssets();
            }

            Plugin.DebugLog(
                "[3B46.0] Spider death egg chain armed: " +
                "97->98->99, 101->102->103, 104->105, " +
                $"hatch={MinimumHatchSeconds:F1}-" +
                $"{MaximumHatchSeconds:F1}s by next-stage HP, " +
                "hp=50% of next stage.");
        }

        internal static void Shutdown()
        {
            if (!initialized)
            {
                return;
            }

            initialized = false;
            Health.OnDieAny -= OnAnyHealthDied;
            DestroyActiveEggs("mechanic shutdown");
            ReleaseAssets();
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                DestroyActiveEggs("difficulty disabled");
                return;
            }

            if (initialized)
            {
                PreloadAssets();
            }
        }

        internal static bool TryGetNextStage(
            string rawName,
            out int sourceIndex,
            out string sourceName,
            out int nextIndex,
            out string nextName,
            out string nextAddress)
        {
            sourceIndex = 0;
            sourceName = string.Empty;
            nextIndex = 0;
            nextName = string.Empty;
            nextAddress = string.Empty;

            NextStage stage;
            if (!Stages.TryGetValue(
                    NormalizeTargetName(rawName),
                    out stage))
            {
                return false;
            }

            sourceIndex = stage.SourceIndex;
            sourceName = stage.SourceName;
            nextIndex = stage.NextIndex;
            nextName = stage.NextName;
            nextAddress = stage.NextAddress;
            return true;
        }

        internal static bool TryGetPrefabHandle(
            string address,
            out AsyncOperationHandle<GameObject> handle)
        {
            return PrefabHandles.TryGetValue(address, out handle);
        }

        internal static AsyncOperationHandle<GameObject>
            GetNativeEggSourceHandle()
        {
            return nativeEggSourceHandle;
        }

        internal static void RegisterEgg(SpiderEggHatchEntity egg)
        {
            if (egg != null)
            {
                ActiveEggs.Add(egg);
            }
        }

        internal static void UnregisterEgg(SpiderEggHatchEntity egg)
        {
            if (egg != null)
            {
                ActiveEggs.Remove(egg);
            }
        }

        private static void PreloadAssets()
        {
            if (preloadStarted)
            {
                return;
            }

            preloadStarted = true;
            foreach (var stage in Stages.Values)
            {
                if (!PrefabHandles.ContainsKey(stage.NextAddress))
                {
                    PrefabHandles[stage.NextAddress] =
                        Addressables.LoadAssetAsync<GameObject>(
                            stage.NextAddress);
                }
            }

            nativeEggSourceHandle =
                Addressables.LoadAssetAsync<GameObject>(
                    NativeEggSourcePrefabAddress);
        }

        private static void ReleaseAssets()
        {
            foreach (var handle in PrefabHandles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            PrefabHandles.Clear();
            if (nativeEggSourceHandle.IsValid())
            {
                Addressables.Release(nativeEggSourceHandle);
            }

            nativeEggSourceHandle =
                default(AsyncOperationHandle<GameObject>);
            preloadStarted = false;
        }

        private static void DestroyActiveEggs(string reason)
        {
            if (ActiveEggs.Count == 0)
            {
                return;
            }

            var eggs =
                new SpiderEggHatchEntity[ActiveEggs.Count];
            ActiveEggs.CopyTo(eggs);
            foreach (var egg in eggs)
            {
                if (egg != null)
                {
                    egg.CancelAndDestroy(reason);
                }
            }

            ActiveEggs.Clear();
        }

        private static void OnAnyHealthDied(Health victim)
        {
            if (!initialized ||
                !IsEnabled ||
                victim == null ||
                victim.gameObject == null)
            {
                return;
            }

            int sourceIndex;
            string sourceName;
            int nextIndex;
            string nextName;
            string nextAddress;
            if (!TryGetNextStage(
                    victim.gameObject.name,
                    out sourceIndex,
                    out sourceName,
                    out nextIndex,
                    out nextName,
                    out nextAddress))
            {
                return;
            }

            if (!ClaimDeath(victim))
            {
                return;
            }

            PreloadAssets();

            var spawnParent = victim.transform.parent;
            var spawnPosition = victim.transform.position;
            var sourceLayer = victim.gameObject.layer;
            var sourceRenderer = FindPrimaryRenderer(victim);
            var sortingLayerId = sourceRenderer != null
                ? sourceRenderer.sortingLayerID
                : 0;
            var sortingOrder = sourceRenderer != null
                ? sourceRenderer.sortingOrder
                : 0;

            var eggObject = new GameObject(
                $"[3B46.0] Egg -> #{nextIndex} {nextName}");
            eggObject.transform.SetParent(spawnParent, false);
            eggObject.transform.position = spawnPosition;
            eggObject.transform.rotation = Quaternion.identity;
            eggObject.layer = sourceLayer;

            var egg =
                eggObject.AddComponent<SpiderEggHatchEntity>();
            egg.Initialize(
                sourceIndex,
                sourceName,
                nextIndex,
                nextName,
                nextAddress,
                spawnPosition,
                sourceLayer,
                sortingLayerId,
                sortingOrder);

            Plugin.DebugLog(
                "[3B46.0] Spider death egg spawned: " +
                $"{sourceIndex} {sourceName} -> " +
                $"{nextIndex} {nextName}, position={spawnPosition}.");
        }

        private static bool ClaimDeath(Health victim)
        {
            DeathClaim existing;
            if (DeathClaims.TryGetValue(victim, out existing))
            {
                return false;
            }

            DeathClaims.Add(victim, new DeathClaim());
            return true;
        }

        private static void ResetDeathClaim(Health victim)
        {
            if (victim != null)
            {
                DeathClaims.Remove(victim);
            }
        }

        private static MeshRenderer FindPrimaryRenderer(Health victim)
        {
            var animation =
                victim.GetComponentInChildren<SkeletonAnimation>(true);
            if (animation != null)
            {
                var renderer = animation.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    return renderer;
                }
            }

            return victim.GetComponentInChildren<MeshRenderer>(true);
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
                    int parsed;
                    if (slash > 0 &&
                        slash < countText.Length - 1 &&
                        int.TryParse(
                            countText.Substring(0, slash),
                            out parsed) &&
                        int.TryParse(
                            countText.Substring(slash + 1),
                            out parsed))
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
            nameof(EnemySpider.OnEnable))]
        private static class EnemySpiderOnEnablePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                if (__instance != null)
                {
                    ResetDeathClaim(__instance.health);
                }
            }
        }
    }

    internal sealed class SpiderEggHatchEntity : MonoBehaviour
    {
        private const float SpawnVulnerabilityGraceSeconds = 0.15f;
        private static readonly AccessTools.FieldRef<
            BreakableSpiderNest,
            GameObject> NativeSpawnParticle =
                AccessTools.FieldRefAccess<BreakableSpiderNest, GameObject>(
                    "spawnParticle");
        private static readonly AccessTools.FieldRef<
            BreakableSpiderNest,
            string> NativeSpawnAnimation =
                AccessTools.FieldRefAccess<BreakableSpiderNest, string>(
                    "spawnAnimation");
        private static readonly System.Reflection.MethodInfo
            NativeBreakParticlesOnDie =
                AccessTools.Method(
                    typeof(SpawnParticlesOnDeath),
                    "OnDie");

        private Health health;
        private CircleCollider2D eggCollider;
        private ShowHPBar healthBar;
        private GameObject nativeEggVisual;
        private SkeletonAnimation nativeEggAnimation;
        private BreakableSpiderNest nativeNest;
        private SpawnParticlesOnDeath nativeBreakParticles;
        private EnemySpiderEggHatchCountdownDisplay hatchCountdown;
        private GameObject hiddenEnemy;
        private int sourceIndex;
        private string sourceName;
        private int nextIndex;
        private string nextName;
        private string nextAddress;
        private Vector3 spawnPosition;
        private int sourceLayer;
        private int sortingLayerId;
        private int sortingOrder;
        private float elapsed;
        private float hatchDuration;
        private float vulnerabilityGraceRemaining;
        private string incubationAnimationName;
        private bool prepared;
        private bool completed;

        internal void Initialize(
            int sourceIndexValue,
            string sourceNameValue,
            int nextIndexValue,
            string nextNameValue,
            string nextAddressValue,
            Vector3 spawnPositionValue,
            int sourceLayerValue,
            int sortingLayerIdValue,
            int sortingOrderValue)
        {
            sourceIndex = sourceIndexValue;
            sourceName = sourceNameValue;
            nextIndex = nextIndexValue;
            nextName = nextNameValue;
            nextAddress = nextAddressValue;
            spawnPosition = spawnPositionValue;
            sourceLayer = sourceLayerValue;
            sortingLayerId = sortingLayerIdValue;
            sortingOrder = sortingOrderValue;
            EnemySpiderEggDeathChainMechanic.RegisterEgg(this);
        }

        private void Start()
        {
            StartCoroutine(PrepareRoutine());
        }

        private IEnumerator PrepareRoutine()
        {
            AsyncOperationHandle<GameObject> prefabHandle;
            if (!EnemySpiderEggDeathChainMechanic.TryGetPrefabHandle(
                    nextAddress,
                    out prefabHandle))
            {
                FailPreparation("next-stage prefab handle is missing");
                yield break;
            }

            var eggSourceHandle =
                EnemySpiderEggDeathChainMechanic
                    .GetNativeEggSourceHandle();
            var timeout = Time.realtimeSinceStartup + 20f;
            while ((!prefabHandle.IsDone ||
                    !eggSourceHandle.IsDone) &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            if (!prefabHandle.IsDone ||
                prefabHandle.Status != AsyncOperationStatus.Succeeded ||
                prefabHandle.Result == null)
            {
                FailPreparation(
                    "next-stage prefab failed to load: " +
                    $"status={prefabHandle.Status}, " +
                    $"error={prefabHandle.OperationException}");
                yield break;
            }

            if (!eggSourceHandle.IsDone ||
                eggSourceHandle.Status != AsyncOperationStatus.Succeeded ||
                eggSourceHandle.Result == null)
            {
                FailPreparation(
                    "native spider egg source prefab failed to load: " +
                    $"status={eggSourceHandle.Status}, " +
                    $"error={eggSourceHandle.OperationException}");
                yield break;
            }

            hiddenEnemy = Instantiate(prefabHandle.Result);
            hiddenEnemy.name = prefabHandle.Result.name;
            hiddenEnemy.transform.position = spawnPosition;
            hiddenEnemy.SetActive(false);
            hiddenEnemy.transform.SetParent(transform.parent, true);
            hiddenEnemy.transform.position = spawnPosition;

            var nextHealth =
                hiddenEnemy.GetComponentInChildren<Health>(true);
            if (nextHealth == null)
            {
                FailPreparation("next-stage prefab has no Health");
                yield break;
            }

            var eggHealthValue = nextHealth.totalHP * 0.5f;
            if (eggHealthValue <= 0f)
            {
                FailPreparation(
                    $"next-stage initialized HP is invalid: " +
                    $"{nextHealth.totalHP:F2}");
                yield break;
            }

            hatchDuration =
                EnemySpiderEggDeathChainMechanic
                    .CalculateHatchDuration(nextHealth.totalHP);
            nativeEggVisual =
                ExtractNativeEggVisual(eggSourceHandle.Result);
            if (nativeEggVisual == null)
            {
                FailPreparation(
                    "native spider egg child was not found in source prefab");
                yield break;
            }

            ConfigureCollider(hiddenEnemy);
            ConfigureHealth(eggHealthValue);
            ConfigureHealthBar();
            StartIncubationAnimation();
            CreateHatchCountdown();
            vulnerabilityGraceRemaining =
                SpawnVulnerabilityGraceSeconds;
            Physics2D.SyncTransforms();
            prepared = true;

            Plugin.DebugLog(
                "[3B46.0] Spider egg ready: " +
                $"{sourceIndex} {sourceName} -> " +
                $"{nextIndex} {nextName}, " +
                $"eggHP={eggHealthValue:F2}, " +
                $"nextHP={nextHealth.totalHP:F2}, " +
                $"hatchIn={hatchDuration:F3}s.");
        }

        private void Update()
        {
            if (!prepared || completed)
            {
                return;
            }

            if (!BloodyBattleDifficulty.IsEnabled)
            {
                CancelAndDestroy("difficulty disabled");
                return;
            }

            if (vulnerabilityGraceRemaining > 0f)
            {
                vulnerabilityGraceRemaining -= Time.deltaTime;
                if (vulnerabilityGraceRemaining <= 0f &&
                    health != null)
                {
                    vulnerabilityGraceRemaining = 0f;
                    health.invincible = false;
                }
            }

            elapsed += Time.deltaTime;
            UpdateHatchCountdown();
            if (elapsed >= hatchDuration)
            {
                Hatch();
            }
        }

        private void Hatch()
        {
            if (completed || hiddenEnemy == null)
            {
                return;
            }

            completed = true;
            if (health != null)
            {
                health.OnDie -= OnEggDied;
                health.enabled = false;
            }

            FinishEggInteractions(false);
            hiddenEnemy.transform.position = spawnPosition;
            hiddenEnemy.SetActive(true);
            SpawnNativeHatchEffects(hiddenEnemy);
            hiddenEnemy = null;

            Plugin.DebugLog(
                "[3B46.0] Spider egg hatched: " +
                $"{sourceIndex} {sourceName} -> " +
                $"{nextIndex} {nextName}, elapsed={elapsed:F3}s, " +
                $"planned={hatchDuration:F3}s, " +
                $"incubationAnimation={incubationAnimationName ?? "none"}.");
            Destroy(gameObject);
        }

        private void OnEggDied(
            GameObject attacker,
            Vector3 attackLocation,
            Health victim,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            if (completed)
            {
                return;
            }

            completed = true;
            FinishEggInteractions(true);
            var breakEffectPlayed = SpawnNativeDeathParticles(
                attacker,
                attackLocation,
                victim,
                attackType,
                attackFlags);
            DestroyHiddenEnemy();

            if (breakEffectPlayed)
            {
                HideNativeEggVisual();
                Plugin.DebugLog(
                    "[3B46.0] Spider egg destroyed before hatch: " +
                    $"{sourceIndex} {sourceName} -> " +
                    $"{nextIndex} {nextName}, elapsed={elapsed:F3}s, " +
                    "effect=native-break-particles.");
                Destroy(gameObject);
                return;
            }

            float animationDuration;
            var animationName = PlayEggAnimation(
                out animationDuration,
                "break",
                "death",
                "destroy",
                "die");
            Plugin.DebugLog(
                "[3B46.0] Spider egg destroyed before hatch: " +
                $"{sourceIndex} {sourceName} -> " +
                $"{nextIndex} {nextName}, elapsed={elapsed:F3}s, " +
                $"animation={animationName ?? "none"}, " +
                $"animationDuration={animationDuration:F3}s.");
            StartCoroutine(
                DestroyAfterAnimation(
                    Mathf.Min(animationDuration, 0.20f)));
        }

        internal void CancelAndDestroy(string reason)
        {
            if (completed)
            {
                Destroy(gameObject);
                return;
            }

            completed = true;
            if (health != null)
            {
                health.OnDie -= OnEggDied;
                health.enabled = false;
            }

            DestroyHiddenEnemy();
            Plugin.DebugLog(
                "[3B46.0] Spider egg cancelled: " +
                $"{sourceIndex} {sourceName} -> " +
                $"{nextIndex} {nextName}, reason={reason}.");
            Destroy(gameObject);
        }

        private GameObject ExtractNativeEggVisual(
            GameObject sourcePrefab)
        {
            var staging = new GameObject(
                "[3B46.0] Native Egg Staging");
            staging.SetActive(false);
            try
            {
                var sourceInstance = Instantiate(
                    sourcePrefab,
                    staging.transform);
                var nests =
                    sourceInstance
                        .GetComponentsInChildren<BreakableSpiderNest>(
                            true);
                if (nests == null || nests.Length == 0)
                {
                    return null;
                }

                nativeNest = nests[0];
                var visualRoot = nativeNest.gameObject;
                Transform eggTransform = null;
                foreach (var candidate in
                         visualRoot.GetComponentsInChildren<Transform>(
                             true))
                {
                    if (candidate.name ==
                        EnemySpiderEggDeathChainMechanic
                            .NativeEggChildName)
                    {
                        eggTransform = candidate;
                        break;
                    }
                }

                if (eggTransform == null)
                {
                    return null;
                }

                nativeBreakParticles =
                    visualRoot.GetComponent<SpawnParticlesOnDeath>();
                foreach (var behaviour in
                         visualRoot.GetComponents<MonoBehaviour>())
                {
                    behaviour.enabled = false;
                }

                foreach (var collider in
                         visualRoot.GetComponents<Collider2D>())
                {
                    collider.enabled = false;
                }

                visualRoot.SetActive(false);
                visualRoot.transform.SetParent(transform, false);
                visualRoot.transform.localPosition = Vector3.zero;
                visualRoot.transform.localRotation = Quaternion.identity;
                visualRoot.transform.localScale = Vector3.one;

                nativeEggAnimation =
                    eggTransform.GetComponent<SkeletonAnimation>();
                if (nativeEggAnimation == null)
                {
                    return null;
                }

                nativeEggAnimation.ForceVisible = true;
                nativeEggAnimation.UseDeltaTime = true;
                foreach (var renderer in
                         visualRoot.GetComponentsInChildren<Renderer>(
                             true))
                {
                    renderer.sortingLayerID = sortingLayerId;
                    renderer.sortingOrder = sortingOrder;
                }

                visualRoot.SetActive(true);
                return visualRoot;
            }
            finally
            {
                Destroy(staging);
            }
        }

        private void SpawnNativeHatchEffects(GameObject enemyObject)
        {
            var spawnAnimation = nativeNest != null
                ? NativeSpawnAnimation(nativeNest)
                : string.Empty;
            if (!string.IsNullOrEmpty(spawnAnimation))
            {
                foreach (var animation in
                         enemyObject.GetComponentsInChildren<
                             SkeletonAnimation>(true))
                {
                    animation.AnimationState.SetAnimation(
                        0,
                        spawnAnimation,
                        false);
                    animation.AnimationState.AddAnimation(
                        0,
                        "idle",
                        true,
                        0f);
                    animation.Update(0f, true);
                }
            }

            var spawnParticle = nativeNest != null
                ? NativeSpawnParticle(nativeNest)
                : null;
            if (spawnParticle != null)
            {
                Instantiate(
                    spawnParticle,
                    spawnPosition,
                    Quaternion.identity);
            }

        }

        private bool SpawnNativeDeathParticles(
            GameObject attacker,
            Vector3 attackLocation,
            Health victim,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            if (nativeBreakParticles == null ||
                NativeBreakParticlesOnDie == null)
            {
                return false;
            }

            try
            {
                NativeBreakParticlesOnDie.Invoke(
                    nativeBreakParticles,
                    new object[]
                    {
                        attacker,
                        attackLocation,
                        victim,
                        attackType,
                        attackFlags
                    });
                return true;
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "[3B46.0] Could not play native egg break " +
                    $"particles: {exception}");
                return false;
            }
        }

        private void HideNativeEggVisual()
        {
            if (nativeEggVisual == null)
            {
                return;
            }

            foreach (var renderer in
                     nativeEggVisual.GetComponentsInChildren<Renderer>(
                         true))
            {
                renderer.enabled = false;
            }
        }

        private void FinishEggInteractions(bool healthDied)
        {
            DestroyHatchCountdown();
            if (eggCollider != null)
            {
                eggCollider.enabled = false;
            }

            if (healthBar == null)
            {
                return;
            }

            if (!healthDied)
            {
                healthBar.DestroyHPBar();
            }

            healthBar.enabled = false;
        }

        private void StartIncubationAnimation()
        {
            if (nativeEggAnimation == null ||
                nativeEggAnimation.AnimationState == null)
            {
                incubationAnimationName = null;
                return;
            }

            float duration;
            incubationAnimationName = FindEggAnimation(
                out duration,
                "break",
                "idle");
            if (string.IsNullOrEmpty(incubationAnimationName))
            {
                incubationAnimationName =
                    nativeEggAnimation.AnimationName;
            }

            if (string.IsNullOrEmpty(incubationAnimationName))
            {
                return;
            }

            nativeEggAnimation.timeScale = 1f;
            nativeEggAnimation.loop = true;
            nativeEggAnimation.AnimationState.ClearTracks();
            if (nativeEggAnimation.Skeleton != null)
            {
                nativeEggAnimation.Skeleton.SetToSetupPose();
            }

            nativeEggAnimation.AnimationState.SetAnimation(
                0,
                incubationAnimationName,
                true);
            nativeEggAnimation.Update(0f, true);
        }

        private void CreateHatchCountdown()
        {
            hatchCountdown =
                gameObject.AddComponent<
                    EnemySpiderEggHatchCountdownDisplay>();
            hatchCountdown.Initialize(
                sortingLayerId,
                sortingOrder);
        }

        private void UpdateHatchCountdown()
        {
            if (hatchCountdown == null ||
                hatchDuration <= 0f)
            {
                return;
            }

            hatchCountdown.SetRemaining(
                1f - elapsed / hatchDuration);
        }

        private void DestroyHatchCountdown()
        {
            if (hatchCountdown == null)
            {
                return;
            }

            hatchCountdown.HideAndDestroy();
            Destroy(hatchCountdown);
            hatchCountdown = null;
        }

        private string PlayEggAnimation(
            out float duration,
            params string[] preferredNames)
        {
            var selectedName = FindEggAnimation(
                out duration,
                preferredNames);
            if (selectedName == null)
            {
                return null;
            }

            float startedDuration;
            if (!StartEggAnimation(
                    selectedName,
                    out startedDuration))
            {
                duration = 0f;
                return null;
            }

            duration = startedDuration;
            return selectedName;
        }

        private string FindEggAnimation(
            out float duration,
            params string[] preferredNames)
        {
            duration = 0f;
            var animation = nativeEggAnimation;
            if (animation == null ||
                animation.SkeletonDataAsset == null)
            {
                return null;
            }

            var skeleton =
                animation.SkeletonDataAsset.GetSkeletonData(false);
            if (skeleton == null ||
                skeleton.Animations == null ||
                skeleton.Animations.Count == 0)
            {
                return null;
            }

            string selectedName = null;
            foreach (var preferred in preferredNames)
            {
                foreach (var candidate in skeleton.Animations)
                {
                    if (candidate == null ||
                        candidate.Name.IndexOf(
                            preferred,
                            StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    selectedName = candidate.Name;
                    break;
                }

                if (selectedName != null)
                {
                    break;
                }
            }

            if (selectedName == null)
            {
                return null;
            }

            foreach (var candidate in skeleton.Animations)
            {
                if (candidate != null &&
                    candidate.Name == selectedName)
                {
                    duration = Mathf.Max(0f, candidate.Duration);
                    duration /= Mathf.Max(0.01f, animation.timeScale);
                    break;
                }
            }

            return selectedName;
        }

        private bool StartEggAnimation(
            string animationName,
            out float duration)
        {
            duration = 0f;
            if (string.IsNullOrEmpty(animationName))
            {
                return false;
            }

            var animation = nativeEggAnimation;
            if (animation == null ||
                animation.AnimationState == null)
            {
                return false;
            }

            animation.AnimationState.ClearTracks();
            if (animation.Skeleton != null)
            {
                animation.Skeleton.SetToSetupPose();
            }

            animation.loop = false;
            var entry = animation.AnimationState.SetAnimation(
                0,
                animationName,
                false);
            if (entry == null || entry.Animation == null)
            {
                return false;
            }

            duration = Mathf.Max(
                0f,
                entry.AnimationEnd - entry.AnimationStart);
            duration /= Mathf.Max(0.01f, animation.timeScale);
            animation.Update(0f, true);
            return true;
        }

        private IEnumerator DestroyAfterAnimation(float duration)
        {
            while (duration > 0f)
            {
                duration -= Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private void ConfigureCollider(GameObject nextEnemy)
        {
            var sourceCollider =
                nextEnemy.GetComponent<CircleCollider2D>();
            eggCollider = gameObject.AddComponent<CircleCollider2D>();
            eggCollider.isTrigger = false;
            eggCollider.offset = sourceCollider != null
                ? sourceCollider.offset
                : Vector2.zero;
            eggCollider.radius = sourceCollider != null
                ? Mathf.Clamp(sourceCollider.radius, 0.25f, 0.65f)
                : 0.4f;

            var body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        private void ConfigureHealth(float eggHealthValue)
        {
            health = gameObject.AddComponent<Health>();
            health.isPlayer = false;
            health.SetTeam(Health.Team.Team2);
            health.totalHP = eggHealthValue;
            health.HP = eggHealthValue;
            health.IgnoreLocationHPBuff = true;
            health.DestroyOnDeath = false;
            health.invincible = true;
            health.untouchable = false;
            health.GodMode = Health.CheatMode.None;
            health.BloodOnHit = false;
            health.BloodOnDie = false;
            health.ScreenshakeOnHit = false;
            health.ScreenshakeOnDie = false;
            health.SmokeOnDie = false;
            health.spawnParticles = false;
            health.OnDie += OnEggDied;
        }

        private void ConfigureHealthBar()
        {
            healthBar = gameObject.AddComponent<ShowHPBar>();
            healthBar.OnlyShowOnHit = true;
            healthBar.DestroyOnDeath = true;
        }

        private void FailPreparation(string reason)
        {
            completed = true;
            DestroyHiddenEnemy();
            Plugin.Log?.LogError(
                "[3B46.0] Could not prepare spider egg: " +
                $"{reason}; source={sourceIndex} {sourceName}, " +
                $"next={nextIndex} {nextName}.");
            Destroy(gameObject);
        }

        private void DestroyHiddenEnemy()
        {
            if (hiddenEnemy == null)
            {
                return;
            }

            Destroy(hiddenEnemy);
            hiddenEnemy = null;
        }

        private void OnDestroy()
        {
            DestroyHatchCountdown();
            if (health != null)
            {
                health.OnDie -= OnEggDied;
            }

            if (!completed)
            {
                DestroyHiddenEnemy();
            }

            EnemySpiderEggDeathChainMechanic.UnregisterEgg(this);
        }
    }
}
