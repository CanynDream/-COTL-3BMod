using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    // Formal 3B40.2 implementation: range gating, coordinated spacing,
    // random Hopper patterns, and telegraphed Spiker counterattacks.
    internal static class EnemyBatChargeDistanceMechanic
    {
        private const int MaximumConcurrentCharges = 2;
        private const float ChargeStartStagger = 0.1f;
        private const float ReservationTimeout = 1f;
        private const float SafeDistanceBuffer = 0.6f;
        private const float ReadyPursuitSpeedMultiplier = 1.45f;
        private const float BigSpikerForceMultiplier = 1.3f;
        private const float HopperFirstDashForceMultiplier = 0.2f;
        private const float MinimumSpikeCounterRange = 2.2f;
        private const float MaximumSpikeCounterRange = 3.2f;
        private const float SpikeCounterRangePadding = 0.6f;
        private const float SpikeCancelRangePadding = 0.7f;
        private const float SpikeWarningDuration = 0.4f;
        private const float SpikeCounterDuration = 0.2f;
        private const float SpikeCounterCooldown = 1.8f;
        private const float SpacingGroupRadius = 9f;
        private const float OrbitAngularSpeed = 22f;

        private sealed class EnemyState
        {
            internal bool Reserved;
            internal float ReservedAt;
            internal bool VariantPrepared;
            internal int OriginalAttackCount;
            internal float OriginalAttackForce;
            internal bool WasAttacking;
            internal bool HopperDoubleDash;
            internal bool SecondDashForceRestored;
            internal bool SpikeWarningActive;
            internal bool SpikeDamageActive;
            internal float SpikeTriggerRange;
            internal float NextSpikeAt;
            internal float SpikeStrikeAt;
            internal float SpikeDamageUntil;
            internal bool ReadySpeedApplied;
        }

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Forest Flying Worm", true },
                { "Enemy Forest Flying Hopper", true },
                { "Enemy Forest Jellyfish Spiker", true },
                { "Enemy Forest Jellyfish Spiker Big", true },
                { "Enemy Forest Jellyfish Spiker Variant", true }
            };

        private static readonly ConditionalWeakTable<EnemyBat, EnemyState>
            States =
                new ConditionalWeakTable<EnemyBat, EnemyState>();
        private static readonly List<EnemyBat> SpacingGroup =
            new List<EnemyBat>(12);

        private static readonly AccessTools.FieldRef<EnemyBat, bool>
            Attacking =
                AccessTools.FieldRefAccess<EnemyBat, bool>("Attacking");
        private static readonly AccessTools.FieldRef<EnemyBat, int>
            CurrentAttackNum =
                AccessTools.FieldRefAccess<EnemyBat, int>(
                    "CurrentAttackNum");
        private static readonly AccessTools.FieldRef<EnemyBat, float>
            AttackCooldown =
                AccessTools.FieldRefAccess<EnemyBat, float>(
                    "AttackCoolDown");
        private static readonly AccessTools.FieldRef<EnemyBat, Vector3>
            TargetPosition =
                AccessTools.FieldRefAccess<EnemyBat, Vector3>(
                    "TargetPosition");
        private static readonly AccessTools.FieldRef<EnemyBat, float>
            Angle =
                AccessTools.FieldRefAccess<EnemyBat, float>("Angle");
        private static readonly AccessTools.FieldRef<PlayerWeapon, int>
            PlayerCombo =
                AccessTools.FieldRefAccess<PlayerWeapon, int>(
                    "CurrentCombo");

        private static readonly FieldInfo ActiveRoutineOwner =
            AccessTools.Field(
                AccessTools.Inner(
                    typeof(EnemyBat),
                    "<ActiveRoutine>d__42"),
                "<>4__this");
        private static readonly FieldInfo AttackRoutineOwner =
            AccessTools.Field(
                AccessTools.Inner(
                    typeof(EnemyBat),
                    "<AttackRoutine>d__50"),
                "<>4__this");

        private static float nextChargeStartAt;

        internal static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B40.2] EnemyBat charge tactics armed: " +
                $"maxConcurrent={MaximumConcurrentCharges}, " +
                $"stagger={ChargeStartStagger:F2}s, " +
                $"spacingGroup={SpacingGroupRadius:F1}, " +
                $"orbitSpeed={OrbitAngularSpeed:F1}deg/s, " +
                $"spikeWarning={SpikeWarningDuration:F2}s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                return;
            }

            nextChargeStartAt = 0f;
            foreach (var enemy in EnemyBat.enemyBats)
            {
                if (enemy != null)
                {
                    Reset(enemy);
                }
            }
        }

        internal static bool TryModifyAttackDecision(
            EnemyBat enemy,
            ref bool result)
        {
            if (!IsEnabled ||
                !IsTarget(enemy))
            {
                return true;
            }

            if (!GameManager.RoomActive)
            {
                result = false;
                return false;
            }

            var target = enemy.GetClosestTarget();
            if (target == null ||
                Vector3.Distance(
                    enemy.transform.position,
                    target.transform.position) >
                Mathf.Max(0f, enemy.attackPlayerDistance))
            {
                result = false;
                return false;
            }

            if (!TryReserveCharge(enemy))
            {
                result = false;
                return false;
            }

            CancelSpikePulse(enemy);
            PrepareVariant(enemy);
            return true;
        }

        internal static void ApplyCooldownOrbit(EnemyBat enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy == null ||
                enemy.state == null ||
                enemy.health == null ||
                enemy.health.CurrentHP <= 0f ||
                !enemy.ChasingPlayer ||
                Attacking(enemy))
            {
                return;
            }

            var target = enemy.GetClosestTarget();
            if (target == null)
            {
                return;
            }

            var state = States.GetOrCreateValue(enemy);

            var targetPosition = target.transform.position;
            var cooldown = AttackCooldown(enemy);
            if (cooldown <= 0f)
            {
                enemy.maxSpeed =
                    enemy.ChaseSpeed * ReadyPursuitSpeedMultiplier;
                state.ReadySpeedApplied = true;
                TargetPosition(enemy) = targetPosition;
                enemy.state.LookAngle = Utils.GetAngle(
                    enemy.transform.position,
                    targetPosition);
                return;
            }

            if (state.ReadySpeedApplied)
            {
                enemy.maxSpeed = enemy.ChaseSpeed;
                state.ReadySpeedApplied = false;
            }
            MaintainSpikeCounter(enemy, target);

            var orbitAngle = GetSpacingAngle(enemy, target);
            var radians = orbitAngle * Mathf.Deg2Rad;
            var safeDistance =
                Mathf.Max(0f, enemy.attackPlayerDistance) +
                SafeDistanceBuffer;
            var orbitPosition =
                targetPosition +
                new Vector3(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians)) *
                safeDistance;
            var facing = Utils.GetAngle(
                enemy.transform.position,
                orbitPosition);

            TargetPosition(enemy) = orbitPosition;
            Angle(enemy) = facing;
            enemy.state.LookAngle = facing;
            enemy.state.facingAngle = facing;
        }

        internal static void UpdateAttackRoutine(EnemyBat enemy)
        {
            if (!IsEnabled || !IsTarget(enemy) || enemy == null)
            {
                return;
            }

            var state = States.GetOrCreateValue(enemy);
            if (Attacking(enemy))
            {
                state.WasAttacking = true;
                state.Reserved = false;
                RestoreHopperSecondDashForce(enemy, state);
                ApplyThreeBeatSpiker(enemy);
                return;
            }

            if (state.WasAttacking)
            {
                state.WasAttacking = false;
                RestoreVariant(enemy, "attack routine completed");
                ScaleCooldown(enemy);
            }
        }

        internal static void Reset(EnemyBat enemy)
        {
            if (enemy == null)
            {
                return;
            }

            CancelSpikePulse(enemy);
            RestoreVariant(enemy, "state reset");
            EnemyState state;
            if (States.TryGetValue(enemy, out state))
            {
                if (state.ReadySpeedApplied)
                {
                    enemy.maxSpeed = enemy.ChaseSpeed;
                }
                state.Reserved = false;
                state.ReservedAt = 0f;
                state.WasAttacking = false;
                state.SecondDashForceRestored = false;
                state.ReadySpeedApplied = false;
            }
        }

        private static bool TryReserveCharge(EnemyBat enemy)
        {
            var now = Time.time;
            if (now < nextChargeStartAt)
            {
                return false;
            }

            var active = 0;
            foreach (var candidate in EnemyBat.enemyBats)
            {
                if (candidate == null || !IsTarget(candidate))
                {
                    continue;
                }

                var candidateState = States.GetOrCreateValue(candidate);
                if (candidateState.Reserved &&
                    (Attacking(candidate) ||
                     candidate.health == null ||
                     candidate.health.CurrentHP <= 0f ||
                     now - candidateState.ReservedAt >
                     ReservationTimeout))
                {
                    candidateState.Reserved = false;
                }

                if (Attacking(candidate) || candidateState.Reserved)
                {
                    active++;
                }
            }

            if (active >= MaximumConcurrentCharges)
            {
                return false;
            }

            var state = States.GetOrCreateValue(enemy);
            state.Reserved = true;
            state.ReservedAt = now;
            nextChargeStartAt = now + ChargeStartStagger;
            Plugin.DebugLog(
                "[3B40.2] EnemyBat charge start reserved: " +
                $"enemy={enemy.name}, active={active + 1}/" +
                $"{MaximumConcurrentCharges}.");
            return true;
        }

        private static void PrepareVariant(EnemyBat enemy)
        {
            var normalizedName = NormalizeTargetName(enemy.name);
            var state = States.GetOrCreateValue(enemy);
            if (state.VariantPrepared)
            {
                return;
            }

            if (normalizedName == "Enemy Forest Flying Hopper")
            {
                state.OriginalAttackCount = enemy.NumAttacks;
                state.OriginalAttackForce = enemy.AttackForce;
                state.HopperDoubleDash =
                    UnityEngine.Random.value < 0.5f;
                if (state.HopperDoubleDash)
                {
                    enemy.NumAttacks = Mathf.Max(2, enemy.NumAttacks);
                    enemy.AttackForce *=
                        HopperFirstDashForceMultiplier;
                }
                else
                {
                    enemy.NumAttacks = 1;
                }
                state.VariantPrepared = true;
                state.SecondDashForceRestored = false;
                Plugin.DebugLog(
                    "[3B40.2] Flying Hopper pattern selected: " +
                    $"enemy={enemy.name}, " +
                    $"pattern={(state.HopperDoubleDash ? "double" : "single")}, " +
                    $"attacks={enemy.NumAttacks}, " +
                    $"firstForce={enemy.AttackForce:F1}.");
                return;
            }

            if (normalizedName == "Enemy Forest Jellyfish Spiker Big")
            {
                state.OriginalAttackForce = enemy.AttackForce;
                enemy.AttackForce *= BigSpikerForceMultiplier;
                state.VariantPrepared = true;
                Plugin.DebugLog(
                    "[3B40.2] Big Spiker heavy charge prepared: " +
                    $"enemy={enemy.name}, force={enemy.AttackForce:F1}.");
                return;
            }

            if (normalizedName ==
                "Enemy Forest Jellyfish Spiker Variant")
            {
                state.OriginalAttackCount = enemy.NumAttacks;
                enemy.NumAttacks = Mathf.Max(3, enemy.NumAttacks);
                state.VariantPrepared = true;
                Plugin.DebugLog(
                    "[3B40.2] Spiker Variant prepared three-charge pattern: " +
                    $"enemy={enemy.name}, attacks={enemy.NumAttacks}.");
            }
        }

        private static void RestoreHopperSecondDashForce(
            EnemyBat enemy,
            EnemyState state)
        {
            if (state.SecondDashForceRestored ||
                !state.HopperDoubleDash ||
                NormalizeTargetName(enemy.name) !=
                    "Enemy Forest Flying Hopper" ||
                CurrentAttackNum(enemy) < 1)
            {
                return;
            }

            enemy.AttackForce = state.OriginalAttackForce;
            state.SecondDashForceRestored = true;
            Plugin.DebugLog(
                "[3B40.2] Flying Hopper second dash restored force: " +
                $"enemy={enemy.name}, force={enemy.AttackForce:F1}.");
        }

        private static void ApplyThreeBeatSpiker(EnemyBat enemy)
        {
            if (NormalizeTargetName(enemy.name) !=
                    "Enemy Forest Jellyfish Spiker Variant" ||
                enemy.NumAttacks < 3)
            {
                return;
            }

            // The native iterator re-enters AttackRoutine for each remaining
            // strike; keep tracking the player through each warning beat.
            var target = enemy.GetClosestTarget();
            if (target != null &&
                enemy.damageColliderEvents != null &&
                !enemy.damageColliderEvents.gameObject.activeSelf)
            {
                enemy.state.LookAngle = Utils.GetAngle(
                    enemy.transform.position,
                    target.transform.position);
            }
        }

        private static void MaintainSpikeCounter(
            EnemyBat enemy,
            Health target)
        {
            if (NormalizeTargetName(enemy.name) !=
                    "Enemy Forest Jellyfish Spiker" ||
                enemy.damageColliderEvents == null)
            {
                return;
            }

            var state = States.GetOrCreateValue(enemy);
            var now = Time.time;
            var distance = Vector3.Distance(
                enemy.transform.position,
                target.transform.position);
            if (state.SpikeWarningActive)
            {
                if (distance >
                    state.SpikeTriggerRange +
                    SpikeCancelRangePadding)
                {
                    CancelSpikePulse(enemy);
                    return;
                }

                enemy.damageColliderEvents.SetActive(false);
                if (now >= state.SpikeStrikeAt)
                {
                    state.SpikeWarningActive = false;
                    state.SpikeDamageActive = true;
                    state.SpikeDamageUntil =
                        now + SpikeCounterDuration;
                    PlaySpikeAnimation(enemy);
                    enemy.damageColliderEvents.SetActive(true);
                    Plugin.DebugLog(
                        "[3B40.2] Spiker counter damage window: " +
                        $"enemy={enemy.name}, distance={distance:F2}.");
                }
                return;
            }

            if (state.SpikeDamageActive)
            {
                if (now < state.SpikeDamageUntil)
                {
                    enemy.damageColliderEvents.SetActive(true);
                    return;
                }

                CancelSpikePulse(enemy);
                return;
            }

            var triggerRange = GetSpikeCounterRange(target);
            if (distance > triggerRange ||
                now < state.NextSpikeAt)
            {
                return;
            }

            state.SpikeWarningActive = true;
            state.SpikeTriggerRange = triggerRange;
            state.SpikeStrikeAt = now + SpikeWarningDuration;
            state.NextSpikeAt =
                state.SpikeStrikeAt + SpikeCounterCooldown;
            enemy.damageColliderEvents.SetActive(false);
            PlaySpikeWarningAnimation(enemy);
            if (enemy.warningIcon != null)
            {
                enemy.warningIcon.AnimationState.SetAnimation(
                    0,
                    "warn-start",
                    false);
                enemy.warningIcon.AnimationState.AddAnimation(
                    0,
                    "warn-stop",
                    false,
                    SpikeWarningDuration + SpikeCounterDuration);
            }

            Plugin.DebugLog(
                "[3B40.2] Spiker close-range counter warning: " +
                $"enemy={enemy.name}, distance={distance:F2}, " +
                $"triggerRange={triggerRange:F2}, " +
                $"warning={SpikeWarningDuration:F2}s.");
        }

        private static float GetSpikeCounterRange(Health target)
        {
            var player = target != null
                ? target.GetComponentInParent<PlayerFarming>()
                : null;
            var weapon = player != null
                ? player.playerWeapon
                : null;
            var weaponInfo = player != null
                ? player.CurrentWeaponInfo
                : null;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            if (weapon == null ||
                weaponData == null ||
                weaponData.Combos == null ||
                weaponData.Combos.Count == 0)
            {
                return MinimumSpikeCounterRange;
            }

            var comboIndex = Mathf.Clamp(
                PlayerCombo(weapon),
                0,
                weaponData.Combos.Count - 1);
            var attackRange =
                weaponData.Combos[comboIndex].RangeRadius *
                weaponInfo.RangeMultiplier +
                SpikeCounterRangePadding;
            return Mathf.Clamp(
                attackRange,
                MinimumSpikeCounterRange,
                MaximumSpikeCounterRange);
        }

        private static float GetSpacingAngle(
            EnemyBat enemy,
            Health target)
        {
            SpacingGroup.Clear();
            foreach (var candidate in EnemyBat.enemyBats)
            {
                if (candidate == null ||
                    !IsTarget(candidate) ||
                    candidate.health == null ||
                    candidate.health.CurrentHP <= 0f ||
                    !candidate.ChasingPlayer)
                {
                    continue;
                }

                if (candidate.GetClosestTarget() != target)
                {
                    continue;
                }

                if (target != null &&
                    Vector3.Distance(
                        enemy.transform.position,
                        candidate.transform.position) >
                    SpacingGroupRadius)
                {
                    continue;
                }

                SpacingGroup.Add(candidate);
            }

            SpacingGroup.Sort(
                (left, right) =>
                    left.GetInstanceID().CompareTo(
                        right.GetInstanceID()));
            var index = Mathf.Max(0, SpacingGroup.IndexOf(enemy));
            var slotAngle = SpacingGroup.Count > 0
                ? 360f * index / SpacingGroup.Count
                : 0f;
            return slotAngle + Time.time * OrbitAngularSpeed;
        }

        private static void PlaySpikeWarningAnimation(EnemyBat enemy)
        {
            if (enemy.Spine == null ||
                enemy.Spine.AnimationState == null ||
                string.IsNullOrEmpty(enemy.SignPostAttackAnimation))
            {
                return;
            }

            var track = enemy.Spine.AnimationState.SetAnimation(
                0,
                enemy.SignPostAttackAnimation,
                false);
            if (track != null &&
                track.Animation != null &&
                track.Animation.Duration > 0f)
            {
                track.TimeScale =
                    track.Animation.Duration / SpikeWarningDuration;
            }
        }

        private static void PlaySpikeAnimation(EnemyBat enemy)
        {
            if (enemy.Spine == null ||
                enemy.Spine.AnimationState == null ||
                string.IsNullOrEmpty(enemy.AttackAnimation))
            {
                return;
            }

            var track = enemy.Spine.AnimationState.SetAnimation(
                0,
                enemy.AttackAnimation,
                false);
            if (track != null &&
                track.Animation != null &&
                track.Animation.Duration > 0f)
            {
                track.TimeScale =
                    track.Animation.Duration / SpikeCounterDuration;
            }

            if (!string.IsNullOrEmpty(enemy.IdleAnimation))
            {
                enemy.Spine.AnimationState.AddAnimation(
                    0,
                    enemy.IdleAnimation,
                    true,
                    0f);
            }
        }

        private static void PlayIdleAnimation(EnemyBat enemy)
        {
            if (enemy.Spine == null ||
                enemy.Spine.AnimationState == null ||
                string.IsNullOrEmpty(enemy.IdleAnimation))
            {
                return;
            }

            enemy.Spine.AnimationState.SetAnimation(
                0,
                enemy.IdleAnimation,
                true);
        }

        private static void CancelSpikePulse(EnemyBat enemy)
        {
            if (enemy == null ||
                !States.TryGetValue(enemy, out var state) ||
                (!state.SpikeWarningActive &&
                 !state.SpikeDamageActive))
            {
                return;
            }

            state.SpikeWarningActive = false;
            state.SpikeDamageActive = false;
            state.SpikeStrikeAt = 0f;
            state.SpikeDamageUntil = 0f;
            if (enemy.damageColliderEvents != null)
            {
                enemy.damageColliderEvents.SetActive(false);
            }
            PlayIdleAnimation(enemy);
        }

        private static void ScaleCooldown(EnemyBat enemy)
        {
            var multiplier = GetCooldownMultiplier(enemy);
            var cooldown = AttackCooldown(enemy);
            if (multiplier < 1f && cooldown > 0f)
            {
                AttackCooldown(enemy) = cooldown * multiplier;
            }
        }

        private static float GetCooldownMultiplier(EnemyBat enemy)
        {
            switch (NormalizeTargetName(enemy.name))
            {
                case "Enemy Forest Flying Worm":
                    return 0.65f;
                case "Enemy Forest Flying Hopper":
                    return 0.7f;
                case "Enemy Forest Jellyfish Spiker":
                    return 0.8f;
                case "Enemy Forest Jellyfish Spiker Big":
                    return 0.75f;
                case "Enemy Forest Jellyfish Spiker Variant":
                    return 0.7f;
                default:
                    return 1f;
            }
        }

        private static void RestoreVariant(
            EnemyBat enemy,
            string reason)
        {
            EnemyState state;
            if (enemy == null ||
                !States.TryGetValue(enemy, out state) ||
                !state.VariantPrepared)
            {
                return;
            }

            var normalizedName = NormalizeTargetName(enemy.name);
            if (normalizedName == "Enemy Forest Flying Hopper")
            {
                enemy.AttackForce = state.OriginalAttackForce;
                enemy.NumAttacks = state.OriginalAttackCount;
            }
            else if (normalizedName ==
                     "Enemy Forest Jellyfish Spiker Variant")
            {
                enemy.NumAttacks = state.OriginalAttackCount;
            }
            else if (normalizedName ==
                     "Enemy Forest Jellyfish Spiker Big")
            {
                enemy.AttackForce = state.OriginalAttackForce;
            }

            state.VariantPrepared = false;
            state.Reserved = false;
            Plugin.DebugLog(
                "[3B40.2] EnemyBat variant restored: " +
                $"enemy={enemy.name}, reason={reason}.");
        }

        private static bool IsTarget(EnemyBat enemy)
        {
            return enemy != null &&
                   TargetNames.ContainsKey(
                       NormalizeTargetName(enemy.gameObject.name));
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

        [HarmonyPatch(typeof(EnemyBat), "ShouldAttack")]
        internal static class ChargeCoordinationPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(
                EnemyBat __instance,
                ref bool __result)
            {
                return TryModifyAttackDecision(
                    __instance,
                    ref __result);
            }
        }

        [HarmonyPatch]
        internal static class ActiveRoutineOrbitPatch
        {
            private static MethodBase TargetMethod()
            {
                var iteratorType = AccessTools.Inner(
                    typeof(EnemyBat),
                    "<ActiveRoutine>d__42");
                return iteratorType != null
                    ? AccessTools.Method(iteratorType, "MoveNext")
                    : null;
            }

            [HarmonyPostfix]
            [HarmonyPriority(Priority.Low)]
            private static void Postfix(object __instance)
            {
                if (ActiveRoutineOwner == null || __instance == null)
                {
                    return;
                }

                ApplyCooldownOrbit(
                    ActiveRoutineOwner.GetValue(__instance) as EnemyBat);
            }
        }

        [HarmonyPatch]
        internal static class AttackRoutineVariantPatch
        {
            private static MethodBase TargetMethod()
            {
                var iteratorType = AccessTools.Inner(
                    typeof(EnemyBat),
                    "<AttackRoutine>d__50");
                return iteratorType != null
                    ? AccessTools.Method(iteratorType, "MoveNext")
                    : null;
            }

            [HarmonyPostfix]
            private static void Postfix(object __instance)
            {
                if (AttackRoutineOwner == null || __instance == null)
                {
                    return;
                }

                UpdateAttackRoutine(
                    AttackRoutineOwner.GetValue(__instance) as EnemyBat);
            }
        }

        [HarmonyPatch(typeof(EnemyBat), nameof(EnemyBat.OnHit))]
        internal static class RestoreOnHitPatch
        {
            [HarmonyPrefix]
            private static void Prefix(EnemyBat __instance)
            {
                Reset(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyBat), nameof(EnemyBat.OnEnable))]
        internal static class ResetOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(EnemyBat __instance)
            {
                Reset(__instance);
                ScaleCooldown(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyBat), nameof(EnemyBat.OnDisable))]
        internal static class ResetOnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(EnemyBat __instance)
            {
                Reset(__instance);
            }
        }
    }
}
