using HarmonyLib;
using MMBiomeGeneration;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomTemporaryBiomeGenerator : MonoBehaviour
    {
    }

    internal static class TemporaryBiomeGeneratorRegistry
    {
        private static readonly ConditionalWeakTable<BiomeGenerator, object>
            TemporaryGenerators =
                new ConditionalWeakTable<BiomeGenerator, object>();

        internal static void Mark(BiomeGenerator generator)
        {
            if (generator != null)
            {
                TemporaryGenerators.Add(generator, new object());
            }
        }

        internal static bool Contains(BiomeGenerator generator)
        {
            return generator != null &&
                TemporaryGenerators.TryGetValue(generator, out _);
        }
    }

    [HarmonyPatch(typeof(BiomeGenerator), "OnDestroy")]
    internal static class TemporaryBiomeGeneratorCleanupPatch
    {
        [HarmonyPrefix]
        private static bool SkipGlobalCleanup(BiomeGenerator __instance)
        {
            return !TemporaryBiomeGeneratorRegistry.Contains(__instance);
        }
    }

    [HarmonyPatch(typeof(Explosion), nameof(Explosion.CreateExplosion))]
    internal static class TestRoomExplosionSafetyPatch
    {
        [HarmonyPrefix]
        private static bool SkipUnavailableExplosion(
            bool noDistort,
            ref GameObject __result)
        {
            if (!TestRoomController.IsInTestRoom)
            {
                return true;
            }

            var prefab = noDistort
                ? Explosion.noDistortExplosionPrefab
                : Explosion.explosionPrefab;
            if (prefab != null)
            {
                return true;
            }

            // Do not let a missing pooled VFX asset abort projectile collision
            // cleanup. The projectile must still be destroyed and its trail
            // emitted/retracted by the native lifecycle.
            __result = null;
            return false;
        }
    }
}
