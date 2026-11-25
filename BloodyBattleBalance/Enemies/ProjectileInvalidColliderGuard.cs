using BloodyBattleBalance.GameModes;
using BepInEx;
using HarmonyLib;
using System;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class ProjectileInvalidColliderGuard
    {
        private static int ignoredCount;

        internal static void Reset(string reason)
        {
            if (ignoredCount > 0)
            {
                Trace(
                    "invalid collider guard reset: " +
                    $"ignored={ignoredCount}, reason={reason}.");
            }
            ignoredCount = 0;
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
                        "projectile-invalid-collider-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnRayEnter2D",
            new[] { typeof(Collider2D) })]
        private static class OnRayEnter2DGuardPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(Collider2D collider)
            {
                if (!BloodyBattleDifficulty.IsEnabled ||
                    collider != null)
                {
                    return true;
                }

                ignoredCount++;
                if (ignoredCount == 1 ||
                    ignoredCount % 50 == 0)
                {
                    Trace(
                        "invalid projectile collider ignored: " +
                        $"count={ignoredCount}.");
                }
                return false;
            }
        }
    }
}
