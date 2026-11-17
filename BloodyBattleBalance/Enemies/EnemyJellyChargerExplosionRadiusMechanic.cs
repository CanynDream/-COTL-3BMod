using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyJellyChargerExplosionRadiusMechanic
    {
        private const string TargetName =
            "Enemy Forest Exploding Charger";
        private const float EnhancedExplosionRadius = 3f;

        private sealed class RadiusState
        {
            internal bool Applied;
            internal bool Logged;
            internal float OriginalRadius;
        }

        private static readonly ConditionalWeakTable<
            EnemyJellyCharger,
            RadiusState> States =
                new ConditionalWeakTable<
                    EnemyJellyCharger,
                    RadiusState>();

        private static readonly List<EnemyJellyCharger> ActiveChargers =
            new List<EnemyJellyCharger>(8);

        private static readonly FieldInfo ExplosionRadiusField =
            AccessTools.Field(
                typeof(EnemyExploder),
                "explosionRadius");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            if (ExplosionRadiusField == null)
            {
                Debug.LogError(
                    "[3B52.2] EnemyExploder.explosionRadius " +
                    "was not found; sequence 85 radius " +
                    "enhancement will be skipped.");
                return;
            }

            Plugin.DebugLog(
                "[3B52.2] Sequence 85 explosion radius armed: " +
                $"native=1.75, enhanced={EnhancedExplosionRadius:F2}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
                return;
            }

            foreach (var health in Health.team2)
            {
                if (health == null)
                {
                    continue;
                }

                ApplyRadius(
                    health.GetComponent<EnemyJellyCharger>());
            }
        }

        internal static void Shutdown()
        {
            RestoreAll("plugin shutdown");
        }

        private static RadiusState GetState(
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

        private static void ApplyRadius(
            EnemyJellyCharger enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                ExplosionRadiusField == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.Applied)
            {
                state.OriginalRadius =
                    (float)ExplosionRadiusField.GetValue(enemy);
                state.Applied = true;
            }

            ExplosionRadiusField.SetValue(
                enemy,
                EnhancedExplosionRadius);
            if (!ActiveChargers.Contains(enemy))
            {
                ActiveChargers.Add(enemy);
            }

            if (!state.Logged)
            {
                state.Logged = true;
                Plugin.DebugLog(
                    "[3B52.2] Sequence 85 explosion radius " +
                    $"enhanced: enemy={enemy.name}, " +
                    $"native={state.OriginalRadius:F2}, " +
                    $"enhanced={EnhancedExplosionRadius:F2}.");
            }
        }

        private static void Restore(EnemyJellyCharger enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.Applied)
            {
                ExplosionRadiusField.SetValue(
                    enemy,
                    state.OriginalRadius);
                state.Applied = false;
            }
            ActiveChargers.Remove(enemy);
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveChargers.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveChargers[index];
                if (enemy == null)
                {
                    ActiveChargers.RemoveAt(index);
                    continue;
                }

                Restore(enemy);
            }

            Plugin.DebugLog(
                $"[3B52.2] Sequence 85 explosion radius " +
                $"restored: reason={reason}.");
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.OnEnable))]
        private static class ApplyOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                ApplyRadius(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.Update))]
        private static class MaintainRadiusPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                if (IsEnabled)
                {
                    ApplyRadius(__instance);
                }
                else
                {
                    Restore(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.OnDisable))]
        private static class RestoreOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance)
            {
                if (IsTarget(__instance))
                {
                    Restore(__instance);
                }
            }
        }
    }
}
