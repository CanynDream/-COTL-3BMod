using HarmonyLib;
using MMBiomeGeneration;
using MMRoomGeneration;
using MMTools;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodyBattleBalance.Diagnostics
{
    internal static class RoomTransitionDiagnostics
    {
        private const string Prefix = "[ROOM-TRACE]";
        private const string TraceFileName = "room-transition-black.runtime.log";
        private const float HeartbeatSeconds = 2f;

        private static int transitionSerial;
        private static bool transitionTracked;
        private static float transitionStartedAt;
        private static float stageStartedAt;
        private static float nextHeartbeatAt;
        private static string stage = "idle";

        internal static void Tick()
        {
            if (!transitionTracked ||
                !Plugin.EnableRuntimeTraces)
            {
                return;
            }

            var now = Time.realtimeSinceStartup;
            if (now < nextHeartbeatAt)
            {
                return;
            }

            nextHeartbeatAt = now + HeartbeatSeconds;
            Trace(
                "heartbeat: " +
                $"transition={transitionSerial}, " +
                $"elapsed={now - transitionStartedAt:F2}s, " +
                $"stage={stage}, " +
                $"stageElapsed={now - stageStartedAt:F2}s, " +
                $"isPlaying={MMTransition.IsPlaying}, " +
                $"canResume={MMTransition.CanResume}, " +
                $"scene={SceneManager.GetActiveScene().name}, " +
                $"frame={Time.frameCount}.");
        }

        internal static void Reset(string reason)
        {
            if (transitionTracked)
            {
                Trace(
                    "reset: " +
                    $"transition={transitionSerial}, " +
                    $"stage={stage}, reason={reason}.");
            }

            transitionTracked = false;
            transitionStartedAt = 0f;
            stageStartedAt = 0f;
            nextHeartbeatAt = 0f;
            stage = "idle";
        }

        private static void Begin(
            MMTransition.TransitionType transitionType,
            MMTransition.Effect effect,
            string sceneToLoad,
            float duration)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            if (!transitionTracked)
            {
                transitionSerial++;
                transitionStartedAt = Time.realtimeSinceStartup;
                transitionTracked = true;
            }

            stage = "transition-shown";
            stageStartedAt = Time.realtimeSinceStartup;
            nextHeartbeatAt = stageStartedAt + HeartbeatSeconds;
            Trace(
                "begin: " +
                $"transition={transitionSerial}, " +
                $"type={transitionType}, effect={effect}, " +
                $"sceneToLoad={Describe(sceneToLoad)}, " +
                $"duration={duration:F2}, " +
                $"wasPlaying={MMTransition.IsPlaying}, " +
                $"activeScene={SceneManager.GetActiveScene().name}.");
        }

        private static void MarkStage(string nextStage)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            if (!transitionTracked)
            {
                transitionSerial++;
                transitionStartedAt = Time.realtimeSinceStartup;
                transitionTracked = true;
            }

            var now = Time.realtimeSinceStartup;
            var previousStage = stage;
            stage = nextStage;
            stageStartedAt = now;
            nextHeartbeatAt = now + HeartbeatSeconds;
            Trace(
                "stage: " +
                $"transition={transitionSerial}, " +
                $"{previousStage} -> {nextStage}, " +
                $"isPlaying={MMTransition.IsPlaying}, " +
                $"room={DescribeRoom()}.");
        }

        private static void Complete(string reason)
        {
            if (!transitionTracked ||
                !Plugin.EnableRuntimeTraces)
            {
                return;
            }

            var now = Time.realtimeSinceStartup;
            Trace(
                "complete: " +
                $"transition={transitionSerial}, " +
                $"stage={stage}, reason={reason}, " +
                $"elapsed={now - transitionStartedAt:F2}s, " +
                $"isPlaying={MMTransition.IsPlaying}, " +
                $"room={DescribeRoom()}.");
            transitionTracked = false;
            stage = "idle";
            stageStartedAt = now;
            nextHeartbeatAt = 0f;
        }

        private static string DescribeRoom()
        {
            var generator = BiomeGenerator.Instance;
            var room = generator != null
                ? generator.CurrentRoom
                : null;
            if (room == null)
            {
                return "<none>";
            }

            return
                $"({room.x},{room.y}) " +
                $"path={Describe(room.GameObjectPath)}";
        }

        private static string Describe(string value)
        {
            return string.IsNullOrEmpty(value)
                ? "<empty>"
                : value;
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            var line =
                $"{Prefix} {message} " +
                $"utc={DateTime.UtcNow:O}";
            Plugin.Log?.LogInfo(line);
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
                    $"{line}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(typeof(MMTransition), nameof(MMTransition.Show))]
        private static class ShowPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                MMTransition.TransitionType transitionType,
                MMTransition.Effect effect,
                string SceneToLoad,
                float Duration)
            {
                Begin(
                    transitionType,
                    effect,
                    SceneToLoad,
                    Duration);
            }
        }

        [HarmonyPatch(
            typeof(MMTransition),
            nameof(MMTransition.ResumePlay),
            new Type[0])]
        private static class ResumePlayPatch
        {
            [HarmonyPrefix]
            private static void Prefix()
            {
                Complete("resume-play");
            }
        }

        [HarmonyPatch(
            typeof(MMTransition),
            nameof(MMTransition.ResumePlay),
            new[]
            {
                typeof(Action),
                typeof(bool),
                typeof(bool)
            })]
        private static class ResumePlayWithCallbackPatch
        {
            [HarmonyPrefix]
            private static void Prefix()
            {
                Complete("resume-play-with-callback");
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.ChangeRoom),
            new[]
            {
                typeof(int),
                typeof(int)
            })]
        private static class ChangeRoomCoordinatesPatch
        {
            [HarmonyPrefix]
            private static void Prefix(int X, int Y)
            {
                MarkStage(
                    $"change-room({X},{Y})");
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.ChangeRoom),
            new[] { typeof(Vector2Int) })]
        private static class ChangeRoomDirectionPatch
        {
            [HarmonyPrefix]
            private static void Prefix(Vector2Int Direction)
            {
                MarkStage(
                    $"change-room(direction={Direction})");
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            "ChangeRoomRoutine")]
        private static class ChangeRoomRoutinePatch
        {
            [HarmonyPrefix]
            private static void Prefix(BiomeRoom CurrentRoom)
            {
                MarkStage(
                    "change-room-routine:" +
                    $"({(CurrentRoom != null ? CurrentRoom.x : 0)}," +
                    $"{(CurrentRoom != null ? CurrentRoom.y : 0)})");
            }
        }

        [HarmonyPatch(
            typeof(BiomeRoom),
            nameof(BiomeRoom.Activate))]
        private static class ActivateRoomPatch
        {
            [HarmonyPrefix]
            private static void Prefix()
            {
                MarkStage("room-activate");
            }
        }

        [HarmonyPatch(
            typeof(GenerateRoom),
            nameof(GenerateRoom.SetColliderAndUpdatePathfinding))]
        private static class UpdateRoomPathfindingPatch
        {
            [HarmonyPrefix]
            private static void Prefix()
            {
                MarkStage("room-collider-pathfinding");
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.PlacePlayer))]
        private static class PlacePlayerPatch
        {
            [HarmonyPrefix]
            private static void Prefix()
            {
                MarkStage("place-player");
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.RoomBecameActive))]
        private static class RoomBecameActivePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                PlayerFarming playerFarming)
            {
                MarkStage(
                    "room-became-active:" +
                    $"player={(playerFarming != null ? playerFarming.name : "<null>")}");
            }
        }
    }
}
