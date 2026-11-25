using HarmonyLib;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class ChainHeavyEnemyHitTracker
    {
        private sealed class HitState
        {
            internal bool HitEnemy;
        }

        private static readonly ConditionalWeakTable<PlayerFarming, HitState>
            HitStates =
                new ConditionalWeakTable<PlayerFarming, HitState>();

        internal static void ResetForHeavyAttack(PlayerWeapon weapon)
        {
            var player = weapon != null ? weapon.playerFarming : null;
            if (player == null || !IsChainWeapon(player))
            {
                return;
            }

            var state = HitStates.GetOrCreateValue(player);
            state.HitEnemy = false;
            Plugin.DebugLog(
                "3BMod chain-heavy enemy-hit gate reset.");
        }

        internal static bool HasHitEnemy(PlayerFarming player)
        {
            HitState state;
            return GameModes.BloodyBattleDifficulty.IsEnabled &&
                   player != null &&
                   HitStates.TryGetValue(player, out state) &&
                   state.HitEnemy;
        }

        internal static void RecordDamage(
            Health target,
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                target == null ||
                attacker == null ||
                (attackType != Health.AttackTypes.Heavy &&
                 attackType != Health.AttackTypes.Melee))
            {
                return;
            }

            var player = attacker.GetComponent<PlayerFarming>();
            var weapon = player != null ? player.playerWeapon : null;
            if (player == null ||
                weapon == null ||
                !weapon.DoingHeavyAttack ||
                !IsChainWeapon(player) ||
                !IsEnemyUnit(target))
            {
                return;
            }

            var state = HitStates.GetOrCreateValue(player);
            if (state.HitEnemy)
            {
                return;
            }

            state.HitEnemy = true;
            Plugin.DebugLog(
                "3BMod chain-heavy enemy-hit gate opened: " +
                $"target={target.name}, attack={attackType}, " +
                $"team={target.team}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled || PlayerFarming.players == null)
            {
                return;
            }

            foreach (var player in PlayerFarming.players)
            {
                HitState state;
                if (player != null &&
                    HitStates.TryGetValue(player, out state))
                {
                    state.HitEnemy = false;
                }
            }
        }

        private static bool IsChainWeapon(PlayerFarming player)
        {
            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return weaponData != null &&
                   weaponData.PrimaryEquipmentType == EquipmentType.Chain;
        }

        private static bool IsEnemyUnit(Health target)
        {
            return target.team == Health.Team.Team2 &&
                   !target.isPlayer &&
                   !target.isPlayerAlly &&
                   target.enabled &&
                   target.CurrentHP > 0f &&
                   target.GetComponentInParent<UnitObject>() != null &&
                   target.GetComponentInParent<BreakableObject>() == null &&
                   target.GetComponentInParent<BreakableDecorationObject>() ==
                       null &&
                   target.GetComponentInParent<BreakableTile>() == null;
        }
    }

    [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
    internal static class ChainHeavyEnemyHitPatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            Health __instance,
            out float __state)
        {
            __state = __instance != null
                ? __instance.CurrentHP
                : 0f;
        }

        [HarmonyPostfix]
        private static void Postfix(
            Health __instance,
            GameObject Attacker,
            Health.AttackTypes AttackType,
            bool __result,
            float __state)
        {
            if (__result &&
                __instance != null &&
                __instance.CurrentHP < __state)
            {
                ChainHeavyEnemyHitTracker.RecordDamage(
                    __instance,
                    Attacker,
                    AttackType);
            }
        }
    }
}
