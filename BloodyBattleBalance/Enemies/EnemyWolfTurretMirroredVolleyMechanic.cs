using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWolfTurretMirroredVolleyMechanic
    {
        private static readonly AccessTools.FieldRef<
            EnemyWolfTurret,
            int> AlternateShotSide =
                AccessTools.FieldRefAccess<
                    EnemyWolfTurret,
                    int>(
                        "AlternateShotSide");

        private static readonly Action<
            EnemyWolfTurret,
            EnemyWolfTurret.TurretCustomPattern,
            int,
            Vector3> SpawnArrowPair =
                (Action<
                    EnemyWolfTurret,
                    EnemyWolfTurret.TurretCustomPattern,
                    int,
                    Vector3>)Delegate.CreateDelegate(
                        typeof(Action<
                            EnemyWolfTurret,
                            EnemyWolfTurret.TurretCustomPattern,
                            int,
                            Vector3>),
                        AccessTools.Method(
                            typeof(EnemyWolfTurret),
                            "SpawnArrowPair"));

        private static bool invokingNative;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B74.0] Wolf turret mirrored volley armed: " +
                "current and opposite sides fire in the same call.");
            Trace(
                "initialize: " +
                $"activeMode={IsEnabled}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                invokingNative = false;
                Trace("disabled.");
            }
        }

        internal static void Shutdown()
        {
            invokingNative = false;
            Trace("shutdown.");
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
                        "3b74.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyWolfTurret),
            "SpawnArrowPair")]
        private static class SpawnArrowPairPatch
        {
            private static bool Prefix(
                EnemyWolfTurret __instance,
                EnemyWolfTurret.TurretCustomPattern pattern,
                int shotIndex,
                Vector3 targetPosition)
            {
                if (!IsEnabled ||
                    __instance == null ||
                    pattern == null ||
                    !__instance.AlternateShots ||
                    invokingNative)
                {
                    return true;
                }

                var originalSide =
                    AlternateShotSide(__instance);
                invokingNative = true;
                try
                {
                    AlternateShotSide(__instance) =
                        originalSide;
                    SpawnArrowPair(
                        __instance,
                        pattern,
                        shotIndex,
                        targetPosition);

                    AlternateShotSide(__instance) =
                        -originalSide;
                    SpawnArrowPair(
                        __instance,
                        pattern,
                        shotIndex,
                        targetPosition);
                }
                finally
                {
                    AlternateShotSide(__instance) =
                        originalSide;
                    invokingNative = false;
                }

                if (shotIndex == 1)
                {
                    Trace(
                        "mirrorVolley: " +
                        $"turretId={__instance.GetInstanceID()} " +
                        $"shots={pattern.ShotsToFire} " +
                        $"interval={pattern.TimeBetweenShooting:F3}s " +
                        $"rowDistance={pattern.rowDistance:F3} " +
                        $"rowAngle={pattern.rowAngle:F1} " +
                        $"currentSide={originalSide} " +
                        $"mirrorSide={-originalSide}.");
                }
                return false;
            }
        }
    }
}
