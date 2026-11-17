using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHopperBigTargetPursuitMechanic
    {
        private const string TargetName =
            "Enemy Forest Hopper Big Target";
        private const float LeadSeconds = 0.18f;
        private const float MaximumLeadDistance = 1f;
        private const float PostLandingRecovery = 0.75f;

        private sealed class MechanicState
        {
            internal float OriginalIdleDuration;
            internal bool OriginalIdleDurationCaptured;
        }

        private static readonly ConditionalWeakTable<
            EnemyHopper,
            MechanicState> States =
                new ConditionalWeakTable<EnemyHopper, MechanicState>();

        private static readonly List<EnemyHopper> TrackedHoppers =
            new List<EnemyHopper>(12);

        private static readonly AccessTools.FieldRef<EnemyHopper, float>
            TargetAngle =
                AccessTools.FieldRefAccess<EnemyHopper, float>(
                    "TargetAngle");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B41.3] Big Target Hopper pursuit armed: " +
                $"lead={LeadSeconds:F2}s, " +
                $"maxLead={MaximumLeadDistance:F2}, " +
                $"recovery={PostLandingRecovery:F2}s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                return;
            }

            RestoreAll();
        }

        internal static void Shutdown()
        {
            RestoreAll();
        }

        private static MechanicState GetState(EnemyHopper enemy)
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

        private static bool IsTarget(EnemyHopper enemy)
        {
            return enemy != null &&
                NormalizeTargetName(enemy.gameObject.name) == TargetName;
        }

        private static void ApplyLimitedLead(EnemyHopper enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy.state == null)
            {
                return;
            }

            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null)
            {
                return;
            }

            var targetPosition = target.transform.position;
            var player = target.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player = PlayerFarming.GetPlayerFarmingComponent(
                    target.gameObject);
            }

            var lead = Vector3.zero;
            if (player != null && player.unitObject != null)
            {
                lead = new Vector3(
                    player.unitObject.vx,
                    player.unitObject.vy,
                    0f) * LeadSeconds;
                if (lead.magnitude > MaximumLeadDistance)
                {
                    lead = lead.normalized * MaximumLeadDistance;
                }
            }

            var predictedPosition = targetPosition + lead;
            var angle = Utils.GetAngle(
                enemy.transform.position,
                predictedPosition);
            enemy.state.LookAngle = angle;
            enemy.state.facingAngle = angle;
            TargetAngle(enemy) = angle;

            Plugin.DebugLog(
                "[3B41.3] Big Target Hopper lead applied: " +
                $"enemy={enemy.name}, " +
                $"target={target.name}, " +
                $"lead=({lead.x:F2},{lead.y:F2}), " +
                $"angle={angle:F2}.");
        }

        private static void ApplyRecovery(EnemyHopper enemy)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.OriginalIdleDurationCaptured)
            {
                state.OriginalIdleDuration = enemy.idleDur;
                state.OriginalIdleDurationCaptured = true;
            }
            enemy.idleDur = PostLandingRecovery;
        }

        private static void Restore(EnemyHopper enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.OriginalIdleDurationCaptured)
            {
                enemy.idleDur = state.OriginalIdleDuration;
            }
            TrackedHoppers.Remove(enemy);
        }

        private static void RestoreAll()
        {
            var enemies = new List<EnemyHopper>(TrackedHoppers);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                Restore(enemies[index]);
            }
            TrackedHoppers.Clear();
        }

        [HarmonyPatch(typeof(EnemyHopper), "OnStateChange")]
        private static class StateChangePatch
        {
            private static void Prefix(
                EnemyHopper __instance,
                StateMachine.State newState)
            {
                if (newState == StateMachine.State.Moving)
                {
                    ApplyLimitedLead(__instance);
                }
            }

            private static void Postfix(
                EnemyHopper __instance,
                StateMachine.State newState,
                StateMachine.State prevState)
            {
                if (newState == StateMachine.State.Idle &&
                    prevState == StateMachine.State.Moving)
                {
                    ApplyRecovery(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                var state = GetState(__instance);
                state.OriginalIdleDuration = __instance.idleDur;
                state.OriginalIdleDurationCaptured = true;
                if (!TrackedHoppers.Contains(__instance))
                {
                    TrackedHoppers.Add(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                if (IsTarget(__instance))
                {
                    Restore(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyHopper),
            nameof(EnemyHopper.OnDie))]
        private static class OnDiePatch
        {
            private static void Postfix(EnemyHopper __instance)
            {
                if (IsTarget(__instance))
                {
                    Restore(__instance);
                }
            }
        }
    }
}
