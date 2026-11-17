using HarmonyLib;
using System;
using System.Collections.Generic;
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
        private static readonly ConditionalWeakTable<
            BlunderAmmo,
            StrongBox<float>> OriginalDurations =
                new ConditionalWeakTable<BlunderAmmo, StrongBox<float>>();
        private static readonly List<WeakReference> TrackedInstances =
            new List<WeakReference>();

        [HarmonyPrefix]
        private static void Prefix(BlunderAmmo __instance)
        {
            if (__instance == null)
            {
                return;
            }

            object tracked;
            if (!AppliedInstances.TryGetValue(__instance, out tracked))
            {
                AppliedInstances.Add(__instance, new object());
                OriginalDurations.Add(
                    __instance,
                    new StrongBox<float>(
                        RechargeDuration(__instance)));
                TrackedInstances.Add(new WeakReference(__instance));
            }

            ApplyRecoverySpeed(
                __instance,
                GameModes.BloodyBattleDifficulty.IsEnabled);
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            for (var index = TrackedInstances.Count - 1;
                 index >= 0;
                 index--)
            {
                var instance =
                    TrackedInstances[index].Target as BlunderAmmo;
                if (instance == null)
                {
                    TrackedInstances.RemoveAt(index);
                    continue;
                }

                ApplyRecoverySpeed(instance, enabled);
            }
        }

        private static void ApplyRecoverySpeed(
            BlunderAmmo instance,
            bool enabled)
        {
            if (instance == null)
            {
                return;
            }

            StrongBox<float> original;
            if (!OriginalDurations.TryGetValue(instance, out original))
            {
                return;
            }

            var adjustedDuration = enabled
                ? original.Value / RecoverySpeedMultiplier
                : original.Value;
            if (Mathf.Approximately(
                    RechargeDuration(instance),
                    adjustedDuration))
            {
                return;
            }

            RechargeDuration(instance) = adjustedDuration;
            Plugin.DebugLog(
                "3BMod blunderbuss ammo recovery difficulty state changed: " +
                $"enabled={enabled}, original={original.Value:F2}s, " +
                $"active={adjustedDuration:F2}s.");
        }
    }
}
