using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyDogMageLineLightningCountMechanic
    {
        private const string TargetName = "Enemy Dog Mage";
        private const int DesiredLineLightningCount = 10;

        private static readonly FieldInfo NumAvalanchesLineField =
            AccessTools.Field(
                typeof(EnemyDogMage),
                "numAvalanchesLine");

        private static readonly List<TrackedCount> TrackedCounts =
            new List<TrackedCount>(4);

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
                "sequence 30 armed: line tracking lightning=10, " +
                "circle avalanches remain native.");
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
            Trace("sequence 30 disabled.");
        }

        private static void Arm(
            EnemyDogMage enemy,
            string reason)
        {
            if (!IsEnabled ||
                !IsTarget(enemy))
            {
                return;
            }

            var tracked = FindTracked(enemy);
            if (tracked == null)
            {
                tracked = new TrackedCount(
                    enemy,
                    GetLineLightningCount(enemy));
                TrackedCounts.Add(tracked);
                Trace(
                    "tracking registered: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"name={enemy.name}, " +
                    $"original={tracked.OriginalCount}, " +
                    $"reason={reason}.");
            }

            if (GetLineLightningCount(enemy) !=
                DesiredLineLightningCount)
            {
                SetLineLightningCount(
                    enemy,
                    DesiredLineLightningCount);
            }

            Trace(
                "line attack armed: " +
                $"object={enemy.GetInstanceID()}, " +
                $"original={tracked.OriginalCount}, " +
                $"current={GetLineLightningCount(enemy)}, " +
                $"reason={reason}.");
        }

        private static void Restore(
            EnemyDogMage enemy,
            string reason)
        {
            for (var index = TrackedCounts.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = TrackedCounts[index];
                var trackedEnemy =
                    tracked.Enemy.Target as EnemyDogMage;
                if (trackedEnemy == null)
                {
                    TrackedCounts.RemoveAt(index);
                    continue;
                }
                if (trackedEnemy != enemy)
                {
                    continue;
                }

                SetLineLightningCount(
                    trackedEnemy,
                    tracked.OriginalCount);
                TrackedCounts.RemoveAt(index);
                Trace(
                    "tracking restored: " +
                    $"object={trackedEnemy.GetInstanceID()}, " +
                    $"name={trackedEnemy.name}, " +
                    $"original={tracked.OriginalCount}, " +
                    $"reason={reason}.");
                return;
            }
        }

        private static void RestoreAll(string reason)
        {
            for (var index = TrackedCounts.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = TrackedCounts[index];
                var enemy =
                    tracked.Enemy.Target as EnemyDogMage;
                TrackedCounts.RemoveAt(index);
                if (enemy == null)
                {
                    continue;
                }

                SetLineLightningCount(
                    enemy,
                    tracked.OriginalCount);
                Trace(
                    "tracking restored: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"name={enemy.name}, " +
                    $"original={tracked.OriginalCount}, " +
                    $"reason={reason}.");
            }
        }

        private static TrackedCount FindTracked(
            EnemyDogMage enemy)
        {
            for (var index = TrackedCounts.Count - 1;
                 index >= 0;
                 index--)
            {
                var tracked = TrackedCounts[index];
                var trackedEnemy =
                    tracked.Enemy.Target as EnemyDogMage;
                if (trackedEnemy == null)
                {
                    TrackedCounts.RemoveAt(index);
                    continue;
                }
                if (trackedEnemy == enemy)
                {
                    return tracked;
                }
            }

            return null;
        }

        private static int GetLineLightningCount(
            EnemyDogMage enemy)
        {
            return NumAvalanchesLineField != null &&
                enemy != null
                    ? (int)NumAvalanchesLineField.GetValue(enemy)
                    : 0;
        }

        private static void SetLineLightningCount(
            EnemyDogMage enemy,
            int count)
        {
            if (NumAvalanchesLineField != null &&
                enemy != null)
            {
                NumAvalanchesLineField.SetValue(enemy, count);
            }
        }

        internal static bool IsTarget(EnemyDogMage enemy)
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
                        "3b88.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B88.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private sealed class TrackedCount
        {
            internal TrackedCount(
                EnemyDogMage enemy,
                int originalCount)
            {
                Enemy = new WeakReference(enemy);
                OriginalCount = originalCount;
            }

            internal WeakReference Enemy { get; }
            internal int OriginalCount { get; }
        }

        [HarmonyPatch(
            typeof(EnemyDogMage),
            nameof(EnemyDogMage.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyDogMage __instance)
            {
                Arm(__instance, "enabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyDogMage),
            nameof(EnemyDogMage.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyDogMage __instance)
            {
                Restore(__instance, "disabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyDogMage),
            "LineLightningAttack")]
        private static class LineLightningAttackPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyDogMage __instance)
            {
                Arm(__instance, "line attack");
            }
        }
    }
}
