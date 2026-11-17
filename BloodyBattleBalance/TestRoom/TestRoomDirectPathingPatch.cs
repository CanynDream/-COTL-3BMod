using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal static class TestRoomDirectPathingPatch
    {
        private const float WalkableInset = 2f;

        private static readonly HashSet<UnitObject> LoggedObjects =
            new HashSet<UnitObject>();

        private static bool loggedRandomTarget;
        private static bool loggedPointValidation;

        internal static void ResetLogState()
        {
            LoggedObjects.Clear();
            loggedRandomTarget = false;
            loggedPointValidation = false;
        }

        [HarmonyPatch(
            typeof(UnitObject),
            nameof(UnitObject.givePath),
            new[]
            {
                typeof(UnityEngine.Vector3),
                typeof(UnityEngine.GameObject),
                typeof(bool),
                typeof(bool)
            })]
        private static class GivePathPatch
        {
            private static void Prefix(
                UnitObject __instance,
                ref bool forceIgnoreAStar)
            {
                if (!TestRoomController.IsInTestRoom ||
                    __instance == null)
                {
                    return;
                }

                forceIgnoreAStar = true;
                if (LoggedObjects.Add(__instance))
                {
                    UnityEngine.Debug.Log(
                        $"[3B33.4] Direct test-room pathing enabled for " +
                        $"{__instance.name}.");
                }
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.GetRandomPositionInIsland))]
        private static class RandomIslandPositionPatch
        {
            private static bool Prefix(ref Vector3 __result)
            {
                Bounds bounds;
                if (!TestRoomController.IsInTestRoom ||
                    !TestRoomController.TryGetWalkableBounds(out bounds))
                {
                    return true;
                }

                var insetBounds = CreateInsetBounds(bounds);
                __result = new Vector3(
                    UnityEngine.Random.Range(
                        insetBounds.min.x,
                        insetBounds.max.x),
                    UnityEngine.Random.Range(
                        insetBounds.min.y,
                        insetBounds.max.y),
                    0f);

                if (!loggedRandomTarget)
                {
                    loggedRandomTarget = true;
                    Plugin.DebugLog(
                        "[3B38.8] Test-room random island target bounded: " +
                        $"result={__result}, " +
                        $"min={insetBounds.min}, max={insetBounds.max}.");
                }

                return false;
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.PointWithinIsland))]
        private static class IslandPointPatch
        {
            private static bool Prefix(
                Vector3 point,
                bool checkForObstacles,
                out Vector3 closestPoint,
                ref bool __result)
            {
                Bounds bounds;
                if (!TestRoomController.IsInTestRoom ||
                    !TestRoomController.TryGetWalkableBounds(out bounds))
                {
                    closestPoint = point;
                    return true;
                }

                var insetBounds = CreateInsetBounds(bounds);
                closestPoint = ClampToBounds(point, insetBounds);
                __result = Contains2D(insetBounds, point);

                if (!loggedPointValidation)
                {
                    loggedPointValidation = true;
                    Plugin.DebugLog(
                        "[3B38.8] Test-room island point resolved: " +
                        $"requested={point}, inside={__result}, " +
                        $"closest={closestPoint}, " +
                        $"min={insetBounds.min}, max={insetBounds.max}.");
                }

                return false;
            }
        }

        private static Bounds CreateInsetBounds(Bounds bounds)
        {
            var insetX = Mathf.Min(
                WalkableInset,
                bounds.extents.x * 0.5f);
            var insetY = Mathf.Min(
                WalkableInset,
                bounds.extents.y * 0.5f);
            var min = new Vector3(
                bounds.min.x + insetX,
                bounds.min.y + insetY,
                0f);
            var max = new Vector3(
                bounds.max.x - insetX,
                bounds.max.y - insetY,
                0f);
            return new Bounds(
                (min + max) * 0.5f,
                max - min);
        }

        private static bool Contains2D(Bounds bounds, Vector3 point)
        {
            return point.x >= bounds.min.x &&
                point.x <= bounds.max.x &&
                point.y >= bounds.min.y &&
                point.y <= bounds.max.y;
        }

        private static Vector3 ClampToBounds(
            Vector3 point,
            Bounds bounds)
        {
            return new Vector3(
                Mathf.Clamp(point.x, bounds.min.x, bounds.max.x),
                Mathf.Clamp(point.y, bounds.min.y, bounds.max.y),
                0f);
        }
    }
}
