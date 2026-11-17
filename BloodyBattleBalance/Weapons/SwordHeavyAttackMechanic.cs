using HarmonyLib;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class SwordHeavyAttackMechanic
    {
        private sealed class ChargeState
        {
            internal bool BlockedEnemyMelee;
            internal bool CriticalVisualActive;
            internal bool ActivatedCriticalVisual;
            internal bool CriticalSoundPlayed;
            internal float CriticalVisualUntil;
        }

        private const float CriticalVisualMinimumDuration = 0.5f;
        private const float NativeCriticalDamageMultiplier = 3f;
        private const float NativeCriticalDamageApplications = 2f;
        private const float SpecialCriticalTotalMultiplier = 2f;
        private static readonly ConditionalWeakTable<PlayerWeapon, ChargeState>
            ChargeStates =
                new ConditionalWeakTable<PlayerWeapon, ChargeState>();
        private static readonly AccessTools.FieldRef<Swipe, Health.AttackTypes>
            SwipeAttackType =
                AccessTools.FieldRefAccess<Swipe, Health.AttackTypes>(
                    "AttackType");
        private static readonly AccessTools.FieldRef<Swipe, float>
            SwipeCritChance =
                AccessTools.FieldRefAccess<Swipe, float>("CritChance");
        private static readonly AccessTools.FieldRef<CriticalTimer, CanvasGroup>
            CriticalCanvasGroup =
                AccessTools.FieldRefAccess<CriticalTimer, CanvasGroup>(
                    "canvasGroup");
        private static readonly FieldInfo ChargingIconField =
            AccessTools.Field(typeof(CriticalTimer), "chargingIcon");

        internal static void BeginSwordHeavyCharge(PlayerWeapon weapon)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                !IsSword(weapon != null ? weapon.playerFarming : null))
            {
                return;
            }

            var state = ChargeStates.GetOrCreateValue(weapon);
            ClearCriticalVisual(weapon, state);
            state.BlockedEnemyMelee = false;
            state.CriticalSoundPlayed = false;
            Plugin.DebugLog("3BMod sword-heavy charge armed: blockedMelee=false.");
        }

        internal static bool IsChargingSwordHeavy(PlayerWeapon weapon)
        {
            return GameModes.BloodyBattleDifficulty.IsEnabled &&
                   weapon != null &&
                   weapon.DoingHeavyAttack &&
                   IsSword(weapon.playerFarming);
        }

        internal static bool IsEnemyMelee(
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (attacker == null ||
                attackType == Health.AttackTypes.Projectile ||
                attackType == Health.AttackTypes.Bullet ||
                attackType == Health.AttackTypes.Poison ||
                attackType == Health.AttackTypes.Ice ||
                attackType == Health.AttackTypes.Charm ||
                attackType == Health.AttackTypes.Electrified ||
                attackType == Health.AttackTypes.Burn)
            {
                return false;
            }

            return attacker.GetComponentInParent<UnitObject>() != null;
        }

        internal static bool IsSword(PlayerFarming player)
        {
            if (player == null || player.currentWeapon == EquipmentType.None)
            {
                return false;
            }

            var weaponData = EquipmentManager.GetWeaponData(player.currentWeapon);
            return weaponData != null &&
                   weaponData.PrimaryEquipmentType == EquipmentType.Sword;
        }

        internal static bool IsSwordHeavySwipe(Swipe swipe)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                swipe == null ||
                swipe.Origin == null ||
                SwipeAttackType(swipe) != Health.AttackTypes.Heavy)
            {
                return false;
            }

            var player = swipe.Origin.GetComponent<PlayerFarming>();
            return IsSword(player);
        }

        internal static float ApplySpecialCritical(Swipe swipe)
        {
            var normalHeavyDamage = swipe.Damage;
            swipe.Damage =
                normalHeavyDamage *
                (SpecialCriticalTotalMultiplier /
                 (NativeCriticalDamageMultiplier *
                  NativeCriticalDamageApplications));
            SwipeCritChance(swipe) = 1f;
            return normalHeavyDamage;
        }

        internal static void RecordBlockedEnemyMelee(PlayerWeapon weapon)
        {
            if (weapon == null)
            {
                return;
            }

            var state = ChargeStates.GetOrCreateValue(weapon);
            state.BlockedEnemyMelee = true;
            ShowCriticalVisual(weapon, state);
        }

        internal static bool TryConsumeBlockedEnemyMelee(PlayerWeapon weapon)
        {
            ChargeState state;
            if (weapon == null ||
                !ChargeStates.TryGetValue(weapon, out state) ||
                !state.BlockedEnemyMelee)
            {
                return false;
            }

            state.BlockedEnemyMelee = false;
            return true;
        }

        internal static void MaintainCriticalVisual(PlayerWeapon weapon)
        {
            ChargeState state;
            if (weapon == null ||
                !ChargeStates.TryGetValue(weapon, out state) ||
                !state.CriticalVisualActive)
            {
                return;
            }

            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                ClearCriticalVisual(weapon, state);
                state.BlockedEnemyMelee = false;
                return;
            }

            if (!IsChargingSwordHeavy(weapon) &&
                Time.unscaledTime >= state.CriticalVisualUntil)
            {
                ClearCriticalVisual(weapon, state);
                return;
            }

            var criticalTimer = weapon.CriticalTimer;
            if (criticalTimer != null)
            {
                RefreshCriticalStar(criticalTimer, state);
            }
        }

        private static void ShowCriticalVisual(
            PlayerWeapon weapon,
            ChargeState state)
        {
            var criticalTimer = weapon.CriticalTimer;
            if (criticalTimer == null)
            {
                return;
            }

            state.CriticalVisualActive = true;
            state.ActivatedCriticalVisual =
                !criticalTimer.gameObject.activeSelf;
            criticalTimer.gameObject.SetActive(true);
            state.CriticalVisualUntil =
                Time.unscaledTime + CriticalVisualMinimumDuration;
            RefreshCriticalStar(criticalTimer, state);
            if (!state.CriticalSoundPlayed)
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/weapon/crit_ready",
                    criticalTimer.gameObject);
                state.CriticalSoundPlayed = true;
            }

            Plugin.DebugLog(
                "3BMod sword-heavy critical star displayed: " +
                $"activatedByMechanic={state.ActivatedCriticalVisual}, " +
                $"soundPlayed={state.CriticalSoundPlayed}.");
        }

        private static void ClearCriticalVisual(
            PlayerWeapon weapon,
            ChargeState state)
        {
            if (!state.CriticalVisualActive)
            {
                return;
            }

            var criticalTimer = weapon.CriticalTimer;
            if (state.ActivatedCriticalVisual && criticalTimer != null)
            {
                criticalTimer.gameObject.SetActive(false);
            }

            state.CriticalVisualActive = false;
            state.ActivatedCriticalVisual = false;
        }

        private static void RefreshCriticalStar(
            CriticalTimer criticalTimer,
            ChargeState state)
        {
            if (!state.CriticalVisualActive)
            {
                return;
            }

            var canvasGroup = CriticalCanvasGroup(criticalTimer);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }

            var chargingIcon =
                ChargingIconField != null
                    ? ChargingIconField.GetValue(criticalTimer) as Behaviour
                    : null;
            if (chargingIcon != null)
            {
                // Mark the icon enabled before calling the native updater so its
                // crit_ready sound is not replayed during visual maintenance.
                chargingIcon.enabled = true;
            }

            criticalTimer.UpdateCharging(1f);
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
                ChargeState state;
                if (weapon == null ||
                    !ChargeStates.TryGetValue(weapon, out state))
                {
                    continue;
                }

                ClearCriticalVisual(weapon, state);
                state.BlockedEnemyMelee = false;
                state.CriticalSoundPlayed = false;
            }
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "DoAttackRoutine")]
    internal static class SwordHeavyChargeResetPatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            PlayerWeapon __instance,
            bool ForceHeavyAttack,
            bool followingHeavyAttack)
        {
            if (ForceHeavyAttack && !followingHeavyAttack)
            {
                SwordHeavyAttackMechanic.BeginSwordHeavyCharge(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "Update")]
    internal static class SwordHeavyCriticalVisualPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PlayerWeapon __instance)
        {
            SwordHeavyAttackMechanic.MaintainCriticalVisual(__instance);
        }
    }

    [HarmonyPatch(typeof(HealthPlayer), nameof(HealthPlayer.DealDamage))]
    internal static class SwordHeavyChargeImmunityPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            HealthPlayer __instance,
            GameObject Attacker,
            Health.AttackTypes AttackType,
            ref bool __result)
        {
            var player = __instance.playerFarming;
            var weapon = player != null ? player.playerWeapon : null;
            if (!SwordHeavyAttackMechanic.IsChargingSwordHeavy(weapon) ||
                !SwordHeavyAttackMechanic.IsEnemyMelee(Attacker, AttackType))
            {
                return true;
            }

            __result = false;
            SwordHeavyAttackMechanic.RecordBlockedEnemyMelee(weapon);
            Plugin.DebugLog(
                $"3BMod sword-heavy charge blocked enemy melee: " +
                $"attacker={Attacker.name}, attackType={AttackType}, " +
                "criticalArmed=true.");
            return false;
        }
    }

    [HarmonyPatch(typeof(Swipe), nameof(Swipe.Init))]
    internal static class SwordHeavyCriticalPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Swipe __instance)
        {
            if (!SwordHeavyAttackMechanic.IsSwordHeavySwipe(__instance))
            {
                return;
            }

            var player = __instance.Origin.GetComponent<PlayerFarming>();
            var weapon = player != null ? player.playerWeapon : null;
            if (!SwordHeavyAttackMechanic.TryConsumeBlockedEnemyMelee(weapon))
            {
                Plugin.DebugLog(
                    "3BMod sword heavy swipe not forced: no blocked enemy " +
                    "melee during this charge.");
                return;
            }

            var normalHeavyDamage =
                SwordHeavyAttackMechanic.ApplySpecialCritical(__instance);
            Plugin.DebugLog(
                "3BMod sword heavy swipe forced to special critical after " +
                $"immune melee hit: normalHeavyDamage={normalHeavyDamage:F2}, " +
                $"swipeDamage={__instance.Damage:F2}, expectedTotalDamage=" +
                $"{normalHeavyDamage * 2f:F2}.");
        }
    }
}
