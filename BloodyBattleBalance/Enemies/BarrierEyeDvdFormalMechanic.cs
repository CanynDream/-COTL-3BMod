using BloodyBattleBalance.GameModes;
using BloodyBattleBalance.TestRoom;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class BarrierEyeDvdFormalMechanic
    {
        private const string BarrierEyeNamePrefix =
            "Enemy Barrier Eye";
        private const string FormalSpawnRootName =
            "3BMod Formal Spawned Enemies";
        private const string TraceFileName =
            "dvd-natural-runtime.log";

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B65.1] Formal-room DVD barrier-eye conversion armed: " +
                "bloody-battle natural groups only.");
            Trace("mechanic initialized.");
        }

        internal static void Shutdown()
        {
            Trace("mechanic shutdown.");
        }

        private static bool IsBarrierEye(
            BarrierEnemy barrier)
        {
            return barrier != null &&
                barrier.gameObject != null &&
                barrier.gameObject.name.StartsWith(
                    BarrierEyeNamePrefix,
                    StringComparison.Ordinal);
        }

        private static BarrierEnemy[] GetBarrierEyes(
            Transform root)
        {
            if (root == null)
            {
                return Array.Empty<BarrierEnemy>();
            }

            var all =
                root.GetComponentsInChildren<BarrierEnemy>(true);
            var count = 0;
            for (var index = 0;
                 index < all.Length;
                 index++)
            {
                if (IsBarrierEye(all[index]))
                {
                    count++;
                }
            }

            var eyes = new BarrierEnemy[count];
            var outputIndex = 0;
            for (var index = 0;
                 index < all.Length;
                 index++)
            {
                if (IsBarrierEye(all[index]))
                {
                    eyes[outputIndex++] = all[index];
                }
            }
            return eyes;
        }

        private static GameObject FindGroupRoot(
            BarrierEnemy barrier)
        {
            var current = barrier != null
                ? barrier.transform
                : null;
            while (current != null)
            {
                var eyes = GetBarrierEyes(current);
                if (eyes.Length == 3)
                {
                    var complete = true;
                    for (var index = 0;
                         index < eyes.Length;
                         index++)
                    {
                        if (eyes[index] == null ||
                            eyes[index].barrierPartner == null)
                        {
                            complete = false;
                            break;
                        }
                    }

                    if (complete)
                    {
                        return current.gameObject;
                    }
                }

                current = current.parent;
            }

            return null;
        }

        private static bool IsUnderFormalSpawnRoot(
            Transform transform)
        {
            var current = transform;
            while (current != null)
            {
                if (string.Equals(
                        current.name,
                        FormalSpawnRootName,
                        StringComparison.Ordinal))
                {
                    return true;
                }
                current = current.parent;
            }
            return false;
        }

        private static Bounds GetRoomBounds(
            Transform groupRoot,
            out Transform roomRoot,
            out string source)
        {
            roomRoot = null;
            var biome = BiomeGenerator.Instance;
            var room = biome != null
                ? biome.CurrentRoom
                : null;
            var generateRoom =
                room != null
                    ? room.generateRoom
                    : null;
            var roomCollider =
                generateRoom != null
                    ? generateRoom.RoomTransform
                    : null;
            if (roomCollider != null)
            {
                var roomBounds = roomCollider.bounds;
                if (roomBounds.size.x > 1f &&
                    roomBounds.size.y > 1f)
                {
                    roomRoot = roomCollider.transform;
                    source = "generated-room";
                    return roomBounds;
                }
            }

            var gameManager = GameManager.GetInstance();
            var cameraTarget =
                gameManager != null
                    ? gameManager.CamFollowTarget
                    : null;
            if (cameraTarget != null)
            {
                var cameraBounds =
                    cameraTarget.CameraLimitBounds;
                if (cameraBounds.size.x > 1f &&
                    cameraBounds.size.y > 1f)
                {
                    source = "camera-limit";
                    return cameraBounds;
                }
            }

            source = "16x9-fallback";
            return new Bounds(
                groupRoot != null
                    ? groupRoot.position
                    : Vector3.zero,
                new Vector3(16f, 9f, 0f));
        }

        private static IEnumerator ConfigureAfterStart(
            BarrierEnemy barrier,
            bool enabledAtGeneration)
        {
            yield return null;
            if (barrier == null ||
                barrier.gameObject == null)
            {
                Trace(
                    "target disappeared before group discovery.");
                yield break;
            }

            var groupRoot = FindGroupRoot(barrier);
            if (groupRoot == null)
            {
                Trace(
                    "group discovery rejected: " +
                    $"eye={barrier.name}, reason=no-complete-three-eye-root.");
                yield break;
            }

            if (groupRoot.GetComponent<DvdBarrierEyeGroup>() != null)
            {
                Trace(
                    "group discovery skipped existing DVD controller: " +
                    $"group={groupRoot.name}.");
                yield break;
            }

            if (!enabledAtGeneration)
            {
                Trace(
                    "group rejected by generation-time difficulty: " +
                    $"group={groupRoot.name}.");
                yield break;
            }

            if (TestRoomController.IsInTestRoom)
            {
                Trace(
                    "group rejected in test room: " +
                    $"group={groupRoot.name}.");
                yield break;
            }

            if (IsUnderFormalSpawnRoot(groupRoot.transform))
            {
                Trace(
                    "group rejected as explicit debug spawn: " +
                    $"group={groupRoot.name}.");
                yield break;
            }

            var eyes = GetBarrierEyes(groupRoot.transform);
            if (eyes.Length != 3)
            {
                Trace(
                    "group rejected by eye count: " +
                    $"group={groupRoot.name}, eyes={eyes.Length}.");
                yield break;
            }

            var allMembers =
                groupRoot
                    .GetComponentsInChildren<BarrierEnemy>(true);
            var removed = 0;
            for (var index = 0;
                 index < allMembers.Length;
                 index++)
            {
                var member = allMembers[index];
                if (member == null ||
                    IsBarrierEye(member))
                {
                    continue;
                }

                member.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(member.gameObject);
                removed++;
            }

            Transform roomRoot;
            string boundsSource;
            var bounds = GetRoomBounds(
                groupRoot.transform,
                out roomRoot,
                out boundsSource);
            var controller =
                groupRoot.GetComponent<DvdBarrierEyeGroup>();
            if (controller == null)
            {
                controller =
                    groupRoot.AddComponent<DvdBarrierEyeGroup>();
            }
            controller.Initialize(bounds, roomRoot);
            Trace(
                "[3B65.1] Formal-room DVD barrier group armed: " +
                $"group={groupRoot.name}, eyes={eyes.Length}, " +
                $"removed={removed}, bounds={bounds.size}, " +
                $"source={boundsSource}, " +
                $"roomRoot={(roomRoot != null ? roomRoot.name : "<null>")}.");
        }

        internal static void OnBarrierEnemyStarted(
            BarrierEnemy barrier)
        {
            var target = IsBarrierEye(barrier);
            var enabled = BloodyBattleDifficulty.IsEnabled;
            Trace(
                "BarrierEnemy.Start entered: " +
                $"eye={(barrier != null ? barrier.name : "<null>")}, " +
                $"target={target}, bloody={enabled}.");
            if (!target || !enabled)
            {
                return;
            }

            barrier.StartCoroutine(
                ConfigureAfterStart(
                    barrier,
                    enabledAtGeneration: true));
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
                    Path.Combine(directory, TraceFileName),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(typeof(BarrierEnemy), "Start")]
        private static class BarrierEnemyStartPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                BarrierEnemy __instance)
            {
                OnBarrierEnemyStarted(__instance);
            }
        }
    }
}
