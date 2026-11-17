using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    // 3B42.0 first playable pass for gallery entries 97/98/99.
    // The native EnemySpider attack coroutine and damage collider remain the
    // authority for motion, hit detection, animation, and player damage.
    internal static class EnemySpiderDashMechanic
    {
        private const int MaximumConcurrentDashes = 2;
        private const float MediumMaximumCorrectionDegrees = 20f;
        private const float BigMissRecoverySeconds = 0.6f;
        private const float MediumDoubleMissRecoverySeconds = 1.2f;
        private const float BigDashForce = 1f;
        private const float MediumDashForce = 0.6f;
        private const float MediumSecondDashForce = 0.5f;
        private const float MediumPursuitSpeedMultiplier = 0.82f;
        private const float SmallDashForce = 1.12f;
        private const float BigWindupSeconds = 0.78f;
        private const float MediumFirstWindupSeconds = 0.55f;
        private const float MediumSecondWindupSeconds = 0.3f;
        private const float SmallWindupSeconds = 0.68f;
        private const float BigDashSeconds = 0.38f;
        private const float MediumDashSeconds = 0.22f;
        private const float SmallDashSeconds = 0.18f;
        private const float PursuitRepathInterval = 0.2f;
        private const float PursuitStopRangeMultiplier = 0.72f;
        private const float AttackDistanceTolerance = 0.6f;
        private const float DashDistancePredictionScale = 0.93f;

        private enum SpiderKind
        {
            Big,
            Medium,
            Small
        }

        private sealed class MechanicState
        {
            internal SpiderKind Kind;
            internal bool AttackActive;
            internal bool SlotHeld;
            internal bool SlotWaitLogged;
            internal bool WindupActive;
            internal float WindupStartedAt;
            internal int AttackStage;
            internal bool DashActive;
            internal float DashStartedAt;
            internal float DashDuration;
            internal Vector3 DashStartPosition;
            internal float LastDashDistance;
            internal float DashAngle;
            internal float LastDashAngle;
            internal bool DashHit;
            internal int ConsecutiveMissedDashes;
            internal float FinalRecoverySeconds;
            internal bool OverridesActive;
            internal int OriginalNumberOfAttacks;
            internal float OriginalAttackForceModifier;
            internal float OriginalAttackDuration;
            internal float OriginalSignPostAttackDuration;
            internal GameObject TelegraphRoot;
            internal LineRenderer TelegraphOuter;
            internal LineRenderer TelegraphInner;
            internal LineRenderer TelegraphRailLeft;
            internal LineRenderer TelegraphRailRight;
            internal LineRenderer TelegraphChevronNear;
            internal LineRenderer TelegraphChevronMiddle;
            internal LineRenderer TelegraphChevronFar;
            internal LineRenderer TelegraphStartRing;
            internal LineRenderer TelegraphEndRing;
            internal Material TelegraphOuterMaterial;
            internal Material TelegraphInnerMaterial;
            internal float NextPursuitRepathAt;
            internal int BigDashBulletCount;
            internal int MediumDashBulletCount;
            internal bool PursuitSpeedApplied;
            internal float OriginalPursuitMaxSpeed;
        }

        private static readonly ConditionalWeakTable<
            EnemySpider,
            MechanicState> States =
                new ConditionalWeakTable<EnemySpider, MechanicState>();

        private static readonly HashSet<EnemySpider> ActiveDashes =
            new HashSet<EnemySpider>();

        private static bool warnedMissingTelegraphShader;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            ResetActiveDashes();
            Plugin.DebugLog(
                "[3B42.0] Dash spider tactics armed: " +
                $"targets=97/98/99, maxConcurrent={MaximumConcurrentDashes}, " +
                $"mediumCorrection={MediumMaximumCorrectionDegrees:F0}deg, " +
                $"mediumPursuitSpeed={MediumPursuitSpeedMultiplier:F2}x, " +
                $"mediumForces={MediumDashForce:F2}/{MediumSecondDashForce:F2}, " +
                $"mediumDoubleMissRecovery={MediumDoubleMissRecoverySeconds:F1}s, " +
                $"bigMissRecovery={BigMissRecoverySeconds:F1}s, " +
                "pursuit=vision-range.");
        }

        internal static void Shutdown()
        {
            ResetAll();
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ResetAll();
            }
        }

        private static MechanicState GetState(EnemySpider enemy)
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

        private static bool TryGetKind(
            EnemySpider enemy,
            out SpiderKind kind)
        {
            kind = SpiderKind.Big;
            if (enemy == null)
            {
                return false;
            }

            switch (NormalizeTargetName(enemy.gameObject.name))
            {
                case "Enemy Dash Spider Big":
                    kind = SpiderKind.Big;
                    return true;
                case "Enemy Dash Spider Medium":
                    kind = SpiderKind.Medium;
                    return true;
                case "Enemy Dash Spider Small":
                    kind = SpiderKind.Small;
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsPlayerTarget(EnemySpider enemy)
        {
            return enemy.TargetEnemy != null &&
                enemy.TargetEnemy.team ==
                    Health.Team.PlayerTeam;
        }

        private static bool ShouldApply(EnemySpider enemy)
        {
            return IsEnabled &&
                GameManager.RoomActive &&
                enemy != null &&
                enemy.health != null &&
                enemy.health.CurrentHP > 0f &&
                TryGetKind(enemy, out _) &&
                IsPlayerTarget(enemy);
        }

        internal static IEnumerator RunAttack(
            EnemySpider enemy,
            IEnumerator original)
        {
            if (original == null)
            {
                Debug.LogWarning(
                    "[3B42.0] Native EnemySpider attack enumerator was null; " +
                    "falling back without a dash wrapper.");
                yield break;
            }

            if (!ShouldApply(enemy))
            {
                yield return original;
                yield break;
            }

            var state = GetState(enemy);
            BeginAttack(enemy, state);

            try
            {
                while (true)
                {
                    if (IsEnabled &&
                        state.WindupActive &&
                        !state.DashActive &&
                        !state.SlotHeld &&
                        WindupReady(enemy, state) &&
                        !TryAcquireDashSlot(enemy, state))
                    {
                        if (!state.SlotWaitLogged)
                        {
                            state.SlotWaitLogged = true;
                            Plugin.DebugLog(
                                "[3B42.0] Dash launch waiting for a slot: " +
                                $"enemy={enemy.name}, active=" +
                                $"{CountActiveDashes(enemy)}/" +
                                $"{MaximumConcurrentDashes}.");
                        }

                        yield return null;
                        continue;
                    }

                    if (state.DashActive &&
                        state.Kind == SpiderKind.Big)
                    {
                        state.BigDashBulletCount +=
                            EnemySpiderBigDashBulletMechanic.TryFire(
                                enemy,
                                state.DashAngle);
                    }

                    if (state.DashActive &&
                        Time.time - state.DashStartedAt >=
                        state.DashDuration)
                    {
                        FinishDash(enemy, state);
                    }

                    if (!original.MoveNext())
                    {
                        break;
                    }

                    if (IsEnabled)
                    {
                        ObserveState(enemy, state);
                        if (state.WindupActive)
                        {
                            UpdateTelegraphColor(enemy, state);
                        }
                    }

                    yield return original.Current;
                }
            }
            finally
            {
                FinishAttack(enemy, state, "attack routine completed");
            }
        }

        internal static void MaintainPursuit(EnemySpider enemy)
        {
            SpiderKind kind;
            if (!IsEnabled ||
                GameManager.RoomActive == false ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.CurrentHP <= 0f ||
                !TryGetKind(enemy, out kind) ||
                enemy.Attacking ||
                enemy.state == null ||
                !IsPlayerTarget(enemy) ||
                enemy.VisionRange <= 0)
            {
                RestorePursuitSpeed(enemy);
                return;
            }

            var currentState = enemy.state.CURRENT_STATE;
            if (currentState != StateMachine.State.Idle &&
                currentState != StateMachine.State.Moving)
            {
                RestorePursuitSpeed(enemy);
                return;
            }

            var target = enemy.TargetEnemy;
            var enemyPosition = enemy.transform.position;
            var targetPosition = target.transform.position;
            var distance = Vector3.Distance(
                enemyPosition,
                targetPosition);
            var attackDistance = (float)enemy.VisionRange;
            if (distance <=
                attackDistance + AttackDistanceTolerance)
            {
                RestorePursuitSpeed(enemy);
                return;
            }

            var state = GetState(enemy);
            ApplyMediumPursuitSpeed(enemy, state, kind);
            if (Time.time < state.NextPursuitRepathAt)
            {
                return;
            }

            var stopDistance = Mathf.Clamp(
                attackDistance * PursuitStopRangeMultiplier,
                0.8f,
                attackDistance - 0.25f);
            var awayFromTarget = Vector3.Normalize(
                enemyPosition - targetPosition);
            if (awayFromTarget.sqrMagnitude < 0.001f)
            {
                awayFromTarget = Vector3.right;
            }

            var destination =
                targetPosition +
                awayFromTarget * stopDistance;
            enemy.givePath(
                destination,
                target.gameObject,
                false,
                false);
            state.NextPursuitRepathAt =
                Time.time + PursuitRepathInterval;
        }

        private static void ApplyMediumPursuitSpeed(
            EnemySpider enemy,
            MechanicState state,
            SpiderKind kind)
        {
            if (kind != SpiderKind.Medium ||
                state.PursuitSpeedApplied ||
                enemy == null)
            {
                return;
            }

            state.OriginalPursuitMaxSpeed = enemy.maxSpeed;
            enemy.maxSpeed *= MediumPursuitSpeedMultiplier;
            state.PursuitSpeedApplied = true;
            Plugin.DebugLog(
                "[3B42.2] Medium spider pursuit speed reduced: " +
                $"enemy={enemy.name}, " +
                $"multiplier={MediumPursuitSpeedMultiplier:F2}, " +
                $"maxSpeed={enemy.maxSpeed:F4}.");
        }

        private static void RestorePursuitSpeed(EnemySpider enemy)
        {
            if (enemy == null)
            {
                return;
            }

            RestorePursuitSpeed(enemy, GetState(enemy));
        }

        private static void RestorePursuitSpeed(
            EnemySpider enemy,
            MechanicState state)
        {
            if (enemy == null ||
                state == null ||
                !state.PursuitSpeedApplied)
            {
                return;
            }

            enemy.maxSpeed = state.OriginalPursuitMaxSpeed;
            state.OriginalPursuitMaxSpeed = 0f;
            state.PursuitSpeedApplied = false;
        }

        internal static bool TryClaimExpandedAttack(
            EnemySpider enemy)
        {
            if (!IsEnabled ||
                !GameManager.RoomActive ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.CurrentHP <= 0f ||
                !TryGetKind(enemy, out _) ||
                !IsPlayerTarget(enemy) ||
                enemy.Attacking ||
                enemy.AttackDelay >= 0f)
            {
                return false;
            }

            var gameManager = GameManager.GetInstance();
            if (gameManager == null)
            {
                return false;
            }

            var initialDelay = AccessTools.FieldRefAccess<
                EnemySpider,
                float>("initialAttackDelayTimer")(enemy);
            if (gameManager.CurrentTime <= initialDelay)
            {
                return false;
            }

            var distance = Vector3.Distance(
                enemy.transform.position,
                enemy.TargetEnemy.transform.position);
            if (distance >
                enemy.VisionRange + AttackDistanceTolerance)
            {
                return false;
            }

            return true;
        }

        private static void BeginAttack(
            EnemySpider enemy,
            MechanicState state)
        {
            ResetRuntime(enemy, state, "new attack");

            SpiderKind kind;
            if (!TryGetKind(enemy, out kind))
            {
                return;
            }

            state.Kind = kind;
            state.AttackActive = true;
            state.AttackStage = 0;
            state.FinalRecoverySeconds = 0f;
            state.LastDashDistance = 0f;
            state.OverridesActive = true;
            state.OriginalNumberOfAttacks = enemy.NumberOfAttacks;
            state.OriginalAttackForceModifier =
                enemy.AttackForceModifier;
            state.OriginalAttackDuration = enemy.AttackDuration;
            state.OriginalSignPostAttackDuration =
                enemy.SignPostAttackDuration;

            switch (kind)
            {
                case SpiderKind.Big:
                    enemy.NumberOfAttacks = 1;
                    enemy.AttackForceModifier = Mathf.Max(
                        enemy.AttackForceModifier,
                        BigDashForce);
                    enemy.SignPostAttackDuration = Mathf.Min(
                        enemy.SignPostAttackDuration,
                        BigWindupSeconds);
                    enemy.AttackDuration = Mathf.Min(
                        enemy.AttackDuration,
                        BigDashSeconds);
                    break;

                case SpiderKind.Medium:
                    enemy.NumberOfAttacks = 2;
                    enemy.AttackForceModifier = Mathf.Max(
                        MediumDashForce,
                        MediumSecondDashForce);
                    enemy.SignPostAttackDuration =
                        MediumFirstWindupSeconds;
                    enemy.AttackDuration = MediumDashSeconds;
                    break;

                case SpiderKind.Small:
                    enemy.NumberOfAttacks = 1;
                    enemy.AttackForceModifier = Mathf.Max(
                        enemy.AttackForceModifier,
                        SmallDashForce);
                    enemy.SignPostAttackDuration = Mathf.Min(
                        enemy.SignPostAttackDuration,
                        SmallWindupSeconds);
                    enemy.AttackDuration = Mathf.Min(
                        enemy.AttackDuration,
                        SmallDashSeconds);
                    break;
            }

            Plugin.DebugLog(
                "[3B42.0] Dash attack prepared: " +
                $"enemy={enemy.name}, kind={kind}, " +
                $"attacks={enemy.NumberOfAttacks}, " +
                $"windup={enemy.SignPostAttackDuration:F2}s, " +
                $"dash={enemy.AttackDuration:F2}s, " +
                $"force={enemy.AttackForceModifier:F2}.");
        }

        private static void ObserveState(
            EnemySpider enemy,
            MechanicState state)
        {
            if (enemy == null || enemy.state == null)
            {
                return;
            }

            var currentState = enemy.state.CURRENT_STATE;
            if (currentState == StateMachine.State.SignPostAttack &&
                !state.WindupActive)
            {
                BeginWindup(enemy, state);
            }
            else if (currentState ==
                    StateMachine.State.RecoverFromAttack &&
                state.WindupActive &&
                !state.DashActive)
            {
                BeginDash(enemy, state);
            }
        }

        private static void BeginWindup(
            EnemySpider enemy,
            MechanicState state)
        {
            state.AttackStage++;
            state.WindupActive = true;
            state.WindupStartedAt = Time.time;
            state.DashHit = false;
            state.SlotWaitLogged = false;

            var direction = enemy.state.LookAngle;
            if (state.Kind == SpiderKind.Medium &&
                state.AttackStage > 1)
            {
                direction = MoveAngleTowards(
                    state.LastDashAngle,
                    direction,
                    MediumMaximumCorrectionDegrees);
            }

            state.DashAngle = direction;
            state.LastDashAngle = direction;
            enemy.state.LookAngle = direction;
            enemy.state.facingAngle = direction;

            ShowTelegraph(enemy, state, direction);
            Plugin.DebugLog(
                "[3B42.0] Dash direction locked: " +
                $"enemy={enemy.name}, kind={state.Kind}, " +
                $"stage={state.AttackStage}, angle={direction:F2}, " +
                $"target={(enemy.TargetEnemy != null ? enemy.TargetEnemy.name : "<none>")}.");
        }

        private static void BeginDash(
            EnemySpider enemy,
            MechanicState state)
        {
            state.WindupActive = false;
            state.DashActive = true;
            state.DashStartedAt = Time.time;
            state.DashDuration = enemy.AttackDuration /
                Mathf.Max(0.01f, enemy.Spine.timeScale);
            state.DashStartPosition = enemy.transform.position;
            state.DashHit = false;
            state.BigDashBulletCount = 0;
            state.MediumDashBulletCount = 0;
            if (state.Kind == SpiderKind.Big)
            {
                EnemySpiderBigDashBulletMechanic.BeginDash(enemy);
            }
            else if (state.Kind == SpiderKind.Medium)
            {
                state.MediumDashBulletCount =
                    EnemySpiderBigDashBulletMechanic.TryFireSingle(
                        enemy,
                        state.DashAngle)
                        ? 1
                        : 0;
            }
            HideTelegraph(state);

            Plugin.DebugLog(
                "[3B42.0] Dash launched: " +
                $"enemy={enemy.name}, kind={state.Kind}, " +
                $"stage={state.AttackStage}, " +
                $"duration={state.DashDuration:F2}s, " +
                $"active={CountActiveDashes(enemy)}/" +
                $"{MaximumConcurrentDashes}.");
        }

        private static void FinishDash(
            EnemySpider enemy,
            MechanicState state)
        {
            if (!state.DashActive)
            {
                return;
            }

            var wasHit = state.DashHit;
            state.DashActive = false;
            state.LastDashDistance =
                Vector3.Distance(
                    enemy.transform.position,
                    state.DashStartPosition);
            EnemySpiderBigDashBulletMechanic.EndDash(enemy);
            ReleaseDashSlot(enemy, state);
            if (enemy.damageColliderEvents != null)
            {
                enemy.damageColliderEvents.SetActive(false);
            }

            if (!wasHit)
            {
                state.ConsecutiveMissedDashes++;
            }
            else
            {
                state.ConsecutiveMissedDashes = 0;
            }

            switch (state.Kind)
            {
                case SpiderKind.Big:
                    if (!wasHit)
                    {
                        state.FinalRecoverySeconds =
                            BigMissRecoverySeconds;
                    }
                    break;

                case SpiderKind.Medium:
                    if (state.AttackStage == 1)
                    {
                        enemy.SignPostAttackDuration =
                            MediumSecondWindupSeconds;
                        enemy.AttackForceModifier =
                            MediumSecondDashForce;
                    }

                    if (state.ConsecutiveMissedDashes >= 2)
                    {
                        state.FinalRecoverySeconds =
                            MediumDoubleMissRecoverySeconds;
                    }
                    break;
            }

            Plugin.DebugLog(
                "[3B42.0] Dash completed: " +
                $"enemy={enemy.name}, kind={state.Kind}, " +
                $"stage={state.AttackStage}, " +
                $"hit={wasHit}, " +
                $"distance={state.LastDashDistance:F2}, " +
                $"bigBullets={state.BigDashBulletCount}, " +
                $"mediumBullets={state.MediumDashBulletCount}, " +
                $"missStreak={state.ConsecutiveMissedDashes}, " +
                $"recovery={state.FinalRecoverySeconds:F2}s.");
        }

        private static bool WindupReady(
            EnemySpider enemy,
            MechanicState state)
        {
            var duration = enemy.SignPostAttackDuration /
                Mathf.Max(0.01f, enemy.Spine.timeScale);
            return Time.time - state.WindupStartedAt >=
                duration - 0.015f;
        }

        private static bool TryAcquireDashSlot(
            EnemySpider enemy,
            MechanicState state)
        {
            PruneActiveDashes();
            if (CountActiveDashes(enemy) >= MaximumConcurrentDashes)
            {
                return false;
            }

            ActiveDashes.Add(enemy);
            state.SlotHeld = true;
            state.SlotWaitLogged = false;
            return true;
        }

        private static void ReleaseDashSlot(
            EnemySpider enemy,
            MechanicState state)
        {
            if (state.SlotHeld)
            {
                ActiveDashes.Remove(enemy);
                state.SlotHeld = false;
            }
        }

        private static int CountActiveDashes(EnemySpider roomOwner)
        {
            var count = 0;
            foreach (var candidate in ActiveDashes)
            {
                if (candidate == null ||
                    roomOwner == null ||
                    candidate.gameObject.scene !=
                        roomOwner.gameObject.scene)
                {
                    continue;
                }

                count++;
            }

            return count;
        }

        private static void PruneActiveDashes()
        {
            ActiveDashes.RemoveWhere(
                enemy => enemy == null ||
                    !enemy.isActiveAndEnabled ||
                    enemy.health == null ||
                    enemy.health.CurrentHP <= 0f);
        }

        private static void ResetActiveDashes()
        {
            ActiveDashes.Clear();
        }

        private static void ResetAll()
        {
            var spiders = EnemySpider.EnemySpiders;
            for (var index = spiders.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = spiders[index];
                if (enemy != null)
                {
                    ResetState(enemy, "difficulty disabled");
                }
            }

            ResetActiveDashes();
        }

        private static void ResetRuntime(
            EnemySpider enemy,
            MechanicState state,
            string reason)
        {
            ReleaseDashSlot(enemy, state);
            HideTelegraph(state);
            RestorePursuitSpeed(enemy, state);
            state.AttackActive = false;
            state.WindupActive = false;
            state.DashActive = false;
            state.AttackStage = 0;
            state.SlotWaitLogged = false;
            state.FinalRecoverySeconds = 0f;
            state.LastDashDistance = 0f;
            RestoreFieldOverrides(enemy, state, reason);
        }

        private static void ResetState(
            EnemySpider enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            ResetRuntime(enemy, state, reason);
            state.ConsecutiveMissedDashes = 0;
        }

        private static void FinishAttack(
            EnemySpider enemy,
            MechanicState state,
            string reason)
        {
            if (enemy == null)
            {
                HideTelegraph(state);
                state.AttackActive = false;
                return;
            }

            state.WindupActive = false;
            state.DashActive = false;
            RestorePursuitSpeed(enemy, state);
            ReleaseDashSlot(enemy, state);
            HideTelegraph(state);

            if (state.FinalRecoverySeconds > 0f)
            {
                enemy.AttackDelay = Mathf.Max(
                    enemy.AttackDelay,
                    state.FinalRecoverySeconds);
            }

            var recovery = state.FinalRecoverySeconds;
            state.AttackActive = false;
            state.AttackStage = 0;
            state.FinalRecoverySeconds = 0f;
            RestoreFieldOverrides(enemy, state, reason);

            if (state.Kind == SpiderKind.Medium &&
                state.ConsecutiveMissedDashes >= 2)
            {
                state.ConsecutiveMissedDashes = 0;
            }

            Plugin.DebugLog(
                "[3B42.0] Dash attack finished: " +
                $"enemy={enemy.name}, kind={state.Kind}, " +
                $"recovery={recovery:F2}s, reason={reason}.");
        }

        private static void RestoreFieldOverrides(
            EnemySpider enemy,
            MechanicState state,
            string reason)
        {
            if (!state.OverridesActive || enemy == null)
            {
                return;
            }

            enemy.NumberOfAttacks =
                state.OriginalNumberOfAttacks;
            enemy.AttackForceModifier =
                state.OriginalAttackForceModifier;
            enemy.AttackDuration =
                state.OriginalAttackDuration;
            enemy.SignPostAttackDuration =
                state.OriginalSignPostAttackDuration;
            state.OverridesActive = false;

            Plugin.DebugLog(
                "[3B42.0] Dash profile restored: " +
                $"enemy={enemy.name}, reason={reason}.");
        }

        private static float MoveAngleTowards(
            float fromAngle,
            float toAngle,
            float maximumDegrees)
        {
            var delta = Mathf.DeltaAngle(fromAngle, toAngle);
            var clamped = Mathf.Clamp(
                delta,
                -maximumDegrees,
                maximumDegrees);
            return Mathf.Repeat(fromAngle + clamped, 360f);
        }

        private static void ShowTelegraph(
            EnemySpider enemy,
            MechanicState state,
            float angle)
        {
            HideTelegraph(state);
            if (enemy == null || enemy.transform == null)
            {
                return;
            }

            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                if (!warnedMissingTelegraphShader)
                {
                    warnedMissingTelegraphShader = true;
                    Debug.LogWarning(
                        "[3B42.0] Sprites/Default shader unavailable; " +
                        "dash dust telegraph disabled.");
                }

                return;
            }

            var start = enemy.transform.position;
            var maximumLength =
                state.Kind == SpiderKind.Big
                    ? 5f
                    : state.Kind == SpiderKind.Medium
                        ? 4f
                        : 5f;
            var lengthEstimate = PredictDashDistance(
                enemy,
                enemy.AttackForceModifier,
                enemy.AttackDuration /
                    Mathf.Max(0.01f, enemy.Spine.timeScale));
            if (state.Kind == SpiderKind.Medium &&
                state.AttackStage > 1 &&
                state.LastDashDistance > 0.1f)
            {
                lengthEstimate =
                    state.LastDashDistance *
                    (MediumSecondDashForce / MediumDashForce);
            }

            var minimumLength =
                state.Kind == SpiderKind.Medium &&
                state.AttackStage > 1
                    ? 0.75f
                    : 1.8f;
            var length = Mathf.Clamp(
                lengthEstimate,
                minimumLength,
                maximumLength);
            if (state.Kind == SpiderKind.Medium &&
                state.AttackStage > 1)
            {
                Plugin.DebugLog(
                    "[3B42.2] Medium second telegraph matched: " +
                    $"enemy={enemy.name}, " +
                    $"firstDash={state.LastDashDistance:F2}, " +
                    $"forceRatio=" +
                    $"{MediumSecondDashForce / MediumDashForce:F3}, " +
                    $"telegraph={length:F2}.");
            }
            else
            {
                Plugin.DebugLog(
                    "[3B42.5] Dash telegraph predicted: " +
                    $"enemy={enemy.name}, kind={state.Kind}, " +
                    $"stage={state.AttackStage}, " +
                    $"force={enemy.AttackForceModifier:F2}, " +
                    $"predicted={lengthEstimate:F2}, " +
                    $"final={length:F2}.");
            }
            var end = start + new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)) *
                length;

            var root = new GameObject("3B42.0 Dash Dust Telegraph");
            root.transform.position = Vector3.zero;
            var seed =
                enemy.GetInstanceID() * 397 ^
                state.AttackStage * 31 ^
                Time.frameCount;

            state.TelegraphOuterMaterial =
                new Material(shader)
                {
                    name = "3B42 Dash Dust Outer"
                };
            state.TelegraphInnerMaterial =
                new Material(shader)
                {
                    name = "3B42 Dash Dust Inner"
                };
            state.TelegraphOuter = CreateTelegraphLine(
                root.transform,
                "Dust Edge",
                state.TelegraphOuterMaterial,
                0.62f,
                0.16f,
                start,
                end,
                seed,
                0.14f,
                7);
            state.TelegraphInner = CreateTelegraphLine(
                root.transform,
                "Dust Lock",
                state.TelegraphInnerMaterial,
                0.14f,
                0.045f,
                start,
                end,
                seed ^ 0x5f3759df,
                0.035f,
                8);
            var direction = (end - start).normalized;
            var perpendicular = new Vector3(
                -direction.y,
                direction.x,
                0f);
            var railOffset =
                state.Kind == SpiderKind.Big
                    ? 0.3f
                    : state.Kind == SpiderKind.Medium
                        ? 0.25f
                        : 0.21f;
            state.TelegraphRailLeft = CreateTelegraphLine(
                root.transform,
                "Dust Rail Left",
                state.TelegraphInnerMaterial,
                0.085f,
                0.025f,
                start + perpendicular * railOffset,
                end + perpendicular * (railOffset * 0.35f),
                seed ^ unchecked((int)0x1b873593),
                0.025f,
                8);
            state.TelegraphRailRight = CreateTelegraphLine(
                root.transform,
                "Dust Rail Right",
                state.TelegraphInnerMaterial,
                0.085f,
                0.025f,
                start - perpendicular * railOffset,
                end - perpendicular * (railOffset * 0.35f),
                seed ^ unchecked((int)0xcc9e2d51),
                0.025f,
                8);
            state.TelegraphChevronNear = CreateChevronLine(
                root.transform,
                "Dust Chevron Near",
                state.TelegraphInnerMaterial,
                start,
                end,
                direction,
                perpendicular,
                0.38f,
                9);
            state.TelegraphChevronMiddle = CreateChevronLine(
                root.transform,
                "Dust Chevron Middle",
                state.TelegraphInnerMaterial,
                start,
                end,
                direction,
                perpendicular,
                0.61f,
                9);
            state.TelegraphChevronFar = CreateChevronLine(
                root.transform,
                "Dust Chevron Far",
                state.TelegraphInnerMaterial,
                start,
                end,
                direction,
                perpendicular,
                0.84f,
                9);
            var ringScale =
                state.Kind == SpiderKind.Big
                    ? 1.16f
                    : state.Kind == SpiderKind.Medium
                        ? 1f
                        : 0.86f;
            state.TelegraphStartRing = CreateCircleLine(
                root.transform,
                "Dust Origin",
                state.TelegraphInnerMaterial,
                start,
                0.62f * ringScale,
                0.075f,
                8);
            state.TelegraphEndRing = CreateCircleLine(
                root.transform,
                "Dust Impact",
                state.TelegraphInnerMaterial,
                end,
                0.4f * ringScale,
                0.11f,
                9);
            state.TelegraphRoot = root;
            UpdateTelegraphColor(enemy, state);
        }

        private static float PredictDashDistance(
            EnemySpider enemy,
            float forceModifier,
            float duration)
        {
            if (enemy == null || enemy.rb == null)
            {
                return 1.8f;
            }

            var fixedDelta = Mathf.Max(
                0.001f,
                Time.fixedDeltaTime);
            var steps = Mathf.Max(
                1,
                Mathf.CeilToInt(duration / fixedDelta));
            var speed =
                2500f *
                Mathf.Max(0f, forceModifier) /
                Mathf.Max(0.01f, enemy.rb.mass) *
                fixedDelta;
            var dragRetention = Mathf.Clamp01(
                1f - enemy.rb.drag * fixedDelta);
            var distance = 0f;
            for (var step = 0; step < steps; step++)
            {
                distance += speed * fixedDelta;
                speed *= dragRetention;
            }

            return Mathf.Max(
                0.1f,
                distance * DashDistancePredictionScale);
        }

        private static LineRenderer CreateTelegraphLine(
            Transform parent,
            string name,
            Material material,
            float startWidth,
            float endWidth,
            Vector3 start,
            Vector3 end,
            int seed,
            float jitter,
            int sortingOrder)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = false;
            line.positionCount = 12;
            line.startWidth = startWidth;
            line.endWidth = endWidth;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.sharedMaterial = material;

            if (HasSortingLayer("Ground"))
            {
                line.sortingLayerName = "Ground";
            }

            line.sortingOrder = sortingOrder;
            var direction = (end - start).normalized;
            var perpendicular = new Vector3(
                -direction.y,
                direction.x,
                0f);
            var random = new System.Random(seed);
            var positions = new Vector3[line.positionCount];
            for (var index = 0; index < positions.Length; index++)
            {
                var progress =
                    index / (float)(positions.Length - 1);
                var fade = Mathf.Sin(progress * Mathf.PI);
                var offset =
                    (float)(random.NextDouble() * 2d - 1d) *
                    jitter *
                    fade;
                positions[index] =
                    Vector3.Lerp(start, end, progress) +
                    perpendicular * offset +
                    Vector3.forward * 0.02f;
            }

            line.SetPositions(positions);
            return line;
        }

        private static LineRenderer CreateChevronLine(
            Transform parent,
            string name,
            Material material,
            Vector3 start,
            Vector3 end,
            Vector3 direction,
            Vector3 perpendicular,
            float progress,
            int sortingOrder)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 3;
            line.startWidth = 0.13f;
            line.endWidth = 0.13f;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.sharedMaterial = material;
            if (HasSortingLayer("Ground"))
            {
                line.sortingLayerName = "Ground";
            }

            line.sortingOrder = sortingOrder;
            var center = Vector3.Lerp(start, end, progress);
            var back = center - direction * 0.19f;
            var wing = perpendicular * 0.2f;
            line.SetPositions(
                new[]
                {
                    back + wing + Vector3.forward * 0.025f,
                    center + Vector3.forward * 0.025f,
                    back - wing + Vector3.forward * 0.025f
                });
            return line;
        }

        private static LineRenderer CreateCircleLine(
            Transform parent,
            string name,
            Material material,
            Vector3 center,
            float radius,
            float width,
            int sortingOrder)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            lineObject.transform.position = center + Vector3.forward * 0.026f;
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 32;
            line.startWidth = width;
            line.endWidth = width;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.sharedMaterial = material;
            if (HasSortingLayer("Ground"))
            {
                line.sortingLayerName = "Ground";
            }

            line.sortingOrder = sortingOrder;
            var positions = new Vector3[line.positionCount];
            for (var index = 0; index < positions.Length; index++)
            {
                var angle =
                    index / (float)positions.Length *
                    Mathf.PI * 2f;
                positions[index] = new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius,
                    0f);
            }

            line.SetPositions(positions);
            return line;
        }

        private static void UpdateTelegraphColor(
            EnemySpider enemy,
            MechanicState state)
        {
            if (enemy == null ||
                state.TelegraphOuter == null ||
                state.TelegraphInner == null)
            {
                return;
            }

            var duration = enemy.SignPostAttackDuration /
                Mathf.Max(0.01f, enemy.Spine.timeScale);
            var progress = Mathf.Clamp01(
                (Time.time - state.WindupStartedAt) /
                Mathf.Max(0.01f, duration));
            var pulse =
                0.68f +
                0.32f * Mathf.Abs(Mathf.Sin(Time.time * 9f));
            var strength = Mathf.Lerp(0.5f, 1f, progress);
            SetLineColors(
                state.TelegraphOuter,
                new Color(
                    0.46f,
                    0.075f,
                    0.03f,
                    0.52f * strength * pulse),
                new Color(
                    0.32f,
                    0.045f,
                    0.02f,
                    0.05f));
            SetLineColors(
                state.TelegraphInner,
                new Color(
                    1f,
                    0.63f,
                    0.14f,
                    0.96f * strength),
                new Color(
                    1f,
                    0.28f,
                    0.035f,
                    0.2f));
            SetLineColors(
                state.TelegraphRailLeft,
                new Color(
                    1f,
                    0.34f,
                    0.06f,
                    0.78f * strength * pulse),
                new Color(
                    1f,
                    0.16f,
                    0.025f,
                    0.12f));
            SetLineColors(
                state.TelegraphRailRight,
                new Color(
                    1f,
                    0.34f,
                    0.06f,
                    0.78f * strength * pulse),
                new Color(
                    1f,
                    0.16f,
                    0.025f,
                    0.12f));
            UpdateChevron(
                state.TelegraphChevronNear,
                0f,
                progress);
            UpdateChevron(
                state.TelegraphChevronMiddle,
                0.24f,
                progress);
            UpdateChevron(
                state.TelegraphChevronFar,
                0.48f,
                progress);
            UpdateRing(
                state.TelegraphStartRing,
                Time.time * 7f,
                0.08f,
                new Color(
                    1f,
                    0.38f,
                    0.06f,
                    0.82f * pulse));
            UpdateRing(
                state.TelegraphEndRing,
                Time.time * 9f,
                0.14f,
                new Color(
                    1f,
                    0.62f,
                    0.1f,
                    1f * strength));
        }

        private static void UpdateChevron(
            LineRenderer line,
            float phaseOffset,
            float progress)
        {
            if (line == null)
            {
                return;
            }

            var phase = Mathf.Repeat(
                Time.time * 1.8f + phaseOffset,
                1f);
            var pulse = Mathf.Sin(phase * Mathf.PI);
            var alpha = (0.15f + 0.85f * pulse) *
                Mathf.Lerp(0.55f, 1f, progress);
            SetLineColors(
                line,
                new Color(1f, 0.86f, 0.34f, alpha),
                new Color(1f, 0.28f, 0.035f, alpha * 0.55f));
        }

        private static void UpdateRing(
            LineRenderer ring,
            float phase,
            float pulseAmount,
            Color color)
        {
            if (ring == null)
            {
                return;
            }

            var scale =
                1f + Mathf.Sin(phase) * pulseAmount;
            ring.transform.localScale = new Vector3(
                scale,
                scale,
                1f);
            SetLineColors(ring, color, color);
        }

        private static void SetLineColors(
            LineRenderer line,
            Color start,
            Color end)
        {
            if (line == null)
            {
                return;
            }

            line.startColor = start;
            line.endColor = end;
        }

        private static void HideTelegraph(
            MechanicState state)
        {
            if (state.TelegraphRoot != null)
            {
                UnityEngine.Object.Destroy(
                    state.TelegraphRoot);
            }

            if (state.TelegraphOuterMaterial != null)
            {
                UnityEngine.Object.Destroy(
                    state.TelegraphOuterMaterial);
            }

            if (state.TelegraphInnerMaterial != null)
            {
                UnityEngine.Object.Destroy(
                    state.TelegraphInnerMaterial);
            }

            state.TelegraphRoot = null;
            state.TelegraphOuter = null;
            state.TelegraphInner = null;
            state.TelegraphRailLeft = null;
            state.TelegraphRailRight = null;
            state.TelegraphChevronNear = null;
            state.TelegraphChevronMiddle = null;
            state.TelegraphChevronFar = null;
            state.TelegraphStartRing = null;
            state.TelegraphEndRing = null;
            state.TelegraphOuterMaterial = null;
            state.TelegraphInnerMaterial = null;
        }

        private static bool HasSortingLayer(string layerName)
        {
            foreach (var layer in SortingLayer.layers)
            {
                if (layer.name == layerName)
                {
                    return true;
                }
            }

            return false;
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            "AttackRoutine")]
        private static class AttackRoutinePatch
        {
            private static void Postfix(
                EnemySpider __instance,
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
            "OnDamageTriggerEnter")]
        private static class DamageTriggerPatch
        {
            private static void Prefix(
                EnemySpider __instance,
                Collider2D collider)
            {
                if (!IsEnabled ||
                    collider == null)
                {
                    return;
                }

                var state = GetState(__instance);
                if (!state.DashActive || state.DashHit)
                {
                    return;
                }

                var health = collider.GetComponent<Health>();
                if (health == null ||
                    health.team != Health.Team.PlayerTeam)
                {
                    return;
                }

                state.DashHit = true;
                Plugin.DebugLog(
                    "[3B42.0] Dash contact: " +
                    $"enemy={__instance.name}, " +
                    $"target={health.name}, " +
                    $"stage={state.AttackStage}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            nameof(EnemySpider.Update))]
        private static class UpdatePatch
        {
            private static void Postfix(EnemySpider __instance)
            {
                MaintainPursuit(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySpider),
            "ShouldAttack")]
        private static class ShouldAttackPatch
        {
            private static bool Prefix(
                EnemySpider __instance,
                ref bool __result)
            {
                if (!TryClaimExpandedAttack(__instance))
                {
                    return true;
                }

                __result = true;
                return false;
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
                    ResetState(
                        __instance,
                        "interrupted");
                }
            }
        }
    }
}
