using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWormTurretSpikeCircleMechanic
    {
        private const string TargetName =
            "Enemy Forest Burrowing Spiker Worm Variant";
        private const int SpikesPerDirection = 6;
        private const float BurrowWaitSeconds = 0f;
        private const int SpikeWaves = 2;
        private const float WaveInterval = 0f;
        private const float ClockwiseOffsetPerSpike = 10f;

        private sealed class MechanicState
        {
            internal bool Applied;
            internal bool BypassTwoWaveWrapper;
            internal bool LoggedApply;
            internal float OriginalMoveDelay;
            internal int WaveIndex;
        }

        private static readonly ConditionalWeakTable<
            EnemyWormTurret,
            MechanicState> States =
                new ConditionalWeakTable<
                    EnemyWormTurret,
                    MechanicState>();

        private static readonly List<EnemyWormTurret> ActiveEnemies =
            new List<EnemyWormTurret>(8);

        private static readonly MethodInfo GetSpawnSpikeMethod =
            AccessTools.Method(
                typeof(EnemyWormTurret),
                "GetSpawnSpike");

        private static readonly MethodInfo SpawnSpikesInDirectionsMethod =
            AccessTools.Method(
                typeof(EnemyWormTurret),
                "SpawnSpikesInDirectionsIE");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            if (GetSpawnSpikeMethod == null ||
                SpawnSpikesInDirectionsMethod == null)
            {
                Debug.LogError(
                    "[3B51.1] EnemyWormTurret spike methods were " +
                    "not found; sequence 83 spike replacement " +
                    "will be skipped.");
                return;
            }

            Plugin.DebugLog(
                "[3B51.1] Sequence 83 spike circle armed: " +
                $"target={TargetName}, directions=6, " +
                $"spikesPerDirection={SpikesPerDirection}, " +
                $"waves={SpikeWaves}, " +
                $"waveInterval={WaveInterval:F1}s, " +
                $"clockwiseStep={ClockwiseOffsetPerSpike:F1}deg, " +
                $"burrowWait={BurrowWaitSeconds:F1}s, " +
                "layout=fan from native radial distances.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
                return;
            }

            foreach (var health in Health.team2)
            {
                if (health == null)
                {
                    continue;
                }

                var enemy =
                    health.GetComponent<EnemyWormTurret>();
                if (IsTarget(enemy) &&
                    enemy.health != null &&
                    enemy.health.CurrentHP > 0f)
                {
                    ApplyBurrowWait(enemy);
                }
            }
        }

        internal static void Shutdown()
        {
            RestoreAll("plugin shutdown");
        }

        private static MechanicState GetState(
            EnemyWormTurret enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static string NormalizeTargetName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();

            // Test-room spawns prefix the prefab name with "[index]".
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

            // Test-room batches append " (instance/count)".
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
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static bool IsTarget(EnemyWormTurret enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void Maintain(EnemyWormTurret enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            if (IsEnabled)
            {
                ApplyBurrowWait(enemy);
            }
            else
            {
                Restore(enemy);
            }
        }

        private static void ApplyBurrowWait(
            EnemyWormTurret enemy)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.Applied)
            {
                state.OriginalMoveDelay = enemy.MoveDelay;
                state.Applied = true;
            }

            enemy.MoveDelay = BurrowWaitSeconds;
            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            if (!state.LoggedApply)
            {
                state.LoggedApply = true;
                Plugin.DebugLog(
                    "[3B51.1] Sequence 83 burrow wait armed: " +
                    $"enemy={enemy.name}, " +
                    $"native={state.OriginalMoveDelay:F2}s, " +
                    $"enhanced={enemy.MoveDelay:F2}s.");
            }
        }

        private static void Restore(EnemyWormTurret enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.Applied)
            {
                enemy.MoveDelay = state.OriginalMoveDelay;
                state.Applied = false;
            }
            ActiveEnemies.Remove(enemy);
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveEnemies.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveEnemies[index];
                if (enemy == null)
                {
                    ActiveEnemies.RemoveAt(index);
                    continue;
                }

                Restore(enemy);
            }

            Plugin.DebugLog(
                $"[3B51.1] Sequence 83 spike circle restored: " +
                $"reason={reason}.");
        }

        private static IEnumerator RunTwoSpikeWavesIE(
            EnemyWormTurret enemy,
            IEnumerator firstWave,
            int amount,
            float delayBetweenSpikes,
            float distanceBetweenSpikes)
        {
            var state = GetState(enemy);
            state.WaveIndex = 0;
            Plugin.DebugLog(
                "[3B51.1] Sequence 83 first spike wave: " +
                $"enemy={enemy.name}, time={Time.time:F3}, " +
                $"directions={amount}, " +
                $"spikesPerDirection={SpikesPerDirection}, " +
                "offsetDirection=clockwise.");
            yield return enemy.StartCoroutine(firstWave);

            if (!IsEnabled)
            {
                state.WaveIndex = 0;
                yield break;
            }

            var elapsed = 0f;
            while ((elapsed +=
                    Time.deltaTime *
                    enemy.Spine.timeScale) <
                WaveInterval)
            {
                if (!IsEnabled)
                {
                    state.WaveIndex = 0;
                    yield break;
                }
                yield return null;
            }

            Plugin.DebugLog(
                "[3B51.1] Sequence 83 second spike wave: " +
                $"enemy={enemy.name}, time={Time.time:F3}, " +
                $"gap={WaveInterval:F1}s, " +
                $"directions={amount}, " +
                $"spikesPerDirection={SpikesPerDirection}, " +
                "offsetDirection=counterClockwise.");
            state.WaveIndex = 1;
            state.BypassTwoWaveWrapper = true;
            IEnumerator secondWave;
            try
            {
                secondWave =
                    SpawnSpikesInDirectionsMethod.Invoke(
                        enemy,
                        new object[]
                        {
                            amount,
                            delayBetweenSpikes,
                            distanceBetweenSpikes
                        }) as IEnumerator;
            }
            catch (Exception exception)
            {
                state.BypassTwoWaveWrapper = false;
                state.WaveIndex = 0;
                Debug.LogError(
                    "[3B51.1] Could not create the second " +
                    $"spike wave: {exception}");
                yield break;
            }
            state.BypassTwoWaveWrapper = false;

            if (secondWave == null)
            {
                state.WaveIndex = 0;
                Debug.LogError(
                    "[3B51.1] The native spike-circle coroutine " +
                    "was null for the second wave.");
                yield break;
            }

            yield return enemy.StartCoroutine(secondWave);
            state.WaveIndex = 0;
        }

        private static IEnumerator SpawnSixSpikeRowIE(
            EnemyWormTurret enemy,
            Vector3 direction,
            float delayBetweenSpikes,
            float distanceBetweenSpikes)
        {
            if (GetSpawnSpikeMethod == null)
            {
                yield break;
            }

            var startPosition = enemy.transform.position;
            var state = GetState(enemy);
            var waveIndex =
                Mathf.Clamp(state.WaveIndex, 0, SpikeWaves - 1);
            var offsetSign = waveIndex == 0 ? -1f : 1f;
            var lastOffset =
                offsetSign *
                ClockwiseOffsetPerSpike *
                (SpikesPerDirection - 1);
            var directionDegrees =
                Mathf.Atan2(direction.y, direction.x) *
                Mathf.Rad2Deg;
            Plugin.DebugLog(
                "[3B51.1] Sequence 83 spike row: " +
                $"enemy={enemy.name}, " +
                $"time={Time.time:F3}, " +
                $"wave={waveIndex + 1}, " +
                $"direction={directionDegrees:F2}deg, " +
                $"spikes={SpikesPerDirection}, " +
                $"spacing={distanceBetweenSpikes:F2}, " +
                $"interval={delayBetweenSpikes:F2}s, " +
                $"offsetStep={offsetSign * ClockwiseOffsetPerSpike:F1}deg, " +
                $"lastOffset={lastOffset:F1}deg.");

            for (var index = 0;
                 index < SpikesPerDirection;
                 index++)
            {
                if (!IsEnabled)
                {
                    yield break;
                }

                GameObject spike;
                try
                {
                    spike =
                        GetSpawnSpikeMethod.Invoke(
                            enemy,
                            null) as GameObject;
                }
                catch (Exception exception)
                {
                    Debug.LogError(
                        "[3B51.1] Could not spawn a sequence 83 " +
                        $"spike: {exception}");
                    yield break;
                }

                if (spike == null)
                {
                    Debug.LogError(
                        "[3B51.1] Native GetSpawnSpike returned " +
                        "null; the spike row was stopped.");
                    yield break;
                }

                // GetSpawnSpike does not set this flag, while the native
                // trail path does. Without it the spike animation can
                // remain visible after its one-shot lifetime.
                var deactivator =
                    spike.GetComponentInChildren<
                        SimpleSpineDeactivateAfterPlay>(true);
                if (deactivator != null)
                {
                    deactivator.RecycleOnComplete = true;
                }
                else
                {
                    Plugin.DebugLog(
                        "[3B51.1] Sequence 83 spike lifetime " +
                        $"controller missing: spike={spike.name}.");
                }

                var spikeOffset =
                    offsetSign *
                    ClockwiseOffsetPerSpike *
                    index;
                var spikeDirection =
                    Quaternion.Euler(
                        0f,
                        0f,
                        spikeOffset) *
                    direction;
                spike.transform.position =
                    startPosition +
                    spikeDirection *
                        (index *
                         distanceBetweenSpikes);

                var elapsed = 0f;
                while ((elapsed +=
                        Time.deltaTime *
                        enemy.Spine.timeScale) <
                    delayBetweenSpikes)
                {
                    yield return null;
                }
            }
        }

        [HarmonyPatch(typeof(EnemyWormTurret), nameof(EnemyWormTurret.OnEnable))]
        private static class ApplyOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                Maintain(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyWormTurret), nameof(EnemyWormTurret.Update))]
        private static class MaintainDifficultyStatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                Maintain(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyWormTurret), nameof(EnemyWormTurret.OnDisable))]
        private static class RestoreOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance)
            {
                if (IsTarget(__instance))
                {
                    Restore(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            "SpawnSpikesInDirectionsIE")]
        private static class TwoWaveSpikeCirclePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyWormTurret __instance,
                int amount,
                float delayBetweenSpikes,
                float distanceBetweenSpikes)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return;
                }

                var state = GetState(__instance);
                Plugin.DebugLog(
                    "[3B51.1] Sequence 83 spike circle: " +
                    $"enemy={__instance.name}, " +
                    $"time={Time.time:F3}, " +
                    $"wave={state.WaveIndex + 1}, " +
                    $"directions={amount}, " +
                    $"spikesPerDirection={SpikesPerDirection}, " +
                    $"interval={delayBetweenSpikes:F2}s, " +
                    $"spacing={distanceBetweenSpikes:F2}.");
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyWormTurret __instance,
                int amount,
                float delayBetweenSpikes,
                float distanceBetweenSpikes,
                ref IEnumerator __result)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance) ||
                    GetSpawnSpikeMethod == null ||
                    SpawnSpikesInDirectionsMethod == null ||
                    __result == null)
                {
                    return;
                }

                var state = GetState(__instance);
                if (state.BypassTwoWaveWrapper)
                {
                    return;
                }

                __result = RunTwoSpikeWavesIE(
                    __instance,
                    __result,
                    amount,
                    delayBetweenSpikes,
                    distanceBetweenSpikes);
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            nameof(EnemyWormTurret.ShootSpikesInDirectionIE))]
        private static class SixSpikesPerDirectionPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyWormTurret __instance,
                Vector3 direction,
                float delayBetweenSpikes,
                float distanceBetweenSpikes,
                ref IEnumerator __result)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance) ||
                    GetSpawnSpikeMethod == null)
                {
                    return true;
                }

                __result = SpawnSixSpikeRowIE(
                    __instance,
                    direction,
                    delayBetweenSpikes,
                    distanceBetweenSpikes);
                return false;
            }
        }
    }
}
