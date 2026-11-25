using HarmonyLib;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class GauntletHeavyDamageRampMechanic
    {
        private const float DamageIncreasePerHit = 0.10f;

        private sealed class AttackState
        {
            internal int DamageSegment;
            internal int LastDamageFrame = -1;
            internal float LaterSegmentBonus;
            internal int PendingHitCount;
            internal readonly HashSet<Health> TargetsHitThisFrame =
                new HashSet<Health>();
        }

        private static readonly ConditionalWeakTable<PlayerWeapon, AttackState>
            AttackStates =
                new ConditionalWeakTable<PlayerWeapon, AttackState>();

        internal static void ResetForHeavyAttack(PlayerWeapon weapon)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                weapon == null ||
                !IsGauntletEquipped(weapon))
            {
                return;
            }

            var state = AttackStates.GetOrCreateValue(weapon);
            state.DamageSegment = 0;
            state.LastDamageFrame = -1;
            state.LaterSegmentBonus = 0f;
            state.PendingHitCount = 0;
            state.TargetsHitThisFrame.Clear();
            Plugin.DebugLog(
                "3BMod gauntlet-heavy damage ramp reset for new heavy.");
        }

        internal static void ApplyDamage(
            Health target,
            GameObject attacker,
            Health.AttackTypes attackType,
            ref float damage)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                target == null ||
                attacker == null ||
                damage <= 0f ||
                (attackType != Health.AttackTypes.Heavy &&
                 attackType != Health.AttackTypes.Melee) ||
                target.team != Health.Team.Team2 ||
                target.isPlayer ||
                target.isPlayerAlly ||
                !target.enabled ||
                target.invincible ||
                target.untouchable ||
                target.CurrentHP <= 0f)
            {
                return;
            }

            var player = attacker.GetComponent<PlayerFarming>();
            var weapon = player != null
                ? player.playerWeapon
                : null;
            if (weapon == null ||
                !IsGauntletHeavy(weapon, player))
            {
                return;
            }

            var state = AttackStates.GetOrCreateValue(weapon);
            if (state.LastDamageFrame != Time.frameCount)
            {
                state.LastDamageFrame = Time.frameCount;
                state.LaterSegmentBonus +=
                    state.PendingHitCount * DamageIncreasePerHit;
                state.PendingHitCount = 0;
                state.TargetsHitThisFrame.Clear();
                state.DamageSegment++;
            }

            var segment = state.DamageSegment;
            var originalDamage = damage;
            var multiplier = 1f + state.LaterSegmentBonus;
            damage *= multiplier;
            var newHit =
                state.TargetsHitThisFrame.Add(target);
            if (newHit)
            {
                state.PendingHitCount++;
            }

            Plugin.DebugLog(
                "3BMod gauntlet-heavy damage ramp applied: " +
                $"target={target.name}, segment={segment}, " +
                $"attack={attackType}, " +
                $"damage={originalDamage:F3} -> {damage:F3}, " +
                $"multiplier={multiplier:F2}, " +
                $"segmentHits={state.TargetsHitThisFrame.Count}, " +
                $"newHit={newHit}, frame={Time.frameCount}.");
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
                AttackState state;
                if (weapon == null ||
                    !AttackStates.TryGetValue(weapon, out state))
                {
                    continue;
                }

                state.DamageSegment = 0;
                state.LastDamageFrame = -1;
                state.LaterSegmentBonus = 0f;
                state.PendingHitCount = 0;
                state.TargetsHitThisFrame.Clear();
            }
        }

        private static bool IsGauntletHeavy(
            PlayerWeapon weapon,
            PlayerFarming player)
        {
            return weapon != null &&
                   player != null &&
                   weapon.DoingHeavyAttack &&
                   IsGauntletEquipped(weapon);
        }

        private static bool IsGauntletEquipped(PlayerWeapon weapon)
        {
            var player = weapon != null
                ? weapon.playerFarming
                : null;
            var weaponInfo = player != null
                ? player.CurrentWeaponInfo
                : null;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return weaponData != null &&
                   weaponData.PrimaryEquipmentType == EquipmentType.Gauntlet;
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "DoAttackRoutine")]
    internal static class GauntletHeavyDamageRampResetPatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            PlayerWeapon __instance,
            bool ForceHeavyAttack,
            bool followingHeavyAttack)
        {
            if (ForceHeavyAttack && !followingHeavyAttack)
            {
                GauntletHeavyDamageRampMechanic.ResetForHeavyAttack(
                    __instance);
            }
        }
    }

    [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
    internal static class GauntletHeavyDamageRampDamagePatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            Health __instance,
            GameObject Attacker,
            Health.AttackTypes AttackType,
            ref float Damage)
        {
            GauntletHeavyDamageRampMechanic.ApplyDamage(
                __instance,
                Attacker,
                AttackType,
                ref Damage);
        }
    }
}
