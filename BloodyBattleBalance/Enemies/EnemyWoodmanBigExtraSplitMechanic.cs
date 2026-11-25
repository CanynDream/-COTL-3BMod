using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWoodmanBigExtraSplitMechanic
    {
        private const string TargetName = "Enemy Woodman Big";
        private const int ExtraSplitCount = 1;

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
                "sequence 62 armed: death split count=native+1.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            Trace(
                enabled
                    ? "sequence 62 enabled by blood battle."
                    : "sequence 62 disabled by blood battle.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            initialized = false;
            Trace("sequence 62 disabled.");
        }

        internal static bool IsTarget(EnemyWoodmanBig enemy)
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
                        "3b92.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B92.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodmanBig),
            "SpawnWoodmen")]
        private static class SpawnWoodmenPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyWoodmanBig __instance,
                ref int __state)
            {
                __state = -1;
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return;
                }

                var nativeCount =
                    __instance.woodmanOnDeathCount;
                var targetCount =
                    nativeCount +
                    ExtraSplitCount;
                __state = nativeCount;
                __instance.woodmanOnDeathCount =
                    targetCount;
                Trace(
                    "62 death split expanded: " +
                    $"object={__instance.GetInstanceID()}, " +
                    $"native={nativeCount}, " +
                    $"target={targetCount}.");
            }

            [HarmonyFinalizer]
            private static Exception Finalizer(
                EnemyWoodmanBig __instance,
                int __state,
                Exception __exception)
            {
                if (__state >= 0 &&
                    __instance != null)
                {
                    __instance.woodmanOnDeathCount =
                        __state;
                    Trace(
                        "62 death split restored: " +
                        $"object={__instance.GetInstanceID()}, " +
                        $"native={__state}, " +
                        $"exception={__exception != null}.");
                }

                return __exception;
            }
        }
    }
}
