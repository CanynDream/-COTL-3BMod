using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySegmentedWormSegmentSpeedMechanic
    {
        private const int FullSegmentCount = 10;
        private const float FastestCycleFactor = 0.5f;
        private const float MinimumIdleFrequency = 0.01f;

        private sealed class TraceState
        {
            internal int LastLiveCount = -1;
            internal float LastBaseFrequency = float.NaN;
            internal float LastAppliedFrequency = float.NaN;
        }

        private static readonly ConditionalWeakTable<
            EnemySegmentedWorm,
            TraceState> TraceStates =
                new ConditionalWeakTable<
                    EnemySegmentedWorm,
                    TraceState>();

        private static bool initialized;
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
                "[3B86.1] Sequence 33 segment speed armed: " +
                "dash idle interval scales with live segment count.");
            Trace("segment speed armed.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            Trace(
                enabled
                    ? "blood battle enabled."
                    : "blood battle disabled; native frequency restored.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            initialized = false;
            Trace("segment speed disabled.");
        }

        private static float ScaleFrequency(
            EnemySegmentedWorm enemy,
            EnemySegmentedWormManager manager,
            float baseFrequency,
            int liveSegmentCount)
        {
            if (enemy == null ||
                manager == null ||
                float.IsNaN(baseFrequency) ||
                float.IsInfinity(baseFrequency))
            {
                return baseFrequency;
            }

            var segmentCount = Mathf.Clamp(
                liveSegmentCount,
                1,
                FullSegmentCount);
            var segmentProgress =
                (segmentCount - 1f) /
                (FullSegmentCount - 1f);
            var cycleMultiplier = Mathf.Lerp(
                FastestCycleFactor,
                1f,
                segmentProgress);
            var fullCycle =
                baseFrequency + manager.TelegraphTime;
            var nativeTelegraph =
                PredictTelegraphSeconds(
                    manager,
                    segmentCount);
            var targetCycle = fullCycle * cycleMultiplier;
            var frequency = Mathf.Max(
                MinimumIdleFrequency,
                targetCycle - nativeTelegraph);
            TraceIfChanged(
                enemy,
                segmentCount,
                baseFrequency,
                frequency,
                nativeTelegraph,
                targetCycle);
            return frequency;
        }

        private static float PredictTelegraphSeconds(
            EnemySegmentedWormManager manager,
            int liveSegmentCount)
        {
            var children = Mathf.Max(0, liveSegmentCount - 1);
            if (children == 0)
            {
                return manager.SingleTelegraphTime;
            }
            if (children < 5)
            {
                return manager.TelegraphTime -
                    children * 0.05f;
            }

            return manager.TelegraphTime;
        }

        private static void TraceIfChanged(
            EnemySegmentedWorm enemy,
            int liveSegmentCount,
            float baseFrequency,
            float frequency,
            float nativeTelegraph,
            float targetCycle)
        {
            var state = TraceStates.GetOrCreateValue(enemy);
            if (state.LastLiveCount == liveSegmentCount &&
                Mathf.Approximately(
                    state.LastBaseFrequency,
                    baseFrequency) &&
                Mathf.Approximately(
                    state.LastAppliedFrequency,
                    frequency))
            {
                return;
            }

            state.LastLiveCount = liveSegmentCount;
            state.LastBaseFrequency = baseFrequency;
            state.LastAppliedFrequency = frequency;
            Trace(
                "dash interval scaled: " +
                $"object={enemy.GetInstanceID()}, " +
                $"liveSegments={liveSegmentCount}, " +
                $"frequency={baseFrequency:F3}->{frequency:F3}, " +
                $"telegraph={nativeTelegraph:F3}, " +
                $"targetCycle={targetCycle:F3}.");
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
                        "3b86.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemySegmentedWorm),
            "get_CurrentMoveFrequency")]
        private static class CurrentMoveFrequencyPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySegmentedWorm __instance,
                ref float __result)
            {
                if (!IsEnabled ||
                    !EnemySegmentedWormHeadSuccessionMechanic
                        .IsTargetHead(__instance))
                {
                    return;
                }

                var manager =
                    __instance.GetComponentInParent<
                        EnemySegmentedWormManager>();
                var liveSegmentCount =
                    EnemySegmentedWormHeadSuccessionMechanic
                        .CountLiveSegments(manager);
                if (liveSegmentCount <= 0)
                {
                    return;
                }

                __result = ScaleFrequency(
                    __instance,
                    manager,
                    __result,
                    liveSegmentCount);
            }
        }
    }
}
