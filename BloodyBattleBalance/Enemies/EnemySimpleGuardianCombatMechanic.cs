using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySimpleGuardianCombatMechanic
    {
        private const float PursuitSpeedMultiplier = 1.20f;
        private const float MeleeWindupMultiplier = 0.75f;
        private const float MeleeRecoveryMultiplier = 0.67f;
        private const float RangedAnimationSpeedMultiplier = 2f;
        private const float RingCooldownMultiplier = 0.50f;
        private const float RingWindupDuration = 0.50f;
        private const float BoomerangWindupDuration = 0.8833334f;
        private const float FirstMeleeHitboxRadius = 1.75f;
        private const float SecondMeleeHitboxRadius = 2.50f;
        private const float MeleePairResetDelay = 1.0f;
        private const float SecondMeleeRange = 3.5f;
        private const float RecoveryHandoffWindow = 0.04f;

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Simple Guardian", true },
                { "Enemy Simple Guardian Enforcer", true },
                { "Enemy Simple Guardian Executioner", true }
            };

        private static readonly List<EnemySimpleGuardian> ActiveGuardians =
            new List<EnemySimpleGuardian>();

        private static readonly ConditionalWeakTable<
            EnemySimpleGuardian,
            EnhancementState> States =
                new ConditionalWeakTable<
                    EnemySimpleGuardian,
                    EnhancementState>();

        private static readonly AccessTools.FieldRef<
            EnemySimpleGuardian,
            float> MaxSpeed =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, float>(
                    "maxSpeed");

        private static readonly AccessTools.FieldRef<
            EnemySimpleGuardian,
            float> AttackSignpost =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, float>(
                    "AttackSignpost");

        private static readonly AccessTools.FieldRef<
            EnemySimpleGuardian,
            float> DurationOfAttack =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, float>(
                    "DurationOfAttack");

        private static readonly AccessTools.FieldRef<
            EnemySimpleGuardian,
            float> GlobalRingAttackDelay =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, float>(
                    "GlobalRingAttackDelay");

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(
                typeof(EnemySimpleGuardian),
                "TargetObject");

        private static readonly FieldInfo LastRingField =
            AccessTools.Field(
                typeof(EnemySimpleGuardian),
                "LastSimpleGuardianRingProjectiles");

        private static readonly MethodInfo ProjectileRingsMethod =
            AccessTools.Method(
                typeof(EnemySimpleGuardian),
                "ProjectileRings");

        internal static void Initialize()
        {
            ActiveGuardians.Clear();
            Plugin.DebugLog(
                "[3B38.1] Simple Guardian combat enhancement armed: " +
                "targets=18/19/20, " +
                $"pursuit={PursuitSpeedMultiplier:F2}x, " +
                $"ringCooldown={RingCooldownMultiplier:F2}x, " +
                $"meleeWindup={MeleeWindupMultiplier:F2}x, " +
                $"meleeRecovery={MeleeRecoveryMultiplier:F2}x, " +
                $"rangedAnimation={RangedAnimationSpeedMultiplier:F1}x, " +
                $"ringWindup={RingWindupDuration:F2}s, " +
                $"boomerangWindup={BoomerangWindupDuration:F3}s, " +
                $"meleeRadii={FirstMeleeHitboxRadius:F2}/" +
                $"{SecondMeleeHitboxRadius:F2}.");
        }

        internal static void Shutdown()
        {
            foreach (var guardian in ActiveGuardians)
            {
                if (guardian == null)
                {
                    continue;
                }

                Restore(guardian);
                RestoreRangedAnimation(guardian);
            }

            ActiveGuardians.Clear();
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            ActiveGuardians.RemoveAll(guardian => guardian == null);
            foreach (var guardian in ActiveGuardians)
            {
                if (enabled)
                {
                    Apply(guardian);
                }
                else
                {
                    Restore(guardian);
                    RestoreRangedAnimation(guardian);
                }
            }

            Plugin.DebugLog(
                $"[3B38.1] Simple Guardian enhancement " +
                $"{(enabled ? "enabled" : "restored")} for " +
                $"{ActiveGuardians.Count} active guardian(s).");
        }

        private static EnhancementState GetState(
            EnemySimpleGuardian guardian)
        {
            var state = States.GetOrCreateValue(guardian);
            if (state.Captured)
            {
                return state;
            }

            state.Captured = true;
            state.MaxSpeed = MaxSpeed(guardian);
            state.AttackSignpost = AttackSignpost(guardian);
            state.DurationOfAttack = DurationOfAttack(guardian);
            state.GlobalRingAttackDelay =
                GlobalRingAttackDelay(guardian);
            state.DamageCollider =
                guardian.damageColliderEvents != null
                    ? guardian.damageColliderEvents
                        .GetComponent<CircleCollider2D>()
                    : null;
            state.BaseDamageColliderRadius =
                state.DamageCollider != null
                    ? state.DamageCollider.radius
                    : 0f;
            return state;
        }

        private static void Apply(EnemySimpleGuardian guardian)
        {
            if (!BloodyBattleDifficulty.IsEnabled ||
                !IsTarget(guardian))
            {
                return;
            }

            var state = GetState(guardian);
            if (state.Applied)
            {
                return;
            }

            MaxSpeed(guardian) =
                state.MaxSpeed * PursuitSpeedMultiplier;
            AttackSignpost(guardian) =
                state.AttackSignpost * MeleeWindupMultiplier;
            DurationOfAttack(guardian) =
                state.DurationOfAttack * MeleeRecoveryMultiplier;
            if (IsRingFallbackTarget(guardian))
            {
                GlobalRingAttackDelay(guardian) =
                    state.GlobalRingAttackDelay *
                    RingCooldownMultiplier;
            }

            state.Applied = true;
            Plugin.DebugLog(
                "[3B38.1] Simple Guardian enhancement applied: " +
                $"enemy={guardian.name}, " +
                $"moveSpeed={MaxSpeed(guardian):F4}, " +
                $"meleeWindup={AttackSignpost(guardian):F3}s, " +
                $"meleeRecovery={DurationOfAttack(guardian):F3}s, " +
                $"rangedAnimation={RangedAnimationSpeedMultiplier:F1}x.");
        }

        private static void Restore(EnemySimpleGuardian guardian)
        {
            if (!States.TryGetValue(guardian, out var state) ||
                !state.Captured ||
                !state.Applied)
            {
                return;
            }

            MaxSpeed(guardian) = state.MaxSpeed;
            AttackSignpost(guardian) = state.AttackSignpost;
            DurationOfAttack(guardian) = state.DurationOfAttack;
            GlobalRingAttackDelay(guardian) =
                state.GlobalRingAttackDelay;
            if (state.DamageCollider != null)
            {
                state.DamageCollider.radius =
                    state.BaseDamageColliderRadius;
            }
            state.NextMeleeHitIsSecond = false;
            state.LastMeleeColliderTime = float.NegativeInfinity;
            state.Applied = false;

            Plugin.DebugLog(
                $"[3B38.1] Simple Guardian enhancement restored: " +
                $"enemy={guardian.name}.");
        }

        private static void BeginRangedAnimation(
            EnemySimpleGuardian guardian,
            float windupDuration)
        {
            if (!BloodyBattleDifficulty.IsEnabled ||
                !IsTarget(guardian) ||
                guardian.Spine == null)
            {
                return;
            }

            var pulse = guardian.GetComponent<
                EnemySimpleGuardianRangedWindupPulse>();
            if (pulse == null)
            {
                pulse = guardian.gameObject.AddComponent<
                    EnemySimpleGuardianRangedWindupPulse>();
            }

            pulse.Begin(
                guardian,
                windupDuration,
                RangedAnimationSpeedMultiplier);
        }

        private static void RestoreRangedAnimation(
            EnemySimpleGuardian guardian)
        {
            var pulse = guardian.GetComponent<
                EnemySimpleGuardianRangedWindupPulse>();
            pulse?.Stop();
        }

        private static bool IsRingFallbackTarget(
            EnemySimpleGuardian guardian)
        {
            if (!IsTarget(guardian))
            {
                return false;
            }

            var name = NormalizeTargetName(guardian.gameObject.name);
            return string.Equals(
                       name,
                       "Enemy Simple Guardian",
                       StringComparison.Ordinal) ||
                string.Equals(
                    name,
                    "Enemy Simple Guardian Executioner",
                    StringComparison.Ordinal);
        }

        private static bool IsFirstMeleeAnimation(
            EnemySimpleGuardian guardian)
        {
            return guardian != null &&
                guardian.Spine != null &&
                string.Equals(
                    guardian.Spine.AnimationName,
                    "attack2",
                    StringComparison.Ordinal);
        }

        private static bool ShouldUseForcedRangedFallback(
            EnemySimpleGuardian guardian)
        {
            if (!BloodyBattleDifficulty.IsEnabled ||
                !IsRingFallbackTarget(guardian) ||
                TargetObjectField == null)
            {
                return false;
            }

            var target = TargetObjectField.GetValue(guardian)
                as GameObject;
            if (target == null)
            {
                return false;
            }

            var player = target.GetComponent<PlayerFarming>() ??
                target.GetComponentInParent<PlayerFarming>();
            return player != null &&
                Vector2.Distance(
                    guardian.transform.position,
                    player.transform.position) >= SecondMeleeRange;
        }

        private static void ForceRangedFallback(
            EnemySimpleGuardian guardian)
        {
            if (ProjectileRingsMethod == null)
            {
                Debug.LogError(
                    "[3B38.5] Could not resolve the ring attack method.");
                return;
            }

            var gameManager = GameManager.GetInstance();
            if (gameManager != null)
            {
                LastRingField?.SetValue(
                    null,
                    gameManager.CurrentTime);
            }

            if (DataManager.Instance != null)
            {
                DataManager.Instance
                    .LastSimpleGuardianRingProjectiles =
                    TimeManager.TotalElapsedGameTime;
            }

            guardian.StopAllCoroutines();
            guardian.ClearPaths();
            guardian.speed = 0f;
            guardian.moveVX = 0f;
            guardian.moveVY = 0f;
            if (guardian.rb != null)
            {
                guardian.rb.velocity = Vector2.zero;
            }
            guardian.damageColliderEvents?.SetActive(false);
            guardian.state.CURRENT_STATE = StateMachine.State.Idle;

            Plugin.DebugLog(
                "[3B38.5] First melee ended out of range; " +
                $"forcing ring attack: enemy={guardian.name}.");
            try
            {
                ProjectileRingsMethod.Invoke(guardian, null);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[3B38.5] Could not force Guardian ring attack: " +
                    exception);
            }
        }

        private static IEnumerator RunSplitMeleeFight(
            EnemySimpleGuardian guardian,
            IEnumerator original)
        {
            if (original == null)
            {
                yield break;
            }

            var sawFirstAttack = false;
            var handledFirstAttack = false;
            while (original.MoveNext())
            {
                if (!sawFirstAttack &&
                    IsFirstMeleeAnimation(guardian))
                {
                    sawFirstAttack = true;
                }

                if (sawFirstAttack &&
                    !handledFirstAttack &&
                    guardian.state != null &&
                    guardian.state.CURRENT_STATE ==
                        StateMachine.State.RecoverFromAttack &&
                    guardian.state.Timer >=
                        DurationOfAttack(guardian) -
                        RecoveryHandoffWindow)
                {
                    handledFirstAttack = true;

                    // Stop advancing the original coroutine near the end of
                    // the first recovery. Let the already queued idle play
                    // before deciding whether the second slash can continue.
                    while (BloodyBattleDifficulty.IsEnabled &&
                           IsRingFallbackTarget(guardian) &&
                           IsFirstMeleeAnimation(guardian))
                    {
                        yield return null;
                    }

                    if (ShouldUseForcedRangedFallback(guardian))
                    {
                        ForceRangedFallback(guardian);
                        yield break;
                    }
                }

                yield return original.Current;
            }
        }

        private static void ApplyMeleeDamageArea(
            ColliderEvents colliderEvents,
            bool active)
        {
            if (!active ||
                !BloodyBattleDifficulty.IsEnabled ||
                colliderEvents == null)
            {
                return;
            }

            var guardian =
                colliderEvents.GetComponentInParent<EnemySimpleGuardian>();
            if (!IsTarget(guardian) ||
                guardian.state == null ||
                guardian.state.CURRENT_STATE !=
                    StateMachine.State.RecoverFromAttack)
            {
                return;
            }

            var state = GetState(guardian);
            if (state.DamageCollider == null)
            {
                return;
            }

            var now = Time.unscaledTime;
            var animationName =
                guardian.Spine != null
                    ? guardian.Spine.AnimationName
                    : string.Empty;
            bool isSecondHit;
            if (string.Equals(
                    animationName,
                    "attack3",
                    StringComparison.Ordinal))
            {
                isSecondHit = true;
            }
            else if (string.Equals(
                         animationName,
                         "attack2",
                         StringComparison.Ordinal))
            {
                isSecondHit = false;
            }
            else
            {
                isSecondHit =
                    state.NextMeleeHitIsSecond &&
                    now - state.LastMeleeColliderTime <=
                        MeleePairResetDelay;
            }

            state.NextMeleeHitIsSecond = !isSecondHit;
            state.LastMeleeColliderTime = now;

            var hitboxRadius = isSecondHit
                ? SecondMeleeHitboxRadius
                : FirstMeleeHitboxRadius;
            state.DamageCollider.radius = hitboxRadius;

            if (isSecondHit && !state.LoggedSecondArea)
            {
                state.LoggedSecondArea = true;
                Plugin.DebugLog(
                    "[3B38.3] Guardian melee hitbox expanded: " +
                    $"enemy={guardian.name}, segment=2, " +
                    $"radius={state.DamageCollider.radius:F4}.");
            }
            else if (!isSecondHit && !state.LoggedFirstArea)
            {
                state.LoggedFirstArea = true;
                Plugin.DebugLog(
                    "[3B38.3] Guardian melee hitbox expanded: " +
                    $"enemy={guardian.name}, segment=1, " +
                    $"radius={state.DamageCollider.radius:F4}.");
            }
        }

        private static void Register(EnemySimpleGuardian guardian)
        {
            if (!ActiveGuardians.Contains(guardian))
            {
                ActiveGuardians.Add(guardian);
            }
        }

        private static void Unregister(EnemySimpleGuardian guardian)
        {
            ActiveGuardians.Remove(guardian);
        }

        private static bool IsTarget(EnemySimpleGuardian guardian)
        {
            return guardian != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(guardian.gameObject.name));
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

        private sealed class EnhancementState
        {
            internal bool Captured;
            internal bool Applied;
            internal float MaxSpeed;
            internal float AttackSignpost;
            internal float DurationOfAttack;
            internal float GlobalRingAttackDelay;
            internal CircleCollider2D DamageCollider;
            internal float BaseDamageColliderRadius;
            internal bool NextMeleeHitIsSecond;
            internal float LastMeleeColliderTime =
                float.NegativeInfinity;
            internal bool LoggedFirstArea;
            internal bool LoggedSecondArea;
        }

        [HarmonyPatch(
            typeof(EnemySimpleGuardian),
            "ProjectileRings")]
        private static class RingWindupPatch
        {
            private static void Postfix(
                EnemySimpleGuardian __instance)
            {
                BeginRangedAnimation(
                    __instance,
                    RingWindupDuration);
            }
        }

        [HarmonyPatch(
            typeof(EnemySimpleGuardian),
            "ProjectileBoomerangs")]
        private static class BoomerangWindupPatch
        {
            private static void Postfix(
                EnemySimpleGuardian __instance)
            {
                BeginRangedAnimation(
                    __instance,
                    BoomerangWindupDuration);
            }
        }

        [HarmonyPatch(
            typeof(EnemySimpleGuardian),
            "FightPlayer")]
        private static class BaseFightPlayerFallbackPatch
        {
            private static void Postfix(
                EnemySimpleGuardian __instance,
                ref IEnumerator __result)
            {
                if (BloodyBattleDifficulty.IsEnabled &&
                    IsRingFallbackTarget(__instance))
                {
                    __result = RunSplitMeleeFight(
                        __instance,
                        __result);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySimpleGuardianExecutioner),
            "FightPlayer")]
        private static class ExecutionerFightPlayerFallbackPatch
        {
            private static void Postfix(
                EnemySimpleGuardian __instance,
                ref IEnumerator __result)
            {
                if (BloodyBattleDifficulty.IsEnabled &&
                    IsRingFallbackTarget(__instance))
                {
                    __result = RunSplitMeleeFight(
                        __instance,
                        __result);
                }
            }
        }

        [HarmonyPatch(
            typeof(ColliderEvents),
            nameof(ColliderEvents.SetActive))]
        private static class MeleeDamageAreaPatch
        {
            private static void Postfix(
                ColliderEvents __instance,
                bool active)
            {
                ApplyMeleeDamageArea(__instance, active);
            }
        }

        [HarmonyPatch(
            typeof(EnemySimpleGuardian),
            nameof(EnemySimpleGuardian.OnEnable))]
        private static class EnablePatch
        {
            private static void Postfix(
                EnemySimpleGuardian __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Register(__instance);
                if (BloodyBattleDifficulty.IsEnabled)
                {
                    Apply(__instance);
                }
                else
                {
                    Restore(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySimpleGuardian),
            nameof(EnemySimpleGuardian.OnDisable))]
        private static class DisablePatch
        {
            private static void Postfix(
                EnemySimpleGuardian __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Restore(__instance);
                RestoreRangedAnimation(__instance);
                Unregister(__instance);
            }
        }
    }

    internal sealed class EnemySimpleGuardianRangedWindupPulse :
        MonoBehaviour
    {
        private EnemySimpleGuardian guardian;
        private float baselineTimeScale = 1f;
        private float speedMultiplier = 1f;
        private float remaining;
        private bool active;

        internal void Begin(
            EnemySimpleGuardian target,
            float duration,
            float playbackMultiplier)
        {
            if (target == null ||
                target.Spine == null ||
                duration <= 0f ||
                playbackMultiplier <= 1f)
            {
                return;
            }

            if (!active)
            {
                baselineTimeScale = target.Spine.timeScale;
            }

            guardian = target;
            speedMultiplier = playbackMultiplier;
            remaining = duration;
            active = true;
            guardian.Spine.timeScale =
                baselineTimeScale * speedMultiplier;
        }

        internal void Stop()
        {
            if (!active)
            {
                return;
            }

            active = false;
            remaining = 0f;
            if (guardian != null && guardian.Spine != null)
            {
                guardian.Spine.timeScale = baselineTimeScale;
            }
        }

        private void Update()
        {
            if (!active)
            {
                return;
            }

            if (!BloodyBattleDifficulty.IsEnabled ||
                guardian == null ||
                guardian.Spine == null)
            {
                Stop();
                return;
            }

            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                Stop();
            }
        }

        private void OnDisable()
        {
            Stop();
        }
    }

}
