using HarmonyLib;
using MMBiomeGeneration;
using MMRoomGeneration;
using System;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal static class TestRoomThrownAxePatch
    {
        private sealed class SpawnContext
        {
            internal BiomeGenerator OriginalGenerator;
            internal GameObject PlaceholderObject;
        }

        internal static void Apply(Harmony harmony)
        {
            var target = AccessTools.DeclaredMethod(
                typeof(ThrownAxe),
                nameof(ThrownAxe.SpawnThrowingAxe));
            if (target == null)
            {
                throw new MissingMethodException(
                    typeof(ThrownAxe).FullName,
                    nameof(ThrownAxe.SpawnThrowingAxe));
            }

            harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(TestRoomThrownAxePatch),
                    nameof(Prefix)),
                finalizer: new HarmonyMethod(
                    typeof(TestRoomThrownAxePatch),
                    nameof(Finalizer)));
        }

        private static void Prefix(out SpawnContext __state)
        {
            __state = null;
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                !TestRoomController.IsInTestRoom)
            {
                return;
            }

            var original = BiomeGenerator.Instance;
            if (original != null &&
                original.CurrentRoom != null &&
                original.CurrentRoom.generateRoom != null)
            {
                return;
            }

            var roomObject = TestRoomController.TestRoomRootObject;
            var generateRoom = roomObject != null
                ? roomObject.GetComponentInChildren<GenerateRoom>(true)
                : null;
            if (generateRoom == null)
            {
                Debug.LogError(
                    "3BMod could not provide a GenerateRoom for the thrown axe.");
                return;
            }

            var placeholder = new GameObject("3BMod Temporary Axe Biome Generator");
            placeholder.SetActive(false);
            placeholder.AddComponent<TestRoomTemporaryBiomeGenerator>();
            var generator = placeholder.AddComponent<BiomeGenerator>();
            TemporaryBiomeGeneratorRegistry.Mark(generator);
            generator.DungeonLocation = FollowerLocation.None;
            generator.CurrentRoom = new BiomeRoom(
                0,
                0,
                0,
                generateRoom.gameObject);

            __state = new SpawnContext
            {
                OriginalGenerator = original,
                PlaceholderObject = placeholder
            };
            BiomeGenerator.Instance = generator;
            Plugin.DebugLog(
                "3BMod supplied the test room as the biome context for a thrown axe.");
        }

        private static Exception Finalizer(
            Exception __exception,
            SpawnContext __state)
        {
            if (__state == null)
            {
                return __exception;
            }

            BiomeGenerator.Instance = __state.OriginalGenerator;
            if (__state.PlaceholderObject != null)
            {
                UnityEngine.Object.Destroy(__state.PlaceholderObject);
            }
            Plugin.DebugLog(
                "3BMod restored the biome generator after spawning a thrown axe.");
            return __exception;
        }
    }
}
