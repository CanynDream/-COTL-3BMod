using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal static class TestRoomBlunderAmmoPatch
    {
        private sealed class InitializationContext
        {
            internal BiomeGenerator OriginalGenerator;
            internal GameObject PlaceholderObject;
        }

        internal static void Apply(Harmony harmony)
        {
            var target = AccessTools.DeclaredMethod(
                typeof(BlunderAmmo),
                nameof(BlunderAmmo.Init),
                new[] { typeof(PlayerFarming) });
            if (target == null)
            {
                throw new MissingMethodException(
                    typeof(BlunderAmmo).FullName,
                    nameof(BlunderAmmo.Init));
            }

            harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(TestRoomBlunderAmmoPatch),
                    nameof(Prefix)),
                finalizer: new HarmonyMethod(
                    typeof(TestRoomBlunderAmmoPatch),
                    nameof(Finalizer)));
        }

        private static void Prefix(out InitializationContext __state)
        {
            __state = null;
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                !TestRoomController.IsInTestRoom ||
                BiomeGenerator.Instance != null)
            {
                return;
            }

            // Base Biome 1 has no dungeon generator, but the native blunderbuss
            // initializer reads one field from it before marking itself ready.
            var placeholder = new GameObject("3BMod Temporary Biome Generator");
            placeholder.SetActive(false);
            var generator = placeholder.AddComponent<BiomeGenerator>();
            generator.DungeonLocation = FollowerLocation.None;

            __state = new InitializationContext
            {
                OriginalGenerator = BiomeGenerator.Instance,
                PlaceholderObject = placeholder
            };
            BiomeGenerator.Instance = generator;
            Plugin.DebugLog(
                "3BMod supplied a temporary biome generator for blunderbuss initialization.");
        }

        private static Exception Finalizer(
            Exception __exception,
            InitializationContext __state)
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
            Plugin.DebugLog("3BMod restored the biome generator after blunderbuss initialization.");
            return __exception;
        }
    }
}
