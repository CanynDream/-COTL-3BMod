using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySegmentedWormHeadSuccessionMechanic
    {
        private const string TargetRootName =
            "Enemy Fire Segmented Worm";
        private const int ExpectedSegmentCount = 10;

        private sealed class CorpseState
        {
            internal SpawnDeadBodyOnDeath Source;
            internal DeadBodySliding Prefab;
            internal float Speed;
            internal bool SourceWasEnabled;
            internal bool CorpseSpawned;
        }

        private static readonly ConditionalWeakTable<
            EnemySegmentedWormManager,
            CorpseState> CorpseStates =
                new ConditionalWeakTable<
                    EnemySegmentedWormManager,
                    CorpseState>();

        private static readonly List<WeakReference> ActiveManagers =
            new List<WeakReference>(4);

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
                "[3B86.0] Sequence 33 head succession armed: " +
                "current head only, native next-head promotion.");
            Trace("head succession armed.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll(
                    "blood battle disabled",
                    keepManagers: true);
                Trace(
                    "blood battle disabled; native cascade restored.");
                return;
            }

            ArmAll("blood battle enabled");
            Trace(
                "blood battle enabled; final-corpse takeover re-armed.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll(
                "plugin shutdown",
                keepManagers: false);
            ActiveManagers.Clear();
            initialized = false;
            Trace("head succession disabled.");
        }

        private static string NormalizeTargetName(string rawName)
        {
            return EnemyTargetName.Normalize(rawName);
        }

        private static bool IsTargetManager(
            EnemySegmentedWormManager manager)
        {
            return manager != null &&
                manager.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(manager.gameObject.name),
                    TargetRootName,
                    StringComparison.Ordinal) &&
                manager.WormSegments != null &&
                manager.WormSegments.Length == ExpectedSegmentCount;
        }

        internal static bool IsTargetHead(EnemySegmentedWorm enemy)
        {
            if (enemy == null ||
                enemy.gameObject == null ||
                !enemy.IsHead())
            {
                return false;
            }

            var manager =
                enemy.GetComponentInParent<EnemySegmentedWormManager>();
            if (!IsTargetManager(manager))
            {
                return false;
            }

            var segments = manager.WormSegments;
            return segments != null &&
                Array.IndexOf(segments, enemy) >= 0;
        }

        private static int CountOtherLiveSegments(
            EnemySegmentedWormManager manager,
            EnemySegmentedWorm currentHead)
        {
            if (manager == null ||
                currentHead == null)
            {
                return 0;
            }

            var segments = manager.WormSegments;
            if (segments == null)
            {
                return 0;
            }

            var liveCount = 0;
            for (var index = 0;
                 index < segments.Length;
                 index++)
            {
                var segment = segments[index];
                if (segment != null &&
                    segment != currentHead &&
                    segment.health != null &&
                    segment.health.HP > 0f)
                {
                    liveCount++;
                }
            }

            return liveCount;
        }

        internal static int CountLiveSegments(
            EnemySegmentedWormManager manager)
        {
            if (manager == null)
            {
                return 0;
            }

            var segments = manager.WormSegments;
            if (segments == null)
            {
                return 0;
            }

            var liveCount = 0;
            for (var index = 0;
                 index < segments.Length;
                 index++)
            {
                var segment = segments[index];
                if (segment != null &&
                    segment.health != null &&
                    segment.health.HP > 0f)
                {
                    liveCount++;
                }
            }

            return liveCount;
        }

        private static int FindNextLiveSegment(
            EnemySegmentedWormManager manager,
            EnemySegmentedWorm currentHead)
        {
            if (manager == null ||
                currentHead == null)
            {
                return -1;
            }

            var segments = manager.WormSegments;
            if (segments == null)
            {
                return -1;
            }

            var currentIndex =
                Array.IndexOf(segments, currentHead);
            for (var index = currentIndex + 1;
                 index > 0 && index < segments.Length;
                 index++)
            {
                var segment = segments[index];
                if (segment != null &&
                    segment.health != null &&
                    segment.health.HP > 0f)
                {
                    return index;
                }
            }

            return -1;
        }

        private static void TrackManager(
            EnemySegmentedWormManager manager)
        {
            for (var index = ActiveManagers.Count - 1;
                 index >= 0;
                 index--)
            {
                var candidate =
                    ActiveManagers[index].Target
                        as EnemySegmentedWormManager;
                if (candidate == null)
                {
                    ActiveManagers.RemoveAt(index);
                    continue;
                }
                if (candidate == manager)
                {
                    return;
                }
            }

            ActiveManagers.Add(new WeakReference(manager));
        }

        private static void ArmAll(string reason)
        {
            if (!IsEnabled)
            {
                return;
            }

            for (var index = ActiveManagers.Count - 1;
                 index >= 0;
                 index--)
            {
                var manager =
                    ActiveManagers[index].Target
                        as EnemySegmentedWormManager;
                if (manager == null)
                {
                    ActiveManagers.RemoveAt(index);
                    continue;
                }

                ArmCorpseState(manager);
                Trace(
                    "corpse takeover re-armed: " +
                    $"object={manager.GetInstanceID()}, " +
                    $"reason={reason}.");
            }
        }

        private static void ArmCorpseState(
            EnemySegmentedWormManager manager)
        {
            if (!IsEnabled || !IsTargetManager(manager))
            {
                return;
            }

            CorpseState state;
            if (CorpseStates.TryGetValue(manager, out state))
            {
                return;
            }

            var firstSegment = manager.WormSegments[0];
            if (firstSegment == null)
            {
                return;
            }

            var source =
                firstSegment.GetComponent<SpawnDeadBodyOnDeath>();
            if (source == null ||
                source.deadBodySliding == null)
            {
                Trace(
                    "corpse state skipped: " +
                    $"object={manager.GetInstanceID()}, " +
                    $"source={(source != null)}, " +
                    $"prefab={(source != null && source.deadBodySliding != null)}.");
                return;
            }

            state = new CorpseState
            {
                Source = source,
                Prefab = source.deadBodySliding,
                Speed = source.Speed,
                SourceWasEnabled = source.enabled
            };
            CorpseStates.Add(manager, state);
            TrackManager(manager);

            // The native component is only present on segment 0 and therefore
            // drops a corpse on the first head death. Disable that instance
            // subscription and replay its prefab/Speed on the final death.
            source.enabled = false;
            Trace(
                "corpse deferred to final segment: " +
                $"object={manager.GetInstanceID()}, " +
                $"prefab={state.Prefab.name}, " +
                $"speed={state.Speed:F1}.");
        }

        private static void RestoreAll(
            string reason,
            bool keepManagers)
        {
            for (var index = ActiveManagers.Count - 1;
                 index >= 0;
                 index--)
            {
                var manager =
                    ActiveManagers[index].Target
                        as EnemySegmentedWormManager;
                if (manager == null)
                {
                    ActiveManagers.RemoveAt(index);
                    continue;
                }

                CorpseState state;
                if (!CorpseStates.TryGetValue(manager, out state))
                {
                    if (!keepManagers)
                    {
                        ActiveManagers.RemoveAt(index);
                    }
                    continue;
                }
                CorpseStates.Remove(manager);

                try
                {
                    if (state.Source != null &&
                        state.SourceWasEnabled)
                    {
                        state.Source.enabled = true;
                    }
                }
                catch (Exception exception)
                {
                    Trace(
                        "corpse restore failed: " +
                        $"object={manager.GetInstanceID()}, " +
                        $"reason={reason}, " +
                        $"error={exception.GetType().Name}.");
                }

                if (!keepManagers)
                {
                    ActiveManagers.RemoveAt(index);
                }
            }
        }

        private static void TrySpawnFinalCorpse(
            EnemySegmentedWormManager manager,
            EnemySegmentedWorm currentHead,
            GameObject attacker)
        {
            CorpseState state;
            if (manager == null ||
                currentHead == null ||
                !CorpseStates.TryGetValue(manager, out state) ||
                state.CorpseSpawned ||
                state.Prefab == null)
            {
                return;
            }

            try
            {
                var corpseObject =
                    ObjectPoolExtensions.Spawn(
                        state.Prefab.gameObject);
                if (corpseObject == null)
                {
                    return;
                }

                var sliding =
                    corpseObject.GetComponent<DeadBodySliding>();
                var position = currentHead.transform.position;
                corpseObject.transform.position =
                    new Vector3(position.x, position.y, 0f);
                corpseObject.transform.SetParent(
                    currentHead.transform.parent);

                var player =
                    PlayerFarming.GetPlayerFarmingComponent(attacker);
                var hasSkullTrinket =
                    TrinketManager.HasTrinket(
                        TarotCards.Card.Skull,
                        player);
                if (sliding != null &&
                    attacker != null)
                {
                    sliding.Init(
                        currentHead.gameObject,
                        Utils.GetAngle(
                            attacker.transform.position,
                            currentHead.transform.position),
                        state.Speed,
                        hasSkullTrinket);
                }

                state.CorpseSpawned = true;
                Trace(
                    "final corpse spawned: " +
                    $"object={manager.GetInstanceID()}, " +
                    $"segment={currentHead.GetInstanceID()}, " +
                    $"prefab={state.Prefab.name}.");
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "[3B86.0] Could not spawn final segmented-worm " +
                    $"corpse: {exception}");
                Trace(
                    "final corpse failed: " +
                    $"object={manager.GetInstanceID()}, " +
                    $"error={exception.GetType().Name}.");
            }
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
                        "3b86.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemySegmentedWormManager),
            "SetupWorm")]
        private static class EnemyManagerSetupPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySegmentedWormManager __instance)
            {
                ArmCorpseState(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySegmentedWorm),
            nameof(EnemySegmentedWorm.OnDie))]
        private static class EnemyOnDiePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemySegmentedWorm __instance,
                GameObject Attacker)
            {
                if (__instance == null ||
                    !IsTargetHead(__instance))
                {
                    return;
                }

                if (!IsEnabled)
                {
                    Trace(
                        "head death gate rejected: " +
                        $"object={__instance.GetInstanceID()}, " +
                        "reason=feature disabled.");
                    return;
                }

                var manager =
                    __instance.GetComponentInParent<
                        EnemySegmentedWormManager>();
                var nextIndex = FindNextLiveSegment(
                    manager,
                    __instance);
                var otherLiveSegments =
                    CountOtherLiveSegments(
                        manager,
                        __instance);
                if (otherLiveSegments == 0)
                {
                    TrySpawnFinalCorpse(
                        manager,
                        __instance,
                        Attacker);
                }

                var tails = __instance.TailSegments;
                if (tails == null ||
                    tails.Count == 0)
                {
                    Trace(
                        "last head death kept native path: " +
                        $"object={__instance.GetInstanceID()}, " +
                        $"otherLiveSegments={otherLiveSegments}.");
                    return;
                }

                var detachedCount = tails.Count;
                tails.Clear();
                Trace(
                    "head death detached tails: " +
                    $"object={__instance.GetInstanceID()}, " +
                    $"detached={detachedCount}, " +
                    $"otherLiveSegments={otherLiveSegments}, " +
                    $"nextIndex={nextIndex}, " +
                    "nextVia=native RecalculateSegments.");
            }
        }
    }
}
