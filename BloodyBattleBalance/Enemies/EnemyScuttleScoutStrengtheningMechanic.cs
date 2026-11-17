using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyScuttleScoutStrengtheningMechanic
    {
        private const string TargetName = "Enemy Forest Scout";
        private const float TargetCloseCombatWindup = 0.5f;
        private const float TargetMortarDelay = 2.5f;
        private const int TargetMortarShots = 5;
        private const float TargetTimeBetweenShots = 0.3f;
        private const float NativeThrowAnimationDuration = 1f;
        private const float TargetThrowAnimationDuration = 0.4f;

        private sealed class ScoutState
        {
            internal bool ValuesCaptured;
            internal bool Active;
            internal float OriginalCloseCombatWindup;
            internal float OriginalMortarDelay;
            internal int OriginalMortarShots;
            internal float OriginalTimeBetweenShots;
        }

        private static readonly ConditionalWeakTable<
            EnemyScuttleScout,
            ScoutState> States =
                new ConditionalWeakTable<
                    EnemyScuttleScout,
                    ScoutState>();

        private static readonly List<EnemyScuttleScout> ActiveScouts =
            new List<EnemyScuttleScout>(4);

        private static FieldInfo ThrowStateOwnerField;
        private static FieldInfo ThrowStateDurationField;
        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B68.0] Forest Scout strengthening armed: " +
                $"target={TargetName}, " +
                $"meleeWindup={TargetCloseCombatWindup:F2}s, " +
                $"mortarDelay={TargetMortarDelay:F2}s, " +
                $"shots={TargetMortarShots}, " +
                $"shotInterval={TargetTimeBetweenShots:F2}s, " +
                $"throwAnimation={TargetThrowAnimationDuration:F2}s.");
            Trace(
                "module initialized: sequence=10; " +
                $"meleeWindup={TargetCloseCombatWindup:F2}s, " +
                $"mortarDelay={TargetMortarDelay:F2}s, " +
                $"shots={TargetMortarShots}, " +
                $"shotInterval={TargetTimeBetweenShots:F2}s, " +
                $"throwAnimation={TargetThrowAnimationDuration:F2}s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
                return;
            }

            for (var index = ActiveScouts.Count - 1;
                 index >= 0;
                 index--)
            {
                var scout = ActiveScouts[index];
                if (scout == null)
                {
                    ActiveScouts.RemoveAt(index);
                    continue;
                }

                Apply(scout);
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            RestoreAll("plugin shutdown");
            ActiveScouts.Clear();
        }

        private static ScoutState GetState(
            EnemyScuttleScout scout)
        {
            return States.GetOrCreateValue(scout);
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                System.IO.Directory.CreateDirectory(directory);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(
                        directory,
                        "3b68.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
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
            EnemyScuttleScout scout)
        {
            return scout != null &&
                scout.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        scout.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void Observe(
            EnemyScuttleSwiper instance)
        {
            if (!(instance is EnemyScuttleScout scout) ||
                !IsTarget(scout))
            {
                return;
            }

            if (!ActiveScouts.Contains(scout))
            {
                ActiveScouts.Add(scout);
            }

            Plugin.DebugLog(
                "[3B68.0] Sequence 10 instance enabled: " +
                $"enemy={scout.name}, active={IsEnabled}.");
            Trace(
                $"sequence 10 instance enabled: enemy={scout.name}, " +
                $"active={IsEnabled}.");

            if (IsEnabled)
            {
                Apply(scout);
            }
        }

        private static void Forget(
            EnemyScuttleSwiper instance)
        {
            if (!(instance is EnemyScuttleScout scout) ||
                !IsTarget(scout))
            {
                return;
            }

            Restore(scout, "enemy disabled");
            ActiveScouts.Remove(scout);
        }

        private static void Apply(EnemyScuttleScout scout)
        {
            if (scout == null || !IsTarget(scout))
            {
                return;
            }

            var state = GetState(scout);
            if (!state.ValuesCaptured)
            {
                state.OriginalCloseCombatWindup =
                    scout.SignPostCloseCombatDelay;
                state.OriginalMortarDelay =
                    scout.MortarDelay;
                state.OriginalMortarShots =
                    scout.MortarShotsToFire;
                state.OriginalTimeBetweenShots =
                    scout.timeBetweenShots;
                state.ValuesCaptured = true;
            }

            scout.SignPostCloseCombatDelay =
                TargetCloseCombatWindup;
            scout.MortarDelay = TargetMortarDelay;
            scout.MortarShotsToFire = TargetMortarShots;
            scout.timeBetweenShots =
                TargetTimeBetweenShots;
            state.Active = true;

            Plugin.DebugLog(
                "[3B68.0] Sequence 10 values applied: " +
                $"enemy={scout.name}, " +
                $"meleeWindup=" +
                $"{state.OriginalCloseCombatWindup:F2}->" +
                $"{scout.SignPostCloseCombatDelay:F2}, " +
                $"mortarDelay={state.OriginalMortarDelay:F2}->" +
                $"{scout.MortarDelay:F2}, " +
                $"shots={state.OriginalMortarShots}->" +
                $"{scout.MortarShotsToFire}, " +
                $"shotInterval=" +
                $"{state.OriginalTimeBetweenShots:F2}->" +
                $"{scout.timeBetweenShots:F2}.");
            Trace(
                "sequence 10 values applied: " +
                $"enemy={scout.name}, " +
                $"meleeWindup=" +
                $"{state.OriginalCloseCombatWindup:F2}->" +
                $"{scout.SignPostCloseCombatDelay:F2}, " +
                $"mortarDelay={state.OriginalMortarDelay:F2}->" +
                $"{scout.MortarDelay:F2}, " +
                $"shots={state.OriginalMortarShots}->" +
                $"{scout.MortarShotsToFire}, " +
                $"shotInterval=" +
                $"{state.OriginalTimeBetweenShots:F2}->" +
                $"{scout.timeBetweenShots:F2}.");
        }

        private static void Restore(
            EnemyScuttleScout scout,
            string reason)
        {
            if (scout == null)
            {
                return;
            }

            var state = GetState(scout);
            if (!state.Active || !state.ValuesCaptured)
            {
                return;
            }

            scout.SignPostCloseCombatDelay =
                state.OriginalCloseCombatWindup;
            scout.MortarDelay =
                state.OriginalMortarDelay;
            scout.MortarShotsToFire =
                state.OriginalMortarShots;
            scout.timeBetweenShots =
                state.OriginalTimeBetweenShots;
            state.Active = false;

            Plugin.DebugLog(
                "[3B68.0] Sequence 10 values restored: " +
                $"enemy={scout.name}, reason={reason}, " +
                $"meleeWindup={scout.SignPostCloseCombatDelay:F2}, " +
                $"mortarDelay={scout.MortarDelay:F2}, " +
                $"shots={scout.MortarShotsToFire}, " +
                $"shotInterval={scout.timeBetweenShots:F2}.");
            Trace(
                "sequence 10 values restored: " +
                $"enemy={scout.name}, reason={reason}, " +
                $"meleeWindup={scout.SignPostCloseCombatDelay:F2}, " +
                $"mortarDelay={scout.MortarDelay:F2}, " +
                $"shots={scout.MortarShotsToFire}, " +
                $"shotInterval={scout.timeBetweenShots:F2}.");
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveScouts.Count - 1;
                 index >= 0;
                 index--)
            {
                var scout = ActiveScouts[index];
                if (scout == null)
                {
                    ActiveScouts.RemoveAt(index);
                    continue;
                }

                Restore(scout, reason);
            }
        }

        private static void ObserveThrowAnimation(
            object stateMachine)
        {
            if (stateMachine == null ||
                ThrowStateOwnerField == null ||
                ThrowStateDurationField == null)
            {
                return;
            }

            var scout =
                ThrowStateOwnerField.GetValue(stateMachine)
                    as EnemyScuttleScout;
            if (scout == null)
            {
                return;
            }

            var duration =
                initialized &&
                IsEnabled &&
                IsTarget(scout)
                    ? TargetThrowAnimationDuration
                    : NativeThrowAnimationDuration;
            ThrowStateDurationField.SetValue(
                stateMachine,
                duration);
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            nameof(EnemyScuttleSwiper.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyScuttleSwiper __instance)
            {
                if (initialized)
                {
                    Observe(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            nameof(EnemyScuttleSwiper.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyScuttleSwiper __instance)
            {
                Forget(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleScout),
            "CloseCombatAttack")]
        private static class CloseCombatAttackPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyScuttleScout __instance)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance))
                {
                    return;
                }

                Plugin.DebugLog(
                    "[3B68.0] Sequence 10 close-combat attack: " +
                    $"enemy={__instance.name}, " +
                    $"windup={__instance.SignPostCloseCombatDelay:F2}s.");
                Trace(
                    "sequence 10 close-combat attack: " +
                    $"enemy={__instance.name}, " +
                    $"windup={__instance.SignPostCloseCombatDelay:F2}s.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleScout),
            "DoThrowMortar")]
        private static class DoThrowMortarPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyScuttleScout __instance)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance))
                {
                    return;
                }

                Plugin.DebugLog(
                    "[3B68.0] Sequence 10 mortar volley: " +
                    $"enemy={__instance.name}, " +
                    $"shots={__instance.MortarShotsToFire}, " +
                    $"throwAnimation={TargetThrowAnimationDuration:F2}s, " +
                    $"interval={__instance.timeBetweenShots:F2}s, " +
                    $"nextCooldown={__instance.MortarDelay:F2}s.");
                Trace(
                    "sequence 10 mortar volley: " +
                    $"enemy={__instance.name}, " +
                    $"shots={__instance.MortarShotsToFire}, " +
                    $"throwAnimation={TargetThrowAnimationDuration:F2}s, " +
                    $"interval={__instance.timeBetweenShots:F2}s, " +
                    $"nextCooldown={__instance.MortarDelay:F2}s.");
            }
        }

        [HarmonyPatch]
        private static class ThrowAnimationTimingPatch
        {
            private static MethodBase TargetMethod()
            {
                var nestedTypes = typeof(EnemyScuttleScout)
                    .GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                for (var typeIndex = 0;
                     typeIndex < nestedTypes.Length;
                     typeIndex++)
                {
                    var type = nestedTypes[typeIndex];
                    if (type.Name.IndexOf(
                            "DoThrowMortar",
                            StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    var ownerField =
                        AccessTools.Field(type, "<>4__this");
                    FieldInfo durationField = null;
                    var fields = type.GetFields(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                    for (var fieldIndex = 0;
                         fieldIndex < fields.Length;
                         fieldIndex++)
                    {
                        if (fields[fieldIndex].Name.StartsWith(
                                "<Duration>",
                                StringComparison.Ordinal))
                        {
                            durationField =
                                fields[fieldIndex];
                            break;
                        }
                    }

                    var moveNext = AccessTools.Method(
                        type,
                        "MoveNext");
                    if (ownerField == null ||
                        durationField == null ||
                        moveNext == null)
                    {
                        continue;
                    }

                    ThrowStateOwnerField = ownerField;
                    ThrowStateDurationField = durationField;
                    return moveNext;
                }

                Plugin.Log?.LogError(
                    "[3B68.0] EnemyScuttleScout DoThrowMortar " +
                    "state machine timing fields were not found.");
                return null;
            }

            [HarmonyPostfix]
            private static void Postfix(object __instance)
            {
                ObserveThrowAnimation(__instance);
            }
        }
    }
}
