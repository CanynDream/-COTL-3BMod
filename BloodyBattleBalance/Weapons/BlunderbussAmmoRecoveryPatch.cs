using HarmonyLib;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    [HarmonyPatch(typeof(BlunderAmmo), nameof(BlunderAmmo.Init))]
    internal static class BlunderbussAmmoRecoveryPatch
    {
        private const float RecoverySpeedMultiplier = 0.5f;
        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            RechargeDuration =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderRechargeTimerReload");
        private static readonly ConditionalWeakTable<BlunderAmmo, object>
            AppliedInstances =
                new ConditionalWeakTable<BlunderAmmo, object>();

        [HarmonyPrefix]
        private static void Prefix(BlunderAmmo __instance)
        {
            object applied;
            if (__instance == null ||
                AppliedInstances.TryGetValue(__instance, out applied))
            {
                return;
            }

            AppliedInstances.Add(__instance, new object());
            var originalDuration = RechargeDuration(__instance);
            var adjustedDuration =
                originalDuration / RecoverySpeedMultiplier;
            RechargeDuration(__instance) = adjustedDuration;
            Debug.Log(
                "3BMod blunderbuss ammo recovery slowed to 50%: " +
                $"interval {originalDuration:F2}s -> {adjustedDuration:F2}s.");
        }
    }
}
