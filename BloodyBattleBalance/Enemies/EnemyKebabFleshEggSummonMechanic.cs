using BloodyBattleBalance.GameModes;
using DG.Tweening;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyKebabFleshEggSummonMechanic
    {
        private const string KebabName = "Enemy Kebab";
        private const string LambFleshName = "Enemy Lamb Flesh";
        private const float HatchTimeMultiplier = 0.5f;
        private const float LambFleshChance = 0.7f;

        private sealed class KebabEggState
        {
            internal float OriginalHatchTime;
            internal bool Configured;
        }

        private static readonly ConditionalWeakTable<
            FleshEgg,
            KebabEggState> KebabEggs =
                new ConditionalWeakTable<
                    FleshEgg,
                    KebabEggState>();

        private static readonly List<FleshEgg> ActiveKebabEggs =
            new List<FleshEgg>(16);

        private static readonly AccessTools.FieldRef<
            FleshEgg,
            float> HatchTime =
                AccessTools.FieldRefAccess<
                    FleshEgg,
                    float>(
                        "hatchTime");

        private static readonly AccessTools.FieldRef<
            FleshEgg,
            List<GameObject>> Hatchlings =
                AccessTools.FieldRefAccess<
                    FleshEgg,
                    List<GameObject>>(
                        "hatchlings");

        private static readonly AccessTools.FieldRef<
            FleshEgg,
            Health> EggHealth =
                AccessTools.FieldRefAccess<
                    FleshEgg,
                    Health>(
                        "health");

        private static bool initialized;
        private static bool kebabThrowInProgress;
        private static bool shuttingDown;

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            Plugin.DebugLog(
                "[3B82.1] Kebab Flesh Egg armed: " +
                "hatchTime=50%, lambFlesh=70%, " +
                "remaining=evenly divided.");
            Trace(
                "module initialized: " +
                $"hatchMultiplier={HatchTimeMultiplier:F2}, " +
                $"lambFleshChance={LambFleshChance:P0}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            initialized = false;
        }

        private static void TagKebabEgg(FleshEgg egg)
        {
            if (egg == null)
            {
                return;
            }

            var state = KebabEggs.GetOrCreateValue(egg);
            if (state.Configured)
            {
                return;
            }

            state.OriginalHatchTime = HatchTime(egg);
            state.Configured = true;
            HatchTime(egg) =
                state.OriginalHatchTime *
                HatchTimeMultiplier;

            if (!ActiveKebabEggs.Contains(egg))
            {
                ActiveKebabEggs.Add(egg);
            }

            Trace(
                "36 egg tagged: " +
                $"egg={egg.GetInstanceID()} " +
                $"hatch={state.OriginalHatchTime:F2}->" +
                $"{HatchTime(egg):F2}.");
        }

        private static void RestoreTracking(
            FleshEgg egg,
            string reason)
        {
            if (egg == null)
            {
                return;
            }

            if (KebabEggs.TryGetValue(egg, out var state) &&
                state.Configured)
            {
                HatchTime(egg) =
                    state.OriginalHatchTime;
                Trace(
                    "36 egg restored: " +
                    $"egg={egg.GetInstanceID()} " +
                    $"hatch={HatchTime(egg):F2} " +
                    $"reason={reason}.");
            }

            KebabEggs.Remove(egg);
            ActiveKebabEggs.Remove(egg);
        }

        private static void RestoreAll(string reason)
        {
            var eggs = new List<FleshEgg>(
                ActiveKebabEggs);
            for (var index = 0;
                 index < eggs.Count;
                 index++)
            {
                RestoreTracking(
                    eggs[index],
                    reason);
            }

            ActiveKebabEggs.Clear();
            Trace(
                "restoreAll: " +
                $"reason={reason} eggs={eggs.Count}.");
        }

        private static bool HatchKebabEgg(FleshEgg egg)
        {
            var hatchlings = Hatchlings(egg);
            if (hatchlings == null ||
                hatchlings.Count == 0)
            {
                return false;
            }

            GameObject lambFlesh = null;
            var otherTypes = new List<GameObject>();
            var seenOtherTypes =
                new HashSet<int>();
            for (var index = 0;
                 index < hatchlings.Count;
                 index++)
            {
                var candidate = hatchlings[index];
                if (candidate == null)
                {
                    continue;
                }

                if (string.Equals(
                        NormalizeTargetName(
                            candidate.name),
                        LambFleshName,
                        StringComparison.Ordinal))
                {
                    lambFlesh = candidate;
                    continue;
                }

                var key = candidate.GetInstanceID();
                if (seenOtherTypes.Add(key))
                {
                    otherTypes.Add(candidate);
                }
            }

            if (lambFlesh == null)
            {
                Trace(
                    "hatch fallback: " +
                    $"egg={egg.GetInstanceID()} " +
                    "reason=lamb-flesh-missing.");
                return false;
            }

            var roll = UnityEngine.Random.value;
            var selected = lambFlesh;
            if (roll >= LambFleshChance)
            {
                if (otherTypes.Count == 0)
                {
                    Trace(
                        "hatch fallback: " +
                        $"egg={egg.GetInstanceID()} " +
                        "reason=other-types-missing.");
                    return false;
                }

                selected = otherTypes[
                    UnityEngine.Random.Range(
                        0,
                        otherTypes.Count)];
            }

            var spawned = ObjectPool.Spawn(
                selected,
                egg.transform.parent,
                egg.transform.position,
                Quaternion.identity,
                true,
                true);
            if (spawned == null)
            {
                Trace(
                    "hatch spawn failed: " +
                    $"egg={egg.GetInstanceID()} " +
                    $"selected={selected.name}.");
                return false;
            }

            spawned.transform
                .DOScale(Vector3.zero, 0.5f)
                .From()
                .SetEase(Ease.OutBounce)
                .SetRecyclable(true);

            var spawnedHealth =
                spawned.GetComponent<Health>();
            if (spawnedHealth != null &&
                Interaction_Chest.Instance != null)
            {
                Interaction_Chest.Instance.AddEnemy(
                    spawnedHealth);
            }

            Trace(
                "36 egg hatched: " +
                $"egg={egg.GetInstanceID()} " +
                $"roll={roll:F4} " +
                $"selected={NormalizeTargetName(selected.name)} " +
                $"hatch={HatchTime(egg):F2} " +
                $"otherTypes={otherTypes.Count}.");

            var eggHealth = EggHealth(egg);
            if (eggHealth != null)
            {
                eggHealth.Kill();
            }

            return true;
        }

        private static bool IsKebab(EnemyKebab kebab)
        {
            return kebab != null &&
                kebab.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        kebab.gameObject.name),
                    KebabName,
                    StringComparison.Ordinal);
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

            const string cloneSuffix = "(Clone)";
            if (name.EndsWith(
                    cloneSuffix,
                    StringComparison.Ordinal))
            {
                name = name
                    .Substring(
                        0,
                        name.Length - cloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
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
                        "3b82.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyKebab),
            "ThrowEgg")]
        private static class ThrowEggPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyKebab __instance)
            {
                kebabThrowInProgress =
                    IsEnabled &&
                    IsKebab(__instance);
                Trace(
                    "ThrowEgg entered: " +
                    $"kebab={__instance.GetInstanceID()} " +
                    $"tagging={kebabThrowInProgress}.");
            }

            [HarmonyFinalizer]
            private static Exception Finalizer(
                Exception __exception)
            {
                kebabThrowInProgress = false;
                return __exception;
            }
        }

        [HarmonyPatch(
            typeof(FleshEgg),
            "OnEnable")]
        private static class FleshEggOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                FleshEgg __instance)
            {
                if (!kebabThrowInProgress ||
                    !IsEnabled ||
                    __instance == null)
                {
                    return;
                }

                TagKebabEgg(__instance);
                Trace(
                    "36 ThrowEgg tagged egg OnEnable: " +
                    $"egg={__instance.GetInstanceID()}.");
            }
        }

        [HarmonyPatch(
            typeof(FleshEgg),
            "Hatch")]
        private static class HatchPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                FleshEgg __instance)
            {
                if (!IsEnabled ||
                    !KebabEggs.TryGetValue(
                        __instance,
                        out var state) ||
                    !state.Configured)
                {
                    if (IsEnabled)
                    {
                        Trace(
                            "Hatch gate: " +
                            $"egg={__instance.GetInstanceID()} " +
                            "reason=not-kebab-source.");
                    }
                    return true;
                }

                var replaced = HatchKebabEgg(
                    __instance);
                Trace(
                    "Hatch patched: " +
                    $"egg={__instance.GetInstanceID()} " +
                    $"replaced={replaced}.");
                return !replaced;
            }
        }

        [HarmonyPatch(
            typeof(FleshEgg),
            "OnDisable")]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                FleshEgg __instance)
            {
                RestoreTracking(
                    __instance,
                    "egg disabled");
            }
        }
    }
}
