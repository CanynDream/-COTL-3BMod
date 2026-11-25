using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWoodmanResurrectionHealthDecayMechanic
    {
        private const string TargetName = "Enemy Woodman";
        private const int ResurrectingState = 2;
        private const float DecayMultiplier = 0.5f;
        private const float MinimumResurrectionHealth = 0.1f;

        private static readonly FieldInfo MyStateField =
            AccessTools.Field(
                typeof(EnemyWoodman),
                "MyState");

        private static readonly Dictionary<int, TrackedHealth>
            TrackedHealthByInstance =
                new Dictionary<int, TrackedHealth>();

        private static bool initialized;
        private static bool shuttingDown;

        internal static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            Trace(
                "sequence 61 armed: first resurrection native, " +
                $"subsequent health=x{DecayMultiplier:F1}, " +
                $"minimum={MinimumResurrectionHealth:F1}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                CleanupAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            CleanupAll("plugin shutdown");
            initialized = false;
            Trace("sequence 61 resurrection health decay disabled.");
        }

        private static TrackedHealth FindOrCreate(
            EnemyWoodman enemy)
        {
            var id = enemy.GetInstanceID();
            TrackedHealth tracked;
            if (TrackedHealthByInstance.TryGetValue(
                    id,
                    out tracked) &&
                ReferenceEquals(
                    tracked.Enemy.Target,
                    enemy))
            {
                return tracked;
            }

            tracked = new TrackedHealth(enemy);
            TrackedHealthByInstance[id] = tracked;
            return tracked;
        }

        private static TrackedHealth Find(
            EnemyWoodman enemy)
        {
            if (enemy == null)
            {
                return null;
            }

            TrackedHealth tracked;
            if (!TrackedHealthByInstance.TryGetValue(
                    enemy.GetInstanceID(),
                    out tracked))
            {
                return null;
            }

            if (!ReferenceEquals(
                    tracked.Enemy.Target,
                    enemy))
            {
                TrackedHealthByInstance.Remove(
                    enemy.GetInstanceID());
                return null;
            }

            return tracked;
        }

        private static void Reset(
            EnemyWoodman enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var hadState =
                TrackedHealthByInstance.Remove(
                    enemy.GetInstanceID());
            if (hadState)
            {
                Trace(
                    "61 resurrection chain reset: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"reason={reason}.");
            }
        }

        private static void CleanupAll(string reason)
        {
            if (TrackedHealthByInstance.Count <= 0)
            {
                return;
            }

            var count = TrackedHealthByInstance.Count;
            TrackedHealthByInstance.Clear();
            Trace(
                "61 resurrection chains cleared: " +
                $"count={count}, reason={reason}.");
        }

        private static bool HasNativeResurrectingState(
            EnemyWoodman enemy)
        {
            if (MyStateField == null ||
                enemy == null)
            {
                return false;
            }

            var state = MyStateField.GetValue(enemy);
            return state != null &&
                Convert.ToInt32(state) == ResurrectingState;
        }

        internal static bool IsTarget(EnemyWoodman enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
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

            return StripSpawnIndexSuffix(name);
        }

        private static string StripSpawnIndexSuffix(string name)
        {
            if (!name.EndsWith(")", StringComparison.Ordinal))
            {
                return name;
            }

            var openParenthesis = name.LastIndexOf(
                " (",
                StringComparison.Ordinal);
            if (openParenthesis < 0)
            {
                return name;
            }

            var slash = name.IndexOf(
                '/',
                openParenthesis + 2);
            if (slash < 0 ||
                slash >= name.Length - 1)
            {
                return name;
            }

            if (!int.TryParse(
                    name.Substring(
                        openParenthesis + 2,
                        slash - openParenthesis - 2),
                    out _) ||
                !int.TryParse(
                    name.Substring(
                        slash + 1,
                        name.Length - slash - 2),
                    out _))
            {
                return name;
            }

            return name
                .Substring(0, openParenthesis)
                .TrimEnd();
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
                        "3b92.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B92.1] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(Health),
            nameof(Health.Revive))]
        private static class HealthRevivePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                Health __instance,
                ref float healing,
                ref float __state)
            {
                __state = -1f;
                if (!IsEnabled ||
                    __instance == null ||
                    __instance.HP > 0f)
                {
                    return;
                }

                var enemy =
                    __instance.GetComponent<EnemyWoodman>();
                if (!IsTarget(enemy))
                {
                    return;
                }

                var tracked = FindOrCreate(enemy);
                var nativeHealing = healing;
                var appliedHealing = nativeHealing;
                if (tracked.HasPreviousResurrection)
                {
                    appliedHealing = Mathf.Max(
                        MinimumResurrectionHealth,
                        tracked.LastResurrectionHealth *
                        DecayMultiplier);
                }

                __state = appliedHealing;
                healing = appliedHealing;
                Trace(
                    "61 resurrection health selected: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"resurrection={tracked.ResurrectionCount + 1}, " +
                    $"native={nativeHealing:F3}, " +
                    $"previous={tracked.LastResurrectionHealth:F3}, " +
                    $"applied={appliedHealing:F3}, " +
                    $"hasPrevious={tracked.HasPreviousResurrection}.");
            }

            [HarmonyPostfix]
            private static void Postfix(
                Health __instance,
                float __state)
            {
                if (__state < 0f ||
                    __instance == null)
                {
                    return;
                }

                var enemy =
                    __instance.GetComponent<EnemyWoodman>();
                if (!IsTarget(enemy))
                {
                    return;
                }

                var tracked = FindOrCreate(enemy);
                tracked.LastResurrectionHealth =
                    Mathf.Max(
                        MinimumResurrectionHealth,
                        __instance.HP);
                tracked.HasPreviousResurrection = true;
                tracked.ResurrectionCount++;
                Trace(
                    "61 resurrection health recorded: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"resurrection={tracked.ResurrectionCount}, " +
                    $"requested={__state:F3}, " +
                    $"actual={tracked.LastResurrectionHealth:F3}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            nameof(EnemyWoodman.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWoodman __instance)
            {
                if (!IsTarget(__instance) ||
                    HasNativeResurrectingState(__instance))
                {
                    return;
                }

                Reset(__instance, "enabled outside resurrection");
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            nameof(EnemyWoodman.OnDestroy))]
        private static class OnDestroyPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWoodman __instance)
            {
                Reset(__instance, "destroyed");
            }
        }
    }

    internal sealed class TrackedHealth
    {
        internal TrackedHealth(EnemyWoodman enemy)
        {
            Enemy = new WeakReference(enemy);
        }

        internal WeakReference Enemy { get; }
        internal float LastResurrectionHealth { get; set; }
        internal bool HasPreviousResurrection { get; set; }
        internal int ResurrectionCount { get; set; }
    }
}
