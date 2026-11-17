using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine.Unity;
using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWinterExplodingDogBombMechanic
    {
        private const string TargetName =
            "Enemy Winter Exploding Dog";
        private const string NormalBombName =
            "Mortar Normal Bomb";
        private const string LightningMortarAddress =
            "Assets/Prefabs/Enemies/Misc/Mortar Lightning Bomb.prefab";

        private sealed class DeathBombContext
        {
            internal DeathBombContext Previous;
            internal EnemyDog Enemy;
            internal int ExpectedCount;
            internal int SeenCount;
            internal int SelectedIndex;
            internal bool Replaced;
            internal bool SuppressesOuterContext;
        }

        private static DeathBombContext activeContext;
        private static AsyncOperationHandle<GameObject>
            lightningMortarPrefabHandle;
        private static GameObject lightningMortarPrefab;
        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            LoadLightningMortarPrefab();
            Plugin.DebugLog(
                "[3B77.0] Sequence 51 death bomb mechanic armed: " +
                "one random MortarBomb becomes native " +
                "LightningRingMortar.");
            Trace(
                "module initialized: one random ordinary death bomb " +
                "becomes native flying LightningRingMortar.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                activeContext = null;
                return;
            }

            LoadLightningMortarPrefab();
        }

        internal static void Shutdown()
        {
            initialized = false;
            activeContext = null;
            lightningMortarPrefab = null;
            if (lightningMortarPrefabHandle.IsValid())
            {
                Addressables.Release(
                    lightningMortarPrefabHandle);
            }
            lightningMortarPrefabHandle =
                default(AsyncOperationHandle<GameObject>);
        }

        private static void LoadLightningMortarPrefab()
        {
            if (!initialized ||
                lightningMortarPrefab != null ||
                lightningMortarPrefabHandle.IsValid())
            {
                return;
            }

            lightningMortarPrefabHandle =
                Addressables.LoadAssetAsync<GameObject>(
                    LightningMortarAddress);
            lightningMortarPrefabHandle.Completed +=
                OnLightningMortarLoaded;
        }

        private static void OnLightningMortarLoaded(
            AsyncOperationHandle<GameObject> handle)
        {
            if (!initialized)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                return;
            }

            if (handle.Status !=
                    AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                Debug.LogError(
                    "[3B77.0] Could not load native " +
                    $"LightningRingMortar prefab: " +
                    $"{LightningMortarAddress}.");
                Trace(
                    "lightning mortar load failed: " +
                    $"address={LightningMortarAddress}.");
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                lightningMortarPrefabHandle =
                    default(AsyncOperationHandle<GameObject>);
                return;
            }

            var component =
                handle.Result.GetComponent<LightningRingMortar>();
            if (component == null)
            {
                Debug.LogError(
                    "[3B77.0] Native lightning bomb prefab does " +
                    "not contain LightningRingMortar.");
                Trace(
                    "lightning mortar load rejected: " +
                    "LightningRingMortar component missing.");
                Addressables.Release(handle);
                lightningMortarPrefabHandle =
                    default(AsyncOperationHandle<GameObject>);
                return;
            }

            lightningMortarPrefab = handle.Result;
            Plugin.DebugLog(
                "[3B77.0] Native flying lightning bomb loaded: " +
                $"{LightningMortarAddress}.");
            Trace(
                "native flying lightning bomb loaded: " +
                $"{LightningMortarAddress}.");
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
            if (name.EndsWith(
                    CloneSuffix,
                    StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static bool IsTarget(EnemyDog enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                System.IO.Directory.CreateDirectory(directory);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(
                        directory,
                        "3b77.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyDog),
            nameof(EnemyDog.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyDog __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Trace(
                    $"instance enabled: enemy={__instance.name}, " +
                    $"active={IsEnabled}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyDog),
            nameof(EnemyDog.OnDie))]
        private static class DeathPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyDog __instance,
                out DeathBombContext __state)
            {
                __state = null;
                if (!initialized)
                {
                    return;
                }

                if (!IsTarget(__instance))
                {
                    if (activeContext != null)
                    {
                        var suppression =
                            new DeathBombContext
                            {
                                Previous = activeContext,
                                Enemy = __instance,
                                SuppressesOuterContext = true
                            };
                        activeContext = null;
                        __state = suppression;
                    }
                    return;
                }

                if (!IsEnabled)
                {
                    Trace(
                        "death rejected: target found but " +
                        $"Bloody Battle is inactive, " +
                        $"enemy={__instance.name}.");
                    return;
                }

                if (!__instance.DiveBomb ||
                    __instance.DeathBombPrefab == null ||
                    __instance.DeathBombsToFire <= 0)
                {
                    Trace(
                        "death rejected: no native death bombs to " +
                        $"replace, enemy={__instance.name}, " +
                        $"diveBomb={__instance.DiveBomb}, " +
                        $"prefab={__instance.DeathBombPrefab != null}, " +
                        $"count={__instance.DeathBombsToFire}.");
                    return;
                }

                var context = new DeathBombContext
                {
                    Previous = activeContext,
                    Enemy = __instance,
                    ExpectedCount =
                        __instance.DeathBombsToFire,
                    SelectedIndex = UnityEngine.Random.Range(
                        0,
                        __instance.DeathBombsToFire)
                };
                activeContext = context;
                __state = context;
                Trace(
                    $"death started: enemy={__instance.name}, " +
                    $"bombs={context.ExpectedCount}, " +
                    $"selected={context.SelectedIndex + 1}.");
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyDog __instance,
                DeathBombContext __state)
            {
                if (__state == null)
                {
                    return;
                }

                if (__state.SuppressesOuterContext)
                {
                    if (activeContext == null)
                    {
                        activeContext = __state.Previous;
                    }
                    return;
                }

                if (activeContext == __state)
                {
                    activeContext = __state.Previous;
                }

                Trace(
                    $"death completed: enemy={__instance.name}, " +
                    $"bombsObserved={__state.SeenCount}/" +
                    $"{__state.ExpectedCount}, " +
                    $"selected={__state.SelectedIndex + 1}, " +
                    $"lightningReplaced={__state.Replaced}.");
            }
        }

        [HarmonyPatch(
            typeof(MortarBomb),
            nameof(MortarBomb.Play))]
        private static class DeathBombPlayPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                MortarBomb __instance,
                Vector3 Position,
                float moveDuration,
                Health.Team bombTeam,
                Health owner,
                bool PlayDefaultSFX,
                string customSFX,
                SkeletonAnimation parentSpine,
                bool doHaptics)
            {
                var context = activeContext;
                if (!initialized ||
                    !IsEnabled ||
                    context == null ||
                    context.Enemy == null ||
                    __instance == null)
                {
                    return true;
                }

                if (!string.Equals(
                        NormalizeTargetName(__instance.name),
                        NormalBombName,
                        StringComparison.Ordinal))
                {
                    return true;
                }

                if (context.Enemy.transform.parent !=
                    __instance.transform.parent)
                {
                    return true;
                }

                var index = context.SeenCount;
                context.SeenCount++;
                var selected =
                    index == context.SelectedIndex &&
                    !context.Replaced;
                Trace(
                    $"death bomb observed: " +
                    $"index={index + 1}/" +
                    $"{context.ExpectedCount}, " +
                    $"name={__instance.name}, " +
                    $"selected={selected}.");
                if (!selected)
                {
                    return true;
                }

                if (lightningMortarPrefab == null)
                {
                    LoadLightningMortarPrefab();
                    Trace(
                        "lightning replacement skipped: " +
                        "native flying lightning prefab is not " +
                        "loaded yet; ordinary bomb kept.");
                    return true;
                }

                var landingPosition =
                    __instance.transform.position;
                var parent = __instance.transform.parent;
                GameObject lightningObject = null;
                try
                {
                    lightningObject =
                        UnityEngine.Object.Instantiate(
                            lightningMortarPrefab,
                            landingPosition,
                            Quaternion.identity,
                            parent);
                    var lightningBomb =
                        lightningObject
                            .GetComponent<LightningRingMortar>();
                    if (lightningBomb == null)
                    {
                        UnityEngine.Object.Destroy(
                            lightningObject);
                        throw new InvalidOperationException(
                            "Instantiated lightning mortar has no " +
                            "LightningRingMortar component.");
                    }

                    lightningBomb.Play(
                        Position,
                        moveDuration,
                        bombTeam,
                        owner,
                        PlayDefaultSFX,
                        customSFX,
                        parentSpine,
                        doHaptics);
                }
                catch (Exception exception)
                {
                    if (lightningObject != null)
                    {
                        UnityEngine.Object.Destroy(
                            lightningObject);
                    }
                    Debug.LogError(
                        "[3B77.0] Could not create native " +
                        $"LightningRingMortar: {exception}");
                    Trace(
                        "lightning replacement failed: " +
                        $"error={exception.GetType().Name}: " +
                        $"{exception.Message}.");
                    return true;
                }

                context.Replaced = true;
                UnityEngine.Object.Destroy(
                    __instance.gameObject);
                Plugin.DebugLog(
                    "[3B77.0] Sequence 51 death bomb replaced: " +
                    $"enemy={context.Enemy.name}, " +
                    $"index={index + 1}/{context.ExpectedCount}.");
                Trace(
                    "ordinary death bomb replaced with native " +
                    $"flying LightningRingMortar: " +
                    $"index={index + 1}/" +
                    $"{context.ExpectedCount}, " +
                    $"start={Position.x:F2},{Position.y:F2}, " +
                    $"target={landingPosition.x:F2}," +
                    $"{landingPosition.y:F2}.");
                return false;
            }
        }
    }
}
