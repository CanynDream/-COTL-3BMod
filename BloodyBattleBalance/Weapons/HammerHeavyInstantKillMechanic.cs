using HarmonyLib;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class HammerHeavyInstantKillMechanic
    {
        internal const int InstantKillChancePercent = 33;

        private sealed class AttackState
        {
            internal float TimeOfAttack = float.NaN;
            internal readonly HashSet<Health> Targets = new HashSet<Health>();
        }

        private static readonly ConditionalWeakTable<PlayerFarming, AttackState>
            AttackStates =
                new ConditionalWeakTable<PlayerFarming, AttackState>();
        private static readonly AccessTools.FieldRef<EnemySimpleGuardian, bool>
            GuardianIsMiniBoss =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, bool>(
                    "isMiniBoss");

        internal static bool TryBeginTargetRoll(
            PlayerFarming player,
            PlayerWeapon weapon,
            Health target)
        {
            if (player == null || weapon == null || target == null)
            {
                return false;
            }

            var state = AttackStates.GetOrCreateValue(player);
            if (!Mathf.Approximately(
                    state.TimeOfAttack,
                    weapon.TimeOfAttack))
            {
                state.TimeOfAttack = weapon.TimeOfAttack;
                state.Targets.Clear();
            }

            return state.Targets.Add(target);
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
            if (target == null ||
                attacker == null ||
                attackType != Health.AttackTypes.Heavy ||
                target.team != Health.Team.Team2 ||
                target.isPlayer ||
                target.isPlayerAlly ||
                !target.enabled ||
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

        internal static bool ShouldInstantKill(int roll)
        {
            return roll < InstantKillChancePercent;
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
        private static void Prefix(
            Health __instance,
            GameObject Attacker,
            Health.AttackTypes AttackType,
            ref float Damage)
        {
            PlayerFarming player;
            PlayerWeapon weapon;
            if (!HammerHeavyInstantKillMechanic.IsHammerHeavyDamage(
                    __instance,
                    Attacker,
                    AttackType,
                    out player,
                    out weapon) ||
                !HammerHeavyInstantKillMechanic.TryBeginTargetRoll(
                    player,
                    weapon,
                    __instance))
            {
                return;
            }

            var roll = UnityEngine.Random.Range(0, 100);
            var instantKill =
                HammerHeavyInstantKillMechanic.ShouldInstantKill(roll);
            if (instantKill)
            {
                Damage = Mathf.Max(Damage, __instance.CurrentHP);
            }

            Debug.Log(
                "3BMod hammer-heavy instant-kill roll: " +
                $"target={__instance.name}, roll={roll}/100, " +
                $"result={(instantKill ? "instant-kill" : "normal-damage")}, " +
                $"currentHP={__instance.CurrentHP:F2}, appliedDamage={Damage:F2}, " +
                $"attackTime={weapon.TimeOfAttack:F3}.");
        }
    }
}
