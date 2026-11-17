using HarmonyLib;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class HammerHeavyInstantKillMechanic
    {
        internal const int NearDeathChancePercent = 33;
        internal const float PreservedHealth = 0.01f;

        internal enum NearDeathResult
        {
            NotApplicable,
            AlreadyRolled,
            DamageNotBelowHealth,
            RollFailed,
            PreservedAtPointZeroOne,
            FollowupSuppressed
        }

        private sealed class AttackState
        {
            internal float TimeOfAttack = float.NaN;
            internal readonly HashSet<Health> Targets = new HashSet<Health>();
            internal readonly HashSet<Health> NearDeathTargets =
                new HashSet<Health>();
        }

        private static readonly ConditionalWeakTable<PlayerFarming, AttackState>
            AttackStates =
                new ConditionalWeakTable<PlayerFarming, AttackState>();
        private static readonly AccessTools.FieldRef<EnemySimpleGuardian, bool>
            GuardianIsMiniBoss =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, bool>(
                    "isMiniBoss");

        internal static NearDeathResult ApplyNearDeathOutcome(
            PlayerFarming player,
            PlayerWeapon weapon,
            Health target,
            ref float damage,
            out int roll)
        {
            roll = -1;
            if (player == null ||
                weapon == null ||
                target == null)
            {
                return NearDeathResult.NotApplicable;
            }

            var state = AttackStates.GetOrCreateValue(player);
            if (!Mathf.Approximately(
                    state.TimeOfAttack,
                    weapon.TimeOfAttack))
            {
                state.TimeOfAttack = weapon.TimeOfAttack;
                state.Targets.Clear();
                state.NearDeathTargets.Clear();
            }

            if (state.NearDeathTargets.Contains(target))
            {
                damage = 0f;
                return NearDeathResult.FollowupSuppressed;
            }
            if (!state.Targets.Add(target))
            {
                return NearDeathResult.AlreadyRolled;
            }
            if (target.CurrentHP <= damage)
            {
                return NearDeathResult.DamageNotBelowHealth;
            }

            roll = UnityEngine.Random.Range(0, 100);
            if (!ShouldPreserveAtPointZeroOne(roll))
            {
                return NearDeathResult.RollFailed;
            }

            damage = Mathf.Max(
                0f,
                target.CurrentHP - PreservedHealth);
            state.NearDeathTargets.Add(target);
            return NearDeathResult.PreservedAtPointZeroOne;
        }

        internal static bool IsHammerHeavyDamage(
            Health target,
            GameObject attacker,
            Health.AttackTypes attackType,
            out PlayerFarming player,
            out PlayerWeapon weapon)
        {
            player = null;
            weapon = null;
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                target == null ||
                attacker == null ||
                attackType != Health.AttackTypes.Heavy ||
                target.team != Health.Team.Team2 ||
                target.isPlayer ||
                target.isPlayerAlly ||
                !target.enabled ||
                target.invincible ||
                target.untouchable ||
                target.GodMode == Health.CheatMode.God ||
                target.CurrentHP <= 0f)
            {
                return false;
            }

            player = attacker.GetComponent<PlayerFarming>();
            weapon = player != null ? player.playerWeapon : null;
            if (weapon == null || !weapon.DoingHeavyAttack)
            {
                player = null;
                weapon = null;
                return false;
            }

            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            if (weaponData == null ||
                weaponData.PrimaryEquipmentType != EquipmentType.Hammer)
            {
                player = null;
                weapon = null;
                return false;
            }

            return IsOrdinaryEnemy(target);
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled || PlayerFarming.players == null)
            {
                return;
            }

            foreach (var player in PlayerFarming.players)
            {
                AttackState state;
                if (player != null &&
                    AttackStates.TryGetValue(player, out state))
                {
                    state.TimeOfAttack = float.NaN;
                    state.Targets.Clear();
                    state.NearDeathTargets.Clear();
                }
            }
        }

        internal static bool ShouldPreserveAtPointZeroOne(int roll)
        {
            return roll < NearDeathChancePercent;
        }

        private static bool IsOrdinaryEnemy(Health target)
        {
            var unit = target.GetComponentInParent<UnitObject>();
            if (unit == null || unit.IsBoss)
            {
                return false;
            }

            var guardian = unit.GetComponent<EnemySimpleGuardian>();
            return guardian == null || !GuardianIsMiniBoss(guardian);
        }
    }

    [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
    internal static class HammerHeavyInstantKillPatch
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(
            Health __instance,
            GameObject Attacker,
            Health.AttackTypes AttackType,
            ref float Damage,
            ref Health.AttackFlags AttackFlags,
            out bool __state)
        {
            __state = false;
            PlayerFarming player;
            PlayerWeapon weapon;
            if (!HammerHeavyInstantKillMechanic.IsHammerHeavyDamage(
                    __instance,
                    Attacker,
                    AttackType,
                    out player,
                    out weapon))
            {
                return;
            }

            var currentHP = __instance.CurrentHP;
            int roll;
            var result =
                HammerHeavyInstantKillMechanic.ApplyNearDeathOutcome(
                    player,
                    weapon,
                    __instance,
                    ref Damage,
                    out roll);
            if (result ==
                HammerHeavyInstantKillMechanic.NearDeathResult
                    .NotApplicable)
            {
                return;
            }
            if (result ==
                HammerHeavyInstantKillMechanic.NearDeathResult
                    .AlreadyRolled)
            {
                return;
            }
            if (result ==
                    HammerHeavyInstantKillMechanic.NearDeathResult
                        .PreservedAtPointZeroOne ||
                result ==
                    HammerHeavyInstantKillMechanic.NearDeathResult
                        .FollowupSuppressed)
            {
                AttackFlags |= Health.AttackFlags.NonLethal;
                __state = true;
            }

            Plugin.DebugLog(
                "3BMod hammer-heavy near-death roll: " +
                $"target={__instance.name}, " +
                $"result={result}, roll={roll}/100, " +
                $"currentHP={currentHP:F2}, appliedDamage={Damage:F2}, " +
                $"attackTime={weapon.TimeOfAttack:F3}.");
        }

        [HarmonyPostfix]
        private static void Postfix(
            Health __instance,
            bool __state)
        {
            if (__state &&
                __instance != null &&
                __instance.enabled)
            {
                __instance.HP =
                    HammerHeavyInstantKillMechanic
                        .PreservedHealth;
            }
        }
    }
}
