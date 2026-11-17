using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyJellyChargerWarmupProtectionMechanic
    {
        private const string TargetName =
            "Enemy Forest Exploding Charger";

        private sealed class ChargeState
        {
            internal bool HasChargedOnce;
            internal bool LoggedSkip;
        }

        private static readonly ConditionalWeakTable<
            EnemyJellyCharger,
            ChargeState> States =
                new ConditionalWeakTable<
                    EnemyJellyCharger,
                    ChargeState>();

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B52.2] Sequence 85 pre-charge " +
                "self-explosion guard armed.");
        }

        internal static void Shutdown()
        {
            Plugin.DebugLog(
                "[3B52.2] Sequence 85 pre-charge " +
                "self-explosion guard shut down.");
        }

        private static ChargeState GetState(
            EnemyJellyCharger enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static string NormalizeTargetName(string rawName)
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
                    name = name.Substring(closingBracket + 2);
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

            if (name.EndsWith(")", StringComparison.Ordinal))
            {
                var countStart = name.LastIndexOf(
                    " (",
                    StringComparison.Ordinal);
                if (countStart >= 0)
                {
                    var countText = name.Substring(
                        countStart + 2,
                        name.Length - countStart - 3);
                    var slash = countText.IndexOf('/');
                    if (slash > 0 &&
                        slash < countText.Length - 1 &&
                        int.TryParse(
                            countText.Substring(0, slash),
                            out _) &&
                        int.TryParse(
                            countText.Substring(slash + 1),
                            out _))
                    {
                        name = name.Substring(0, countStart);
                    }
                }
            }

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static bool IsTarget(
            EnemyJellyCharger enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.OnEnable))]
        private static class ResetOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                var state = GetState(__instance);
                state.HasChargedOnce = false;
                state.LoggedSkip = false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            "ChargeAtTarget")]
        private static class MarkFirstChargePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                GetState(__instance).HasChargedOnce = true;
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            "WithinDistanceOfTarget")]
        private static class PreventPreChargeExplosionPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyJellyCharger __instance)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return true;
                }

                var state = GetState(__instance);
                if (state.HasChargedOnce)
                {
                    return true;
                }

                if (!state.LoggedSkip)
                {
                    state.LoggedSkip = true;
                    Plugin.DebugLog(
                        "[3B52.2] Sequence 85 pre-charge " +
                        $"self-explosion suppressed: " +
                        $"enemy={__instance.name}, " +
                        $"time={Time.time:F3}.");
                }
                return false;
            }
        }
    }
}
