using BloodyBattleBalance.GameModes;
using DG.Tweening;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHoleLowHealthBurrowMechanic
    {
        private const string TargetName = "Enemy Hole";
        private const string BurrowedAnimation = "static";
        private const string SpineBurrowAnimation = "burrow";
        private const float TriggerHealthFraction = 0.5f;
        private const float HealFractionPerTick = 0.03f;
        private const float HealIntervalSeconds = 0.25f;
        private const float NativeBurrowSeconds = 0.5f;
        private const float RetreatSettleSeconds = 0.15f;
        private const float NativeCombatTimeoutSeconds = 5f;
        private const float MovementAuditSeconds = 1.5f;
        private const int MovementAuditPasses = 3;
        private const float FullHealthTolerance = 0.0001f;

        private enum BurrowPhase
        {
            Idle,
            Retreating,
            Burrowed,
            Emerging
        }

        private sealed class BurrowState
        {
            internal BurrowPhase Phase;
            internal Coroutine Routine;
            internal bool Active;
            internal bool AbilityArmed;
            internal bool WasAttacking;
            internal bool WasInvincible;
            internal bool WasImmuneToKnockback;
            internal bool WasDormant;
            internal bool SpineWasActive;
            internal bool TrapWasActive;
            internal bool DamageColliderWasActive;

            internal void ResetOnEnable()
            {
                Phase = BurrowPhase.Idle;
                Routine = null;
                Active = false;
                AbilityArmed = true;
                WasAttacking = false;
                WasInvincible = false;
                WasImmuneToKnockback = false;
                WasDormant = false;
                SpineWasActive = true;
                TrapWasActive = true;
                DamageColliderWasActive = true;
            }
        }

        private static readonly ConditionalWeakTable<
            EnemyHole,
            BurrowState> States =
                new ConditionalWeakTable<
                    EnemyHole,
                    BurrowState>();

        private static readonly List<EnemyHole> ActiveEnemies =
            new List<EnemyHole>(8);

        private static readonly AccessTools.FieldRef<
            EnemyHole,
            bool> IsAttacking =
                AccessTools.FieldRefAccess<
                    EnemyHole,
                    bool>(
                        "isAttacking");

        private static readonly AccessTools.FieldRef<
            EnemyHole,
            Coroutine> AttackRoutineReference =
                AccessTools.FieldRefAccess<
                    EnemyHole,
                    Coroutine>(
                        "attackRoutineRef");

        private static readonly AccessTools.FieldRef<
            EnemyHole,
            Tween> MoveTween =
                AccessTools.FieldRefAccess<
                    EnemyHole,
                    Tween>(
                        "moveTween");

        private static readonly AccessTools.FieldRef<
            EnemyHole,
            bool> IsInterrupted =
                AccessTools.FieldRefAccess<
                    EnemyHole,
                    bool>(
                        "isInterrupted");

        private static readonly AccessTools.FieldRef<
            EnemyHole,
            bool> DisableForces =
                AccessTools.FieldRefAccess<
                    EnemyHole,
                    bool>(
                        "DisableForces");

        private static readonly AccessTools.FieldRef<
            EnemyHole,
            Coroutine> KnockRoutine =
                AccessTools.FieldRefAccess<
                    EnemyHole,
                    Coroutine>(
                        "knockRoutine");

        private static readonly Func<
            EnemyHole,
            IEnumerator> AttackRoutine =
                CreateAttackRoutineDelegate();

        private static readonly Func<
            EnemyHole,
            IEnumerator> AttackPlayer =
                CreateAttackPlayerDelegate();

        private static bool initialized;
        private static bool shuttingDown;

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized =
                AttackRoutine != null &&
                AttackPlayer != null;
            Plugin.DebugLog(
                "[3B83.0] Enemy Hole low-health burrow armed: " +
                "trigger=<50%, heal=3% maxHP/0.25s, " +
                "emerge=player-in-snap-zone.");
            Trace(
                "module initialized: " +
                $"trigger={TriggerHealthFraction:P0}, " +
                $"heal={HealFractionPerTick:P0}/" +
                $"{HealIntervalSeconds:F2}s, " +
                $"attackRoutine={AttackRoutine != null}, " +
                $"attackPlayer={AttackPlayer != null}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            initialized = false;
            ActiveEnemies.Clear();
        }

        internal static void OnEnemyEnabled(EnemyHole enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var target = IsTarget(enemy);
            Trace(
                "OnEnable entered: " +
                $"hole={enemy.GetInstanceID()} " +
                $"name={enemy.name} target={target} " +
                $"bloody={BloodyBattleDifficulty.IsEnabled}.");
            if (!target)
            {
                return;
            }

            var state = GetState(enemy);
            state.ResetOnEnable();
            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }
        }

        internal static void OnEnemyDisabled(
            EnemyHole enemy,
            string reason,
            bool restoreSnapshot = true)
        {
            if (enemy == null || !IsTarget(enemy))
            {
                return;
            }

            Trace(
                "OnDisable entered: " +
                $"hole={enemy.GetInstanceID()} " +
                $"reason={reason}.");
            CleanupState(enemy, reason, restoreSnapshot);
            ActiveEnemies.Remove(enemy);
            States.Remove(enemy);
        }

        internal static void OnEnemyHit(EnemyHole enemy)
        {
            if (!IsEnabled ||
                enemy == null ||
                !IsTarget(enemy) ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                return;
            }

            var health = enemy.health;
            var threshold =
                health.totalHP *
                TriggerHealthFraction;
            var state = GetState(enemy);
            Trace(
                "OnHit gate: " +
                $"hole={enemy.GetInstanceID()} " +
                $"hp={health.HP:F2}/{health.totalHP:F2} " +
                $"threshold={threshold:F2} " +
                $"active={state.Active} " +
                $"armed={state.AbilityArmed}.");
            if (state.Active ||
                !state.AbilityArmed ||
                health.HP >= threshold)
            {
                return;
            }

            BeginRecovery(enemy, state);
        }

        private static void BeginRecovery(
            EnemyHole enemy,
            BurrowState state)
        {
            CaptureSnapshot(enemy, state);
            state.AbilityArmed = false;
            state.Active = true;
            state.Phase = BurrowPhase.Retreating;

            var attackRoutine = AttackRoutineReference(enemy);
            if (attackRoutine != null)
            {
                enemy.StopCoroutine(attackRoutine);
            }

            AttackRoutineReference(enemy) = null;
            var moveTween = MoveTween(enemy);
            if (moveTween != null)
            {
                moveTween.Kill(false);
                MoveTween(enemy) = null;
            }

            enemy.StopAllCoroutines();
            ClearInterruptedKnockback(enemy);
            enemy.ClearPaths();
            IsAttacking(enemy) = true;
            if (enemy.damageColliderEvents != null)
            {
                enemy.damageColliderEvents.SetActive(false);
            }

            enemy.health.invincible = true;
            enemy.isImmuneToKnockback = true;
            state.Routine = enemy.StartCoroutine(
                RecoveryRoutine(enemy, state));
            Trace(
                "recovery started: " +
                $"hole={enemy.GetInstanceID()} " +
                $"hp={enemy.health.HP:F2}/" +
                $"{enemy.health.totalHP:F2}.");
        }

        private static IEnumerator RecoveryRoutine(
            EnemyHole enemy,
            BurrowState state)
        {
            var spineDuration =
                PlayRetreatAnimation(enemy);
            state.Phase = BurrowPhase.Retreating;
            yield return WaitForRetreatAnimation(
                enemy,
                state,
                spineDuration);

            if (!CanContinue(enemy, state))
            {
                yield break;
            }

            EnterNativeDormantState(enemy, state);
            Trace(
                "burrowed: " +
                $"hole={enemy.GetInstanceID()} " +
                $"spineActive={enemy.Spine?.gameObject.activeSelf} " +
                $"trapActive={enemy.Trap?.gameObject.activeSelf} " +
                $"dormant={enemy.health.Dormant} " +
                $"invincible={enemy.health.invincible} " +
                $"armed={state.AbilityArmed}.");

            if (IsPlayerInsideSnapZone(enemy) &&
                StartNativeEmergence(
                    enemy,
                    state,
                    "player already inside snap zone"))
            {
                yield return FinishAfterNativeEmergence(
                    enemy,
                    state);
                yield break;
            }

            while (CanContinue(enemy, state) &&
                state.Phase == BurrowPhase.Burrowed &&
                enemy.health.Dormant &&
                enemy.health.HP < enemy.health.totalHP)
            {
                yield return CoroutineStatics.WaitForScaledSeconds(
                    HealIntervalSeconds,
                    enemy.Trap);
                if (!CanContinue(enemy, state) ||
                    state.Phase != BurrowPhase.Burrowed)
                {
                    yield break;
                }

                if (!enemy.health.Dormant)
                {
                    yield return FinishAfterNativeEmergence(
                        enemy,
                        state);
                    yield break;
                }

                var health = enemy.health;
                var before = health.HP;
                health.Heal(
                    health.totalHP *
                    HealFractionPerTick);
                RefreshHealthBar(enemy);
                Trace(
                    "burrow heal: " +
                    $"hole={enemy.GetInstanceID()} " +
                    $"hp={before:F2}->{health.HP:F2}/" +
                    $"{health.totalHP:F2}.");

                if (health.HP >=
                    health.totalHP - FullHealthTolerance)
                {
                    if (!state.AbilityArmed)
                    {
                        state.AbilityArmed = true;
                        Trace(
                            "full-health burrow ability rearmed: " +
                            $"hole={enemy.GetInstanceID()}.");
                    }

                    break;
                }
            }

            if (!CanContinue(enemy, state))
            {
                yield break;
            }

            if (!enemy.health.Dormant)
            {
                yield return FinishAfterNativeEmergence(
                    enemy,
                    state);
                yield break;
            }

            Trace(
                "burrow waiting for player lure: " +
                $"hole={enemy.GetInstanceID()} " +
                $"hp={enemy.health.HP:F2}/{enemy.health.totalHP:F2} " +
                $"armed={state.AbilityArmed}.");

            while (CanContinue(enemy, state) &&
                state.Phase == BurrowPhase.Burrowed &&
                enemy.health.Dormant)
            {
                yield return null;
            }

            if (!CanContinue(enemy, state))
            {
                yield break;
            }

            if (!enemy.health.Dormant)
            {
                yield return FinishAfterNativeEmergence(
                    enemy,
                    state);
            }
        }

        private static float PlayRetreatAnimation(
            EnemyHole enemy)
        {
            if (enemy.Trap != null)
            {
                enemy.Trap.gameObject.SetActive(false);
            }

            var spineDuration = PlaySpineBurrow(enemy);
            Trace(
                "retreat animation started: " +
                $"hole={enemy.GetInstanceID()} " +
                $"spine={SpineBurrowAnimation}:{spineDuration:F2}s " +
                $"spineScale={enemy.Spine?.timeScale:F2} " +
                $"trapHidden={enemy.Trap?.gameObject.activeSelf == false}.");
            return spineDuration;
        }

        private static IEnumerator WaitForRetreatAnimation(
            EnemyHole enemy,
            BurrowState state,
            float spineDuration)
        {
            spineDuration = Mathf.Max(
                NativeBurrowSeconds,
                spineDuration);
            var elapsedSpine = 0f;
            var elapsedUnscaled = 0f;
            while (CanContinue(enemy, state))
            {
                var spineDone =
                    elapsedSpine >= spineDuration;
                if (spineDone)
                {
                    break;
                }

                if (elapsedUnscaled >=
                    NativeCombatTimeoutSeconds)
                {
                    Trace(
                        "retreat animation wait timed out: " +
                        $"hole={enemy.GetInstanceID()} " +
                        $"spine={elapsedSpine:F2}/{spineDuration:F2}.");
                    break;
                }

                var deltaTime = Time.deltaTime;
                elapsedSpine += deltaTime *
                    Mathf.Abs(enemy.Spine?.timeScale ?? 1f);
                elapsedUnscaled += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!CanContinue(enemy, state))
            {
                yield break;
            }

            yield return CoroutineStatics.WaitForScaledSeconds(
                RetreatSettleSeconds,
                enemy.Spine);
            Trace(
                "retreat animation completed: " +
                $"hole={enemy.GetInstanceID()} " +
                $"spine={elapsedSpine:F2}/{spineDuration:F2} " +
                $"trapHidden={enemy.Trap?.gameObject.activeSelf == false}.");
        }

        private static float PlaySpineBurrow(
            EnemyHole enemy)
        {
            if (enemy.Spine == null)
            {
                return 0f;
            }

            enemy.Spine.gameObject.SetActive(true);
            enemy.Spine.AnimationState.ClearTrack(0);
            var entry =
                enemy.Spine.AnimationState.SetAnimation(
                    0,
                    SpineBurrowAnimation,
                    false);
            if (entry == null ||
                entry.Animation == null ||
                entry.Animation.Duration <= 0f)
            {
                return NativeBurrowSeconds;
            }

            entry.MixDuration = 0f;
            return entry.Animation.Duration;
        }

        private static void EnterNativeDormantState(
            EnemyHole enemy,
            BurrowState state)
        {
            state.Phase = BurrowPhase.Burrowed;
            if (enemy.Trap != null)
            {
                enemy.Trap.gameObject.SetActive(true);
                enemy.Trap.AnimationState.ClearTrack(0);
                var entry =
                    enemy.Trap.AnimationState.SetAnimation(
                    0,
                    BurrowedAnimation,
                    false);
                if (entry != null)
                {
                    entry.MixDuration = 0f;
                }
            }

            if (enemy.Spine != null)
            {
                enemy.Spine.gameObject.SetActive(false);
            }

            if (enemy.damageColliderEvents != null)
            {
                enemy.damageColliderEvents.SetActive(false);
            }

            enemy.health.Dormant = true;
            enemy.health.invincible = true;
            enemy.isImmuneToKnockback = true;
            IsAttacking(enemy) = false;
        }

        private static bool StartNativeEmergence(
            EnemyHole enemy,
            BurrowState state,
            string reason)
        {
            if (enemy == null ||
                state == null ||
                !state.Active ||
                state.Phase != BurrowPhase.Burrowed ||
                enemy.health == null ||
                !enemy.health.Dormant ||
                IsAttacking(enemy))
            {
                return false;
            }

            if (AttackPlayer == null)
            {
                Trace(
                    "native emergence unavailable: " +
                    $"hole={enemy.GetInstanceID()}.");
                return false;
            }

            state.Phase = BurrowPhase.Emerging;
            IsAttacking(enemy) = false;
            enemy.StartCoroutine(AttackPlayer(enemy));
            Trace(
                "native emergence started: " +
                $"hole={enemy.GetInstanceID()} " +
                $"reason={reason} " +
                $"hp={enemy.health.HP:F2}/{enemy.health.totalHP:F2} " +
                $"armed={state.AbilityArmed}.");
            return true;
        }

        private static IEnumerator FinishAfterNativeEmergence(
            EnemyHole enemy,
            BurrowState state)
        {
            Trace(
                "native emergence owns combat state: " +
                $"hole={enemy.GetInstanceID()} " +
                $"hp={enemy.health.HP:F2}/{enemy.health.totalHP:F2} " +
                $"armed={state.AbilityArmed}.");
            state.Active = false;
            state.Phase = BurrowPhase.Idle;
            state.Routine = enemy.StartCoroutine(
                RestoreNativeCombatState(enemy, state));
            yield break;
        }

        private static IEnumerator RestoreNativeCombatState(
            EnemyHole enemy,
            BurrowState state)
        {
            var remaining = NativeCombatTimeoutSeconds;
            while (enemy != null &&
                enemy.health != null &&
                enemy.health.HP > 0f &&
                enemy.gameObject.activeInHierarchy &&
                AttackRoutineReference(enemy) == null &&
                remaining > 0f)
            {
                remaining -= Time.deltaTime;
                yield return null;
            }

            if (enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                !enemy.gameObject.activeInHierarchy)
            {
                state.Routine = null;
                yield break;
            }

            var hadNativeRoutine =
                AttackRoutineReference(enemy) != null;
            IsInterrupted(enemy) = false;
            enemy.isImmuneToKnockback = false;
            if (enemy.rb != null)
            {
                enemy.rb.constraints =
                    RigidbodyConstraints2D.FreezeRotation;
            }

            if (!hadNativeRoutine)
            {
                IsAttacking(enemy) = false;
                AttackRoutineReference(enemy) =
                    enemy.StartCoroutine(
                        AttackRoutine(enemy));
            }

            Trace(
                "native combat state restored: " +
                $"hole={enemy.GetInstanceID()} " +
                $"routine={hadNativeRoutine} " +
                $"dormant={enemy.health.Dormant} " +
                $"invincible={enemy.health.invincible} " +
                $"attacking={IsAttacking(enemy)} " +
                $"constraints={enemy.rb?.constraints} " +
                $"position={enemy.transform.position}.");

            for (var pass = 0;
                 pass < MovementAuditPasses;
                 pass++)
            {
                var startPosition = enemy.transform.position;
                yield return CoroutineStatics.WaitForScaledSeconds(
                    MovementAuditSeconds,
                    enemy.Spine);
                if (enemy == null ||
                    enemy.health == null ||
                    enemy.health.HP <= 0f ||
                    !enemy.gameObject.activeInHierarchy)
                {
                    state.Routine = null;
                    yield break;
                }

                var target = enemy.GetClosestTarget(
                    false,
                    true,
                    true,
                    false);
                var moved = Vector3.Distance(
                    startPosition,
                    enemy.transform.position);
                var targetDistance =
                    target != null
                        ? Vector2.Distance(
                            enemy.transform.position,
                            target.transform.position)
                        : -1f;
                var animation =
                    enemy.Spine?.AnimationState?
                        .GetCurrent(0)?.Animation?.Name ??
                    string.Empty;
                Trace(
                    "native movement audit: " +
                    $"hole={enemy.GetInstanceID()} " +
                    $"pass={pass + 1} " +
                    $"moved={moved:F2} " +
                    $"targetDistance={targetDistance:F2} " +
                    $"routine={AttackRoutineReference(enemy) != null} " +
                    $"interrupted={IsInterrupted(enemy)} " +
                    $"state={enemy.state?.CURRENT_STATE} " +
                    $"animation={animation} " +
                    $"path={enemy.pathToFollow?.Count ?? 0} " +
                    $"speed={enemy.speed:F2}.");

                if (moved < 0.1f &&
                    targetDistance >
                        enemy.sideSlamDistance + 0.5f &&
                    string.Equals(
                        animation,
                        "idle",
                        StringComparison.Ordinal))
                {
                    RestartNativeAttackRoutine(
                        enemy,
                        $"movement audit pass {pass + 1}");
                }
            }

            state.Routine = null;
        }

        private static void ClearInterruptedKnockback(
            EnemyHole enemy)
        {
            var forcesWereDisabled = DisableForces(enemy);
            var hadKnockRoutine = KnockRoutine(enemy) != null;
            if (!forcesWereDisabled && !hadKnockRoutine)
            {
                return;
            }

            DisableForces(enemy) = false;
            KnockRoutine(enemy) = null;
            if (enemy.rb != null)
            {
                enemy.rb.velocity = Vector2.zero;
            }

            Trace(
                "interrupted knockback cleared: " +
                $"hole={enemy.GetInstanceID()} " +
                $"forcesWereDisabled={forcesWereDisabled} " +
                $"hadKnockRoutine={hadKnockRoutine}.");
        }

        private static void RestartNativeAttackRoutine(
            EnemyHole enemy,
            string reason)
        {
            var routine = AttackRoutineReference(enemy);
            if (routine != null)
            {
                enemy.StopCoroutine(routine);
            }

            AttackRoutineReference(enemy) = null;
            IsAttacking(enemy) = false;
            AttackRoutineReference(enemy) =
                enemy.StartCoroutine(
                    AttackRoutine(enemy));
            Trace(
                "native attack routine restarted: " +
                $"hole={enemy.GetInstanceID()} " +
                $"reason={reason}.");
        }

        private static bool IsPlayerInsideSnapZone(
            EnemyHole enemy)
        {
            if (enemy.snapColliderEvents == null)
            {
                return false;
            }

            var snapCollider =
                enemy.snapColliderEvents.GetComponent<Collider2D>();
            if (snapCollider == null ||
                !snapCollider.enabled)
            {
                return false;
            }

            var players = PlayerFarming.players;
            if (players == null)
            {
                return false;
            }

            for (var index = 0;
                 index < players.Count;
                 index++)
            {
                var player = players[index];
                if (player == null ||
                    !player.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (snapCollider.OverlapPoint(
                    player.transform.position))
                {
                    Trace(
                        "player found inside snap zone: " +
                        $"hole={enemy.GetInstanceID()} " +
                        $"player={player.GetInstanceID()}.");
                    return true;
                }
            }

            return false;
        }

        private static void RefreshHealthBar(
            EnemyHole enemy)
        {
            var hpBar = enemy.GetComponent<ShowHPBar>();
            if (hpBar != null)
            {
                hpBar.OnHit(
                    enemy.gameObject,
                    Vector3.zero,
                    Health.AttackTypes.Melee,
                    false);
            }
        }

        private static bool CanContinue(
            EnemyHole enemy,
            BurrowState state)
        {
            return enemy != null &&
                state.Active &&
                IsEnabled &&
                enemy.gameObject.activeInHierarchy &&
                enemy.health != null &&
                enemy.health.HP > 0f;
        }

        private static void CaptureSnapshot(
            EnemyHole enemy,
            BurrowState state)
        {
            state.WasAttacking = IsAttacking(enemy);
            state.WasInvincible = enemy.health.invincible;
            state.WasImmuneToKnockback =
                enemy.isImmuneToKnockback;
            state.WasDormant =
                enemy.health.Dormant;
            state.SpineWasActive =
                enemy.Spine != null &&
                enemy.Spine.gameObject.activeSelf;
            state.TrapWasActive =
                enemy.Trap != null &&
                enemy.Trap.gameObject.activeSelf;
            state.DamageColliderWasActive =
                enemy.damageColliderEvents != null &&
                enemy.damageColliderEvents.gameObject.activeSelf;
        }

        private static void RestoreSnapshot(
            EnemyHole enemy,
            BurrowState state)
        {
            if (enemy == null)
            {
                return;
            }

            if (enemy.health != null)
            {
                enemy.health.invincible =
                    state.WasInvincible;
                enemy.health.Dormant =
                    state.WasDormant;
            }

            enemy.isImmuneToKnockback =
                state.WasImmuneToKnockback;
            IsAttacking(enemy) = state.WasAttacking;
            if (enemy.Spine != null)
            {
                enemy.Spine.gameObject.SetActive(
                    state.SpineWasActive);
            }

            if (enemy.Trap != null)
            {
                enemy.Trap.gameObject.SetActive(
                    state.TrapWasActive);
            }

            if (enemy.damageColliderEvents != null)
            {
                enemy.damageColliderEvents.SetActive(
                    state.DamageColliderWasActive);
            }
        }

        private static void RestoreAll(string reason)
        {
            var enemies = new List<EnemyHole>(
                ActiveEnemies);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                CleanupState(
                    enemies[index],
                    reason,
                    restoreSnapshot: true);
                if (!shuttingDown)
                {
                    ResumeNativeCombat(enemies[index]);
                }
            }

            Trace(
                "restoreAll: " +
                $"reason={reason} enemies={enemies.Count}.");
        }

        private static void ResumeNativeCombat(
            EnemyHole enemy)
        {
            if (enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                !enemy.gameObject.activeInHierarchy ||
                AttackRoutineReference(enemy) != null)
            {
                return;
            }

            IsAttacking(enemy) = false;
            AttackRoutineReference(enemy) =
                enemy.StartCoroutine(
                    AttackRoutine(enemy));
            Trace(
                "native combat restored: " +
                $"hole={enemy.GetInstanceID()}.");
        }

        private static void CleanupState(
            EnemyHole enemy,
            string reason,
            bool restoreSnapshot)
        {
            if (enemy == null ||
                !States.TryGetValue(enemy, out var state))
            {
                return;
            }

            if (state.Routine != null)
            {
                try
                {
                    enemy.StopCoroutine(state.Routine);
                }
                catch
                {
                }

                state.Routine = null;
            }

            if (restoreSnapshot &&
                state.Active)
            {
                RestoreSnapshot(enemy, state);
            }

            state.Active = false;
            state.Phase = BurrowPhase.Idle;
            state.AbilityArmed = true;
            Trace(
                "cleanup: " +
                $"hole={enemy.GetInstanceID()} " +
                $"reason={reason}.");
        }

        private static BurrowState GetState(
            EnemyHole enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static bool IsTarget(EnemyHole enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static Func<EnemyHole, IEnumerator>
            CreateAttackRoutineDelegate()
        {
            var method = AccessTools.Method(
                typeof(EnemyHole),
                "AttackRoutine");
            if (method == null)
            {
                return null;
            }

            return (Func<EnemyHole, IEnumerator>)
                Delegate.CreateDelegate(
                    typeof(Func<
                        EnemyHole,
                        IEnumerator>),
                    method);
        }

        private static Func<
            EnemyHole,
            IEnumerator> CreateAttackPlayerDelegate()
        {
            var method = AccessTools.Method(
                typeof(EnemyHole),
                "AttackPlayer",
                Type.EmptyTypes);
            if (method == null)
            {
                return null;
            }

            return (Func<
                EnemyHole,
                IEnumerator>)
                    Delegate.CreateDelegate(
                        typeof(Func<
                            EnemyHole,
                            IEnumerator>),
                        method);
        }

        private static string NormalizeTargetName(
            string rawName)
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

            const string cloneSuffix = "(Clone)";
            if (name.EndsWith(
                    cloneSuffix,
                    StringComparison.Ordinal))
            {
                name = name
                    .Substring(
                        0,
                        name.Length - cloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        internal static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = Path.GetFullPath(
                    Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(
                        directory,
                        "3b83.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyHole),
            nameof(EnemyHole.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyHole __instance)
            {
                OnEnemyEnabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHole),
            nameof(EnemyHole.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyHole __instance)
            {
                OnEnemyDisabled(__instance, "OnDisable");
            }
        }

        [HarmonyPatch(
            typeof(EnemyHole),
            nameof(EnemyHole.OnDie))]
        private static class OnDiePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyHole __instance)
            {
                OnEnemyDisabled(
                    __instance,
                    "OnDie",
                    restoreSnapshot: false);
            }
        }

        [HarmonyPatch(
            typeof(EnemyHole),
            nameof(EnemyHole.OnHit))]
        private static class OnHitPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyHole __instance)
            {
                OnEnemyHit(__instance);
            }
        }
    }
}
