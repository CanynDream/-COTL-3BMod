using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class
        EnemyForestJellyfishExploderBigVariantSplitMechanic
    {
        private const string TargetName =
            "Enemy Forest Jellyfish Exploder Big Variant";
        private const int DesiredSpawnCount = 4;

        private static readonly List<TrackedDrop> ActiveDrops =
            new List<TrackedDrop>(8);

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
                "sequence 110 armed: death split count=4.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                ArmAll("blood battle enabled");
                return;
            }

            RestoreAll("blood battle disabled");
            Trace(
                "sequence 110 disabled by blood battle.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            ActiveDrops.Clear();
            initialized = false;
            Trace("sequence 110 disabled.");
        }

        private static void Arm(
            DropOnExplosion drop,
            string reason)
        {
            if (!IsTarget(drop))
            {
                return;
            }

            var tracked = FindOrCreate(drop);
            if (IsEnabled)
            {
                drop.NumToSpawn =
                    DesiredSpawnCount;
            }
            Trace(
                "110 spawn count override: " +
                $"object={drop.EnemyExploder.GetInstanceID()}, " +
                $"dropObject={drop.GetInstanceID()}, " +
                $"native={tracked.OriginalCount}, " +
                $"current={drop.NumToSpawn}, " +
                "directions=right(0),up(90),left(180),down(270), " +
                $"reason={reason}.");
        }

        private static void Restore(
            DropOnExplosion drop,
            string reason)
        {
            if (drop == null)
            {
                return;
            }

            for (var index = ActiveDrops.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = ActiveDrops[index];
                var trackedDrop =
                    tracked.Drop.Target as DropOnExplosion;
                if (trackedDrop == null)
                {
                    ActiveDrops.RemoveAt(index);
                    continue;
                }
                if (!ReferenceEquals(trackedDrop, drop))
                {
                    continue;
                }

                drop.NumToSpawn =
                    tracked.OriginalCount;
                ActiveDrops.RemoveAt(index);
                Trace(
                    "110 spawn count restored: " +
                    $"dropObject={drop.GetInstanceID()}, " +
                    $"native={tracked.OriginalCount}, " +
                    $"reason={reason}.");
                return;
            }
        }

        private static void ArmAll(string reason)
        {
            if (!IsEnabled)
            {
                return;
            }

            for (var index = ActiveDrops.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = ActiveDrops[index];
                var drop =
                    tracked.Drop.Target as DropOnExplosion;
                if (drop == null)
                {
                    ActiveDrops.RemoveAt(index);
                    continue;
                }

                drop.NumToSpawn =
                    DesiredSpawnCount;
            }

            Trace(
                "110 active drop overrides applied: " +
                $"count={ActiveDrops.Count}, reason={reason}.");
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveDrops.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = ActiveDrops[index];
                var drop =
                    tracked.Drop.Target as DropOnExplosion;
                if (drop != null)
                {
                    drop.NumToSpawn =
                        tracked.OriginalCount;
                }
                else
                {
                    ActiveDrops.RemoveAt(index);
                }
            }

            Trace(
                "110 active drop overrides restored: " +
                $"reason={reason}.");
        }

        private static TrackedDrop FindOrCreate(
            DropOnExplosion drop)
        {
            for (var index = ActiveDrops.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = ActiveDrops[index];
                var trackedDrop =
                    tracked.Drop.Target as DropOnExplosion;
                if (trackedDrop == null)
                {
                    ActiveDrops.RemoveAt(index);
                    continue;
                }
                if (ReferenceEquals(trackedDrop, drop))
                {
                    return tracked;
                }
            }

            var created = new TrackedDrop(
                drop,
                drop.NumToSpawn);
            ActiveDrops.Add(created);
            return created;
        }

        private static int GetOriginalCount(
            DropOnExplosion drop)
        {
            return FindOrCreate(drop).OriginalCount;
        }

        internal static bool IsTarget(
            DropOnExplosion drop)
        {
            if (drop == null ||
                drop.EnemyExploder == null ||
                drop.EnemyExploder.gameObject == null)
            {
                return false;
            }

            return string.Equals(
                NormalizeTargetName(
                    drop.EnemyExploder.gameObject.name),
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
                        "3b94.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B94.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(DropOnExplosion),
            "OnEnable")]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                DropOnExplosion __instance)
            {
                Arm(__instance, "enabled");
            }
        }

        [HarmonyPatch(
            typeof(DropOnExplosion),
            "OnDisable")]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                DropOnExplosion __instance)
            {
                Restore(__instance, "disabled");
            }
        }

        [HarmonyPatch(
            typeof(DropOnExplosion),
            "OnExplode")]
        private static class OnExplodePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                DropOnExplosion __instance,
                ref int __state)
            {
                __state = -1;
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return;
                }

                var nativeCount =
                    GetOriginalCount(__instance);
                __state = nativeCount;
                __instance.NumToSpawn =
                    DesiredSpawnCount;
                Trace(
                    "110 death split expanded: " +
                    $"object={__instance.EnemyExploder.GetInstanceID()}, " +
                    $"dropObject={__instance.GetInstanceID()}, " +
                    $"native={nativeCount}, " +
                    $"target={DesiredSpawnCount}.");
            }

            [HarmonyFinalizer]
            private static Exception Finalizer(
                DropOnExplosion __instance,
                int __state,
                Exception __exception)
            {
                if (__state >= 0 &&
                    __instance != null)
                {
                    __instance.NumToSpawn =
                        IsEnabled &&
                        IsTarget(__instance)
                            ? DesiredSpawnCount
                            : __state;
                    Trace(
                        "110 death split restored: " +
                        $"dropObject={__instance.GetInstanceID()}, " +
                        $"native={__state}, " +
                        $"exception={__exception != null}.");
                }

                return __exception;
            }
        }

        private sealed class TrackedDrop
        {
            internal TrackedDrop(
                DropOnExplosion drop,
                int originalCount)
            {
                Drop = new WeakReference(drop);
                OriginalCount = originalCount;
            }

            internal WeakReference Drop { get; }
            internal int OriginalCount { get; }
        }
    }
}
