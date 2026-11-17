using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderJumpTimingMechanic
    {
        private enum JumpSpiderSize
        {
            Big,
            Medium,
            Small
        }

        private sealed class TimingState
        {
            internal bool Applied;
            internal int Session;
            internal float OriginalSlamInAirDuration;
            internal float OriginalSlamCooldown;
            internal float OriginalWarningDuration;
            internal float AppliedWarningToImpactDuration;
            internal float AppliedWarningSegment;
            internal float AppliedSlamCooldown;
            internal float LandingAnimationDuration;
            internal bool WarningRetimed;
            internal float CooldownAnimationSpeedMultiplier;
            internal float OriginalSpineTimeScale;
            internal bool CooldownSpeedApplied;
            internal bool LastDamageWindowActive;
        }

        private static readonly ConditionalWeakTable<
            EnemySpiderJump,
            TimingState> States =
                new ConditionalWeakTable<
                    EnemySpiderJump,
                    TimingState>();

        private static readonly HashSet<EnemySpiderJump> Active =
            new HashSet<EnemySpiderJump>();

        private static readonly AccessTools.FieldRef<
            EnemySpiderJump,
            float> SlamInAirDuration =
                AccessTools.FieldRefAccess<EnemySpiderJump, float>(
                    "slamInAirDuration");

        private static readonly AccessTools.FieldRef<
            EnemySpiderJump,
            float> SlamCooldown =
                AccessTools.FieldRefAccess<EnemySpiderJump, float>(
                    "slamCooldown");

        private static readonly AccessTools.FieldRef<
            EnemySpiderJump,
            float> SlamLandDuration =
                AccessTools.FieldRefAccess<EnemySpiderJump, float>(
                    "slamLandDuration");

        private static readonly AccessTools.FieldRef<
            EnemySpiderJump,
            SpriteRenderer> IndicatorIcon =
                AccessTools.FieldRefAccess<
                    EnemySpiderJump,
                    SpriteRenderer>("indicatorIcon");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B43.0] Jump spider timing armed: " +
                "targets=101/102/103, " +
                "cooldown=2.43/2.16/1.89s, " +
                "warningToImpact=0.90/0.75/0.60s.");
        }

        internal static void Shutdown()
        {
            RestoreAll("plugin shutdown");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
            }
        }

        private static TimingState GetState(EnemySpiderJump enemy)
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

            if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace >= 0)
                {
                    name = name.Substring(firstSpace + 1).TrimStart();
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

        private static bool TryGetScales(
            EnemySpiderJump enemy,
            out JumpSpiderSize size,
            out float cooldownScale,
            out float warningScale)
        {
            size = JumpSpiderSize.Big;
            cooldownScale = 1f;
            warningScale = 1f;
            if (enemy == null)
            {
                return false;
            }

            switch (NormalizeTargetName(enemy.gameObject.name))
            {
                case "Enemy Jump Spider Big":
                    size = JumpSpiderSize.Big;
                    cooldownScale = 0.9f;
                    warningScale = 0.9f;
                    return true;
                case "Enemy Jump Spider Medium":
                    size = JumpSpiderSize.Medium;
                    cooldownScale = 0.8f;
                    warningScale = 0.75f;
                    return true;
                case "Enemy Jump Spider Small":
                    size = JumpSpiderSize.Small;
                    cooldownScale = 0.7f;
                    warningScale = 0.6f;
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsPlayerTarget(EnemySpiderJump enemy)
        {
            return enemy.TargetEnemy != null &&
                enemy.TargetEnemy.team == Health.Team.PlayerTeam;
        }

        private static bool ShouldApply(EnemySpiderJump enemy)
        {
            return IsEnabled &&
                GameManager.RoomActive &&
                enemy != null &&
                enemy.health != null &&
                enemy.health.CurrentHP > 0f &&
                TryGetScales(enemy, out _, out _, out _) &&
                IsPlayerTarget(enemy);
        }

        internal static IEnumerator RunAttack(
            EnemySpiderJump enemy,
            IEnumerator original)
        {
            if (original == null)
            {
                yield break;
            }

            if (!ShouldApply(enemy))
            {
                yield return original;
                yield break;
            }

            var state = GetState(enemy);
            var session = ApplyTiming(enemy, state);
            EnemySpiderJumpBombRingMechanic.BeginAttack(enemy);
            EnemySpiderJumpLandingShotMechanic.BeginAttack(enemy);
            try
            {
                while (original.MoveNext())
                {
                    ObserveWarningTiming(enemy, state);
                    EnemySpiderJumpBombRingMechanic.Observe(enemy);
                    EnemySpiderJumpLandingShotMechanic.Observe(enemy);
                    yield return original.Current;
                }
            }
            finally
            {
                RestoreTiming(
                    enemy,
                    state,
                    session,
                    "attack completed");
            }
        }

        private static int ApplyTiming(
            EnemySpiderJump enemy,
            TimingState state)
        {
            if (enemy == null)
            {
                return 0;
            }

            if (state.Applied)
            {
                ResetTiming(enemy, state, "reapplied");
            }

            if (!TryGetScales(
                    enemy,
                    out var size,
                    out var cooldownScale,
                    out var warningScale))
            {
                return state.Session;
            }

            state.Session++;
            state.OriginalSlamInAirDuration =
                SlamInAirDuration(enemy);
            state.OriginalSlamCooldown = SlamCooldown(enemy);
            state.OriginalWarningDuration = Mathf.Max(
                0f,
                (state.OriginalSlamInAirDuration - 1f) * 0.5f);
            state.AppliedSlamCooldown =
                state.OriginalSlamCooldown * cooldownScale;
            state.LandingAnimationDuration =
                SlamLandDuration(enemy);
            state.AppliedWarningToImpactDuration =
                (state.OriginalWarningDuration +
                    state.LandingAnimationDuration) *
                warningScale;
            state.AppliedWarningSegment = Mathf.Max(
                0f,
                state.AppliedWarningToImpactDuration -
                    state.LandingAnimationDuration);
            state.WarningRetimed = false;
            state.CooldownAnimationSpeedMultiplier =
                1f / cooldownScale;
            state.CooldownSpeedApplied = false;
            state.LastDamageWindowActive =
                IsDamageWindowActive(enemy);
            SlamCooldown(enemy) = state.AppliedSlamCooldown;
            state.Applied = true;
            Active.Add(enemy);

            Plugin.DebugLog(
                "[3B43.0] Jump spider timing applied: " +
                $"enemy={enemy.name}, size={size}, " +
                $"cooldown={state.OriginalSlamCooldown:F3}s->" +
                $"{state.AppliedSlamCooldown:F3}s, " +
                $"warningToImpact=" +
                $"{state.OriginalWarningDuration + state.LandingAnimationDuration:F3}s->" +
                $"{state.AppliedWarningToImpactDuration:F3}s, " +
                $"landingAnimation={state.LandingAnimationDuration:F3}s.");
            return state.Session;
        }

        private static void ObserveWarningTiming(
            EnemySpiderJump enemy,
            TimingState state)
        {
            if (enemy == null || state == null)
            {
                return;
            }

            if (!state.WarningRetimed)
            {
                var indicatorActive =
                    IndicatorIcon(enemy) != null &&
                    IndicatorIcon(enemy).gameObject.activeSelf;
                if (indicatorActive)
                {
                    state.WarningRetimed = true;
                    SlamInAirDuration(enemy) =
                        1f + state.AppliedWarningSegment * 2f;
                }
            }

            var damageWindowActive =
                IsDamageWindowActive(enemy);
            if (!damageWindowActive &&
                state.LastDamageWindowActive &&
                !state.CooldownSpeedApplied)
            {
                ApplyCooldownAnimationSpeed(enemy, state);
            }
            state.LastDamageWindowActive = damageWindowActive;
        }

        private static bool IsDamageWindowActive(
            EnemySpiderJump enemy)
        {
            return enemy != null &&
                enemy.damageColliderEvents != null &&
                enemy.damageColliderEvents.gameObject.activeSelf;
        }

        private static void ApplyCooldownAnimationSpeed(
            EnemySpiderJump enemy,
            TimingState state)
        {
            if (enemy.Spine == null)
            {
                return;
            }

            state.OriginalSpineTimeScale =
                enemy.Spine.timeScale;
            state.CooldownSpeedApplied = true;
            SlamCooldown(enemy) = state.OriginalSlamCooldown;
            enemy.Spine.timeScale =
                state.OriginalSpineTimeScale *
                state.CooldownAnimationSpeedMultiplier;
            Plugin.DebugLog(
                "[3B43.3] Cooldown animation speed applied: " +
                $"enemy={enemy.name}, " +
                $"speed={state.CooldownAnimationSpeedMultiplier:F6}x, " +
                $"spine={state.OriginalSpineTimeScale:F3}->" +
                $"{enemy.Spine.timeScale:F3}, " +
                $"cooldown={state.OriginalSlamCooldown:F3}s.");
        }

        private static void RestoreTiming(
            EnemySpiderJump enemy,
            TimingState state,
            int session,
            string reason)
        {
            if (state == null ||
                !state.Applied ||
                state.Session != session)
            {
                return;
            }

            ResetTiming(enemy, state, reason);
        }

        private static void ResetTiming(
            EnemySpiderJump enemy,
            TimingState state,
            string reason)
        {
            var wasApplied = state.Applied;
            EnemySpiderJumpBombRingMechanic.EndAttack(enemy, reason);
            EnemySpiderJumpLandingShotMechanic.EndAttack(enemy, reason);
            if (enemy != null && wasApplied)
            {
                if (state.CooldownSpeedApplied &&
                    enemy.Spine != null)
                {
                    enemy.Spine.timeScale =
                        state.OriginalSpineTimeScale;
                }
                SlamInAirDuration(enemy) =
                    state.OriginalSlamInAirDuration;
                SlamCooldown(enemy) = state.OriginalSlamCooldown;
            }

            Active.Remove(enemy);
            state.Session++;
            state.OriginalSlamInAirDuration = 0f;
            state.OriginalSlamCooldown = 0f;
            state.OriginalWarningDuration = 0f;
            state.AppliedWarningToImpactDuration = 0f;
            state.AppliedWarningSegment = 0f;
            state.AppliedSlamCooldown = 0f;
            state.LandingAnimationDuration = 0f;
            state.WarningRetimed = false;
            state.CooldownAnimationSpeedMultiplier = 0f;
            state.OriginalSpineTimeScale = 0f;
            state.CooldownSpeedApplied = false;
            state.LastDamageWindowActive = false;
            state.Applied = false;

            if (enemy != null && wasApplied)
            {
                Plugin.DebugLog(
                    "[3B43.0] Jump spider timing restored: " +
                    $"enemy={enemy.name}, reason={reason}.");
            }
        }

        private static void ResetState(
            EnemySpider enemy,
            string reason)
        {
            var jumpEnemy = enemy as EnemySpiderJump;
            if (jumpEnemy == null)
            {
                return;
            }

            ResetTiming(jumpEnemy, GetState(jumpEnemy), reason);
        }

        private static void RestoreAll(string reason)
        {
            var snapshot =
                new EnemySpiderJump[Active.Count];
            Active.CopyTo(snapshot);
            foreach (var enemy in snapshot)
            {
                ResetState(enemy, reason);
            }

            Active.Clear();
        }

        [HarmonyPatch(
            typeof(EnemySpiderJump),
            "AttackRoutine")]
        private static class AttackRoutinePatch
        {
            private static void Postfix(
                EnemySpiderJump __instance,
                ref IEnumerator __result)
            {
                var original = __result;
                if (original == null ||
                    !ShouldApply(__instance))
                {
                    return;
                }

                __result = RunAttack(__instance, original);
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                ResetState(__instance, "enabled or pooled");
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                ResetState(__instance, "disabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnDie))]
        private static class OnDiePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                ResetState(__instance, "died");
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.OnHit))]
        private static class OnHitPatch
        {
            private static void Prefix(
                EnemySpider __instance,
                out bool __state)
            {
                __state =
                    __instance != null &&
                    __instance.Attacking &&
                    __instance.CanBeInterrupted;
            }

            private static void Postfix(
                EnemySpider __instance,
                bool __state)
            {
                if (__state)
                {
                    ResetState(__instance, "interrupted");
                }
            }
        }

    }
}
