using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyBloodWallerRingCycleMechanic
    {
        private const string TargetName = "Enemy Blood Waller";

        private static readonly Dictionary<int, RingState> Rings =
            new Dictionary<int, RingState>();

        private static readonly MethodInfo DestroyWallMethod =
            AccessTools.Method(
                typeof(EnemyBloodWaller),
                "DestroyWall");

        private static bool initialized;
        private static bool shuttingDown;
        private static int roundCount;
        private static int registeredWallCount;
        private static int destroyedPreviousWallCount;
        private static int consecutiveRingSuppressionCount;

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            shuttingDown = false;
            roundCount = 0;
            registeredWallCount = 0;
            destroyedPreviousWallCount = 0;
            consecutiveRingSuppressionCount = 0;
            Rings.Clear();
            Trace(
                "module initialized: " +
                "ring cap bypassed; previous-ring cleanup enabled; " +
                "consecutive-ring suppression enabled; " +
                $"destroyWallMethod={DestroyWallMethod != null}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                Rings.Clear();
            }

            Trace(
                "difficulty state changed: " +
                $"enabled={enabled}, rounds={roundCount}, " +
                $"registeredWallObservations={registeredWallCount}, " +
                $"destroyedPreviousWalls={destroyedPreviousWallCount}, " +
                $"consecutiveRingSuppressed=" +
                $"{consecutiveRingSuppressionCount}.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            initialized = false;
            Rings.Clear();
            Trace(
                "module shut down: " +
                $"rounds={roundCount}, " +
                $"registeredWallObservations={registeredWallCount}, " +
                $"destroyedPreviousWalls={destroyedPreviousWallCount}, " +
                $"consecutiveRingSuppressed=" +
                $"{consecutiveRingSuppressionCount}.");
        }

        internal static bool TryGetRingCenter(
            EnemyBloodWaller owner,
            out Vector3 center)
        {
            center = Vector3.zero;
            if (!IsEnabled ||
                owner == null ||
                !IsTarget(owner))
            {
                return false;
            }

            RingState state;
            if (!Rings.TryGetValue(
                    owner.GetInstanceID(),
                    out state) ||
                !state.HasCenter)
            {
                return false;
            }

            center = state.Center;
            return true;
        }

        internal static void RegisterRingWall(
            EnemyBloodWaller owner,
            GameObject wall)
        {
            if (!IsEnabled ||
                owner == null ||
                wall == null ||
                !IsTarget(owner) ||
                !IsSmallRingWall(wall))
            {
                return;
            }

            var state = GetState(owner);
            state.Walls.Add(wall);
            registeredWallCount++;
        }

        private static void BeginRing(
            EnemyBloodWaller owner)
        {
            var target = owner.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null)
            {
                Trace(
                    "ring round begin skipped: target missing, " +
                    $"owner={owner.name}.");
                return;
            }

            var state = GetState(owner);
            var previousWallCount =
                CountLiveWalls(state.Walls);
            for (var index = 0;
                 index < state.Walls.Count;
                 index++)
            {
                var previousWall = state.Walls[index];
                if (previousWall == null)
                {
                    continue;
                }
                DestroyPreviousWall(
                    owner,
                    previousWall);
                destroyedPreviousWallCount++;
            }
            state.Walls.Clear();
            state.Center = target.transform.position;
            state.HasCenter = true;
            roundCount++;
            Trace(
                "ring round began: " +
                $"owner={owner.name}, " +
                $"ownerId={owner.GetInstanceID()}, " +
                $"center={state.Center}, " +
                $"previousWalls={previousWallCount}, " +
                $"rounds={roundCount}, " +
                $"destroyedPreviousWalls={destroyedPreviousWallCount}.");
        }

        private static void DestroyPreviousWall(
            EnemyBloodWaller owner,
            GameObject wall)
        {
            if (DestroyWallMethod != null)
            {
                try
                {
                    DestroyWallMethod.Invoke(
                        owner,
                        new object[]
                        {
                            wall
                        });
                    return;
                }
                catch (Exception exception)
                {
                    Trace(
                        "native previous-ring wall destroy failed: " +
                        $"owner={owner.name}, wall={wall.name}, " +
                        $"error={exception}");
                }
            }

            UnityEngine.Object.Destroy(wall);
        }

        private static int CountLiveWalls(
            List<GameObject> walls)
        {
            var count = 0;
            for (var index = 0;
                 index < walls.Count;
                 index++)
            {
                if (walls[index] != null)
                {
                    count++;
                }
            }
            return count;
        }

        private static RingState GetState(
            EnemyBloodWaller owner)
        {
            var ownerId = owner.GetInstanceID();
            RingState state;
            if (!Rings.TryGetValue(ownerId, out state))
            {
                state = new RingState();
                Rings.Add(ownerId, state);
            }
            return state;
        }

        private static bool IsSmallRingWall(
            GameObject wall)
        {
            return wall != null &&
                wall.name.StartsWith(
                    "Blood Wall",
                    StringComparison.Ordinal);
        }

        private static bool IsTarget(
            EnemyBloodWaller owner)
        {
            return owner != null &&
                owner.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        owner.gameObject.name),
                    TargetName,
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
                    name = name.Substring(
                        closingBracket + 2);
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
            if (name.EndsWith(
                    CloneSuffix,
                    StringComparison.Ordinal))
            {
                name = name
                    .Substring(
                        0,
                        name.Length - CloneSuffix.Length)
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
                        "3b85.2-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyBloodWaller),
            "get_ShouldCreateWall")]
        private static class ShouldCreateWallPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyBloodWaller __instance,
                ref bool __result)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return;
                }

                var state = GetState(__instance);
                if (state.LastAttackState.HasValue &&
                    state.LastAttackState.Value ==
                    EnemyBloodWaller.BloodWallerState.CreateWall)
                {
                    consecutiveRingSuppressionCount++;
                    __result = false;
                    Trace(
                        "consecutive ring suppressed: " +
                        $"owner={__instance.name}, " +
                        $"ownerId={__instance.GetInstanceID()}, " +
                        "nextAttack=CreateBigWall, " +
                        $"suppressed=" +
                        $"{consecutiveRingSuppressionCount}.");
                    return;
                }

                BeginRing(__instance);
                __result = true;
            }
        }

        [HarmonyPatch(
            typeof(EnemyBloodWaller),
            "OnStateChange")]
        private static class OnStateChangePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyBloodWaller __instance,
                EnemyBloodWaller.BloodWallerState newState)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance) ||
                    !IsAttackState(newState))
                {
                    return;
                }

                var state = GetState(__instance);
                state.LastAttackState = newState;
                Trace(
                    "attack state observed: " +
                    $"owner={__instance.name}, " +
                    $"ownerId={__instance.GetInstanceID()}, " +
                    $"state={newState}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyBloodWaller),
            "OnDisable")]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyBloodWaller __instance)
            {
                if (__instance == null)
                {
                    return;
                }
                Rings.Remove(
                    __instance.GetInstanceID());
            }
        }

        private static bool IsAttackState(
            EnemyBloodWaller.BloodWallerState state)
        {
            return state ==
                    EnemyBloodWaller.BloodWallerState.CreateWall ||
                state ==
                    EnemyBloodWaller.BloodWallerState.CreateBigWall ||
                state ==
                    EnemyBloodWaller.BloodWallerState.CreateWallLine ||
                state ==
                    EnemyBloodWaller.BloodWallerState.CreateCloseRangeWall;
        }

        private sealed class RingState
        {
            internal readonly List<GameObject> Walls =
                new List<GameObject>();

            internal Vector3 Center;

            internal bool HasCenter;

            internal EnemyBloodWaller.BloodWallerState?
                LastAttackState;
        }
    }
}
