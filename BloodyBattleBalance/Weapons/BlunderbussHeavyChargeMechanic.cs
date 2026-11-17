using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class BlunderbussHeavyChargeMechanic
    {
        private const float MinimumAimingScale = 1f;
        private const float MaximumAimingScale = 2.5f;
        private const float BaseDamageAimingScale = 2f;
        private const float MinimumDamageMultiplier = 0.5f;
        private const float BaseDamageMultiplier = 1f;
        private const float MaximumDamageMultiplier = 2f;
        private const float KillRefundWindow = 0.5f;

        private sealed class ShotState
        {
            internal bool Active;
            internal bool Refunded;
            internal float StartedAt;
            internal bool PreserveRecharge;
            internal float RechargeBeforeShot;
            internal Health AttackTarget;
        }

        private sealed class SwipeState
        {
            internal bool TargetSelected;
            internal Health SelectedTarget;
        }

        private static readonly AccessTools.FieldRef<PlayerWeapon, float>
            AimingScale =
                AccessTools.FieldRefAccess<PlayerWeapon, float>(
                    "xHeavyAimingScale");

        private static readonly AccessTools.FieldRef<
            Swipe,
            Health.AttackTypes> SwipeAttackType =
                AccessTools.FieldRefAccess<
                    Swipe,
                    Health.AttackTypes>("AttackType");

        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            RechargeProgress =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderRecharge");

        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            RechargeDuration =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderRechargeTimerReload");

        private static readonly ConditionalWeakTable<PlayerWeapon, ShotState>
            ShotStates =
                new ConditionalWeakTable<PlayerWeapon, ShotState>();

        private static readonly ConditionalWeakTable<Swipe, SwipeState>
            SwipeStates =
                new ConditionalWeakTable<Swipe, SwipeState>();

        internal static void ResetAimingScale(PlayerWeapon weapon)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                weapon == null ||
                !IsBlunderbussWeapon(weapon.playerFarming))
            {
                return;
            }

            AimingScale(weapon) = MinimumAimingScale;
        }

        internal static void BeginShot(PlayerWeapon weapon, bool heavy)
        {
            if (weapon == null)
            {
                return;
            }

            var state = ShotStates.GetOrCreateValue(weapon);
            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                state.Active = false;
                return;
            }

            state.Active = heavy;
            state.Refunded = false;
            state.StartedAt = Time.realtimeSinceStartup;
            state.AttackTarget = null;
            state.PreserveRecharge =
                weapon.blunderAmmo != null;
            state.RechargeBeforeShot = state.PreserveRecharge
                ? RechargeProgress(weapon.blunderAmmo)
                : 0f;
        }

        internal static void FinishShot(
            PlayerWeapon weapon,
            bool succeeded)
        {
            if (weapon == null)
            {
                return;
            }

            var state = ShotStates.GetOrCreateValue(weapon);
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                !succeeded)
            {
                state.Active = false;
                return;
            }

            if (!state.PreserveRecharge ||
                weapon.blunderAmmo == null)
            {
                return;
            }

            RechargeProgress(weapon.blunderAmmo) =
                state.RechargeBeforeShot;
            RestoreRechargeVisual(
                weapon.blunderAmmo,
                state.RechargeBeforeShot);
            Plugin.DebugLog(
                "3BMod blunderbuss shot preserved ammo recovery: " +
                $"progress={state.RechargeBeforeShot:F3}s, " +
                $"ammo={weapon.blunderAmmo.blunderAmmo:F0}/" +
                $"{weapon.blunderAmmo.blunderAmmoTotal}.");
        }

        internal static float GetScaledHeavyDamage(PlayerWeapon weapon)
        {
            var nativeDamage = PlayerWeapon.HeavyBlunderbussDamage;
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                weapon == null)
            {
                return nativeDamage;
            }

            var scale = Mathf.Clamp(
                AimingScale(weapon),
                MinimumAimingScale,
                MaximumAimingScale);
            var multiplier = GetDamageMultiplier(scale);
            var chargeTime =
                (scale - MinimumAimingScale) / 2f;
            var scaledDamage = nativeDamage * multiplier;
            Plugin.DebugLog(
                "3BMod blunderbuss-heavy curve sample: " +
                $"scale={scale:F4}, chargeTime={chargeTime:F4}s, " +
                $"multiplier={multiplier * 100f:F2}%, " +
                $"nativeBase={nativeDamage:F3}, " +
                $"scaledBase={scaledDamage:F3}.");
            return scaledDamage;
        }

        internal static void LogCurveCheckpoints()
        {
            LogCurveCheckpoint(0f);
            LogCurveCheckpoint(0.25f);
            LogCurveCheckpoint(0.5f);
            LogCurveCheckpoint(0.625f);
            LogCurveCheckpoint(0.75f);
        }

        private static void LogCurveCheckpoint(float chargeTime)
        {
            var scale = MinimumAimingScale + chargeTime * 2f;
            var multiplier = GetDamageMultiplier(scale);
            Plugin.DebugLog(
                "3BMod blunderbuss-heavy curve checkpoint: " +
                $"time={chargeTime:F3}s, scale={scale:F3}, " +
                $"multiplier={multiplier * 100f:F1}%.");
        }

        private static float GetDamageMultiplier(float scale)
        {
            if (scale <= BaseDamageAimingScale)
            {
                var progress =
                    (scale - MinimumAimingScale) /
                    (BaseDamageAimingScale - MinimumAimingScale);
                return Mathf.Lerp(
                    MinimumDamageMultiplier,
                    BaseDamageMultiplier,
                    progress);
            }

            var upperProgress =
                (scale - BaseDamageAimingScale) /
                (MaximumAimingScale - BaseDamageAimingScale);
            return Mathf.Lerp(
                BaseDamageMultiplier,
                MaximumDamageMultiplier,
                upperProgress);
        }

        internal static bool AllowEnemyHit(
            Swipe swipe,
            Collider2D collider)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                swipe == null ||
                collider == null ||
                !IsHeavyBlunderbussSwipe(swipe))
            {
                return true;
            }

            var current = collider.GetComponent<Health>();
            if (!IsLivingEnemy(current))
            {
                return true;
            }

            var state = SwipeStates.GetOrCreateValue(swipe);
            if (!state.TargetSelected)
            {
                state.SelectedTarget =
                    FindNearestEnemy(swipe) ?? current;
                state.TargetSelected = true;
                var weapon =
                    swipe.Origin.GetComponent<PlayerWeapon>();
                if (weapon != null)
                {
                    ShotStates.GetOrCreateValue(weapon)
                        .AttackTarget = state.SelectedTarget;
                }
                Plugin.DebugLog(
                    "3BMod blunderbuss-heavy locked its first enemy: " +
                    $"target={state.SelectedTarget.name}.");
            }

            return state.SelectedTarget == current;
        }

        internal static void RecordEnemyHit(
            PlayerWeapon weapon,
            Health target,
            Health.AttackTypes attackType)
        {
            if (weapon == null ||
                target == null ||
                attackType != Health.AttackTypes.Heavy ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            var state = ShotStates.GetOrCreateValue(weapon);
            if (!state.Active ||
                state.Refunded ||
                state.AttackTarget != target ||
                Time.realtimeSinceStartup - state.StartedAt >
                    KillRefundWindow)
            {
                return;
            }

            // A heavy shot can only damage this one enemy. Consume the shot
            // record even when it survives so later effects cannot refund it.
            state.Active = false;
            if (target.CurrentHP > 0f || weapon.blunderAmmo == null)
            {
                Plugin.DebugLog(
                    "3BMod blunderbuss-heavy enemy survived: " +
                    $"target={target.name}, hp={target.CurrentHP:F2}, " +
                    $"ammo={weapon.blunderAmmo?.blunderAmmo:F0}.");
                return;
            }

            var ammoBefore = weapon.blunderAmmo.blunderAmmo;
            if (!weapon.blunderAmmo.AddAmmo())
            {
                return;
            }

            state.Refunded = true;
            Plugin.DebugLog(
                "3BMod blunderbuss-heavy kill refunded one ammo: " +
                $"target={target.name}, ammo={ammoBefore:F0}" +
                $"->{weapon.blunderAmmo.blunderAmmo:F0}.");
        }

        private static Health FindNearestEnemy(Swipe swipe)
        {
            if (swipe.Origin == null ||
                swipe.damageCollider == null ||
                Health.team2 == null)
            {
                return null;
            }

            var origin = swipe.Origin.transform.position;
            Health nearest = null;
            var nearestDistance = float.MaxValue;
            foreach (var candidate in Health.team2)
            {
                if (!IsLivingEnemy(candidate) ||
                    !OverlapsDamageCollider(
                        candidate,
                        swipe.damageCollider))
                {
                    continue;
                }

                var distance =
                    (candidate.transform.position - origin).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private static bool OverlapsDamageCollider(
            Health target,
            Collider2D damageCollider)
        {
            var colliders =
                target.GetComponentsInChildren<Collider2D>(true);
            foreach (var targetCollider in colliders)
            {
                if (targetCollider == null ||
                    !targetCollider.enabled ||
                    !targetCollider.gameObject.activeInHierarchy ||
                    Physics2D.GetIgnoreLayerCollision(
                        damageCollider.gameObject.layer,
                        targetCollider.gameObject.layer))
                {
                    continue;
                }

                var distance =
                    Physics2D.Distance(damageCollider, targetCollider);
                if (distance.isValid && distance.isOverlapped)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsHeavyBlunderbussSwipe(Swipe swipe)
        {
            if (SwipeAttackType(swipe) != Health.AttackTypes.Heavy ||
                !swipe.AttackFlags.HasFlag(
                    Health.AttackFlags.Penetration) ||
                swipe.Origin == null)
            {
                return false;
            }

            var weapon = swipe.Origin.GetComponent<PlayerWeapon>();
            return weapon != null && IsBlunderbussHeavyContext(weapon);
        }

        private static bool IsBlunderbussHeavyContext(PlayerWeapon weapon)
        {
            return weapon != null &&
                   weapon.DoingHeavyAttack &&
                   IsBlunderbussWeapon(weapon.playerFarming);
        }

        private static bool IsBlunderbussWeapon(
            PlayerFarming player)
        {
            var weaponInfo = player != null
                ? player.CurrentWeaponInfo
                : null;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return weaponData != null &&
                   weaponData.PrimaryEquipmentType ==
                       EquipmentType.Blunderbuss;
        }

        private static bool IsLivingEnemy(Health target)
        {
            return IsEnemyUnit(target) &&
                   target.enabled &&
                   target.CurrentHP > 0f;
        }

        private static bool IsEnemyUnit(Health target)
        {
            return target != null &&
                   target.team == Health.Team.Team2 &&
                   !target.isPlayer &&
                   !target.isPlayerAlly &&
                   target.GetComponentInParent<UnitObject>() != null &&
                   target.GetComponentInParent<BreakableObject>() == null &&
                   target.GetComponentInParent<BreakableDecorationObject>() ==
                       null &&
                   target.GetComponentInParent<BreakableTile>() == null;
        }

        private static void RestoreRechargeVisual(
            BlunderAmmo ammo,
            float progress)
        {
            if (ammo == null ||
                ammo.radialChargeImage == null ||
                ammo.blunderAmmo >= ammo.blunderAmmoTotal)
            {
                return;
            }

            var duration = RechargeDuration(ammo);
            ammo.radialChargeImage.gameObject.SetActive(true);
            ammo.radialChargeImage.fillAmount = duration > 0f
                ? Mathf.Clamp01(progress / duration)
                : 0f;
        }

        internal static float ResolveHeavyTimeScale(float nativeScale)
        {
            return GameModes.BloodyBattleDifficulty.IsEnabled &&
                   Mathf.Approximately(nativeScale, 0.4f)
                ? 1f
                : nativeScale;
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled || PlayerFarming.players == null)
            {
                return;
            }

            foreach (var player in PlayerFarming.players)
            {
                var weapon = player != null
                    ? player.playerWeapon
                    : null;
                ShotState state;
                if (weapon == null ||
                    !ShotStates.TryGetValue(weapon, out state))
                {
                    continue;
                }

                state.Active = false;
                state.Refunded = true;
                state.AttackTarget = null;
            }
        }

        internal static Type FindHeavyAttackIterator()
        {
            return typeof(PlayerWeapon).GetNestedTypes(
                    BindingFlags.Public |
                    BindingFlags.NonPublic)
                .FirstOrDefault(type =>
                    type.Name.StartsWith(
                        "<DoBlunderHeavyAttack>d__",
                        StringComparison.Ordinal));
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "DoAttackRoutine")]
    internal static class BlunderbussHeavyChargeStartPatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            PlayerWeapon __instance,
            bool ForceHeavyAttack)
        {
            if (ForceHeavyAttack)
            {
                BlunderbussHeavyChargeMechanic.ResetAimingScale(
                    __instance);
            }
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "BlunderBussEnemyCallBack")]
    internal static class BlunderbussHeavyDamagePatch
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var nativeGetter = AccessTools.PropertyGetter(
                typeof(PlayerWeapon),
                nameof(PlayerWeapon.HeavyBlunderbussDamage));
            var scaledGetter = AccessTools.Method(
                typeof(BlunderbussHeavyChargeMechanic),
                nameof(BlunderbussHeavyChargeMechanic
                    .GetScaledHeavyDamage));
            var replaced = false;

            foreach (var instruction in instructions)
            {
                if (!replaced &&
                    instruction.opcode == OpCodes.Call &&
                    Equals(instruction.operand, nativeGetter))
                {
                    var loadWeapon = new CodeInstruction(OpCodes.Ldarg_0);
                    loadWeapon.labels.AddRange(instruction.labels);
                    yield return loadWeapon;
                    yield return new CodeInstruction(
                        OpCodes.Call,
                        scaledGetter);
                    replaced = true;
                    continue;
                }

                yield return instruction;
            }

            if (!replaced)
            {
                Debug.LogWarning(
                    "[3BMod] Blunderbuss heavy-damage transpiler target " +
                    "was not found; native damage remains in effect.");
            }
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "BlunderBussEnemyCallBack")]
    internal static class BlunderbussHeavyKillRefundPatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            PlayerWeapon __instance,
            Health h,
            Health.AttackTypes AttackType)
        {
            BlunderbussHeavyChargeMechanic.RecordEnemyHit(
                __instance,
                h,
                AttackType);
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "DoBlunderbussAttack")]
    internal static class BlunderbussHeavyShotStatePatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            PlayerWeapon __instance,
            bool heavy)
        {
            BlunderbussHeavyChargeMechanic.BeginShot(
                __instance,
                heavy);
        }

        [HarmonyPostfix]
        private static void Postfix(
            PlayerWeapon __instance,
            bool __result)
        {
            BlunderbussHeavyChargeMechanic.FinishShot(
                __instance,
                __result);
        }
    }

    [HarmonyPatch(typeof(Swipe), "OnTriggerEnter2D")]
    internal static class BlunderbussHeavySingleTargetPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            Swipe __instance,
            Collider2D collider)
        {
            return BlunderbussHeavyChargeMechanic.AllowEnemyHit(
                __instance,
                collider);
        }
    }

    [HarmonyPatch]
    internal static class BlunderbussHeavyNoSlowdownPatch
    {
        private static MethodBase TargetMethod()
        {
            var iteratorType =
                BlunderbussHeavyChargeMechanic.FindHeavyAttackIterator();
            return iteratorType != null
                ? AccessTools.Method(iteratorType, "MoveNext")
                : null;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var setTimeScale = AccessTools.Method(
                typeof(GameManager),
                nameof(GameManager.SetTimeScale));
            var list = new List<CodeInstruction>(instructions);
            var replaced = false;

            for (var i = 1; i < list.Count; i++)
            {
                var instruction = list[i];
                var previous = list[i - 1];
                if (instruction.opcode == OpCodes.Call &&
                    Equals(instruction.operand, setTimeScale) &&
                    previous.opcode == OpCodes.Ldc_R4 &&
                    previous.operand is float value &&
                    Mathf.Approximately(value, 0.4f))
                {
                    var resolve = AccessTools.Method(
                        typeof(BlunderbussHeavyChargeMechanic),
                        nameof(
                            BlunderbussHeavyChargeMechanic
                                .ResolveHeavyTimeScale));
                    var loadNativeScale = new CodeInstruction(
                        OpCodes.Ldc_R4,
                        value);
                    loadNativeScale.labels.AddRange(previous.labels);
                    list[i - 1] = loadNativeScale;
                    list.Insert(
                        i,
                        new CodeInstruction(OpCodes.Call, resolve));
                    replaced = true;
                    i++;
                }
            }

            if (!replaced)
            {
                Debug.LogWarning(
                    "[3BMod] Blunderbuss slow-motion transpiler target " +
                    "was not found; native timing remains in effect.");
            }

            return list;
        }
    }
}
