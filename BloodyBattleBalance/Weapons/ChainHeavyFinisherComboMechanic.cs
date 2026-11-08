using HarmonyLib;
using System.Runtime.CompilerServices;

namespace BloodyBattleBalance.Weapons
{
    internal static class ChainHeavyFinisherComboMechanic
    {
        private sealed class ComboState
        {
            internal bool PendingFinisher;
        }

        private static readonly ConditionalWeakTable<PlayerFarming, ComboState>
            ComboStates =
                new ConditionalWeakTable<PlayerFarming, ComboState>();
        private static readonly AccessTools.FieldRef<PlayerController, PlayerFarming>
            ControllerPlayer =
                AccessTools.FieldRefAccess<PlayerController, PlayerFarming>(
                    "playerFarming");
        private static readonly AccessTools.FieldRef<PlayerWeapon, int>
            WeaponCombo =
                AccessTools.FieldRefAccess<PlayerWeapon, int>(
                    "CurrentCombo");

        internal static void ArmFromChainHeavy(PlayerController controller)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                controller == null)
            {
                return;
            }

            var player = ControllerPlayer(controller);
            if (player == null ||
                player.state == null ||
                player.state.CURRENT_STATE != StateMachine.State.Attacking ||
                player.playerWeapon == null ||
                !player.playerWeapon.DoingHeavyAttack)
            {
                return;
            }

            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            if (weaponData == null ||
                weaponData.PrimaryEquipmentType != EquipmentType.Chain)
            {
                return;
            }

            var state = ComboStates.GetOrCreateValue(player);
            if (state.PendingFinisher)
            {
                return;
            }

            state.PendingFinisher = true;
            Plugin.Log?.LogInfo(
                "3BMod chain-heavy finisher queued: " +
                "next equipped chain normal attack will use the final combo step.");
        }

        internal static void ApplyToNormalAttack(
            PlayerWeapon weapon,
            bool forceHeavyAttack)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                weapon == null)
            {
                return;
            }

            if (forceHeavyAttack)
            {
                ChainHeavyEnemyHitTracker.ResetForHeavyAttack(weapon);
                return;
            }

            var player = weapon.playerFarming;
            if (player == null)
            {
                return;
            }

            ComboState state;
            if (!ComboStates.TryGetValue(player, out state) ||
                !state.PendingFinisher)
            {
                return;
            }

            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            var combos = weaponData != null ? weaponData.Combos : null;
            if (weaponData == null ||
                weaponData.PrimaryEquipmentType != EquipmentType.Chain ||
                combos == null ||
                combos.Count == 0)
            {
                state.PendingFinisher = false;
                Plugin.Log?.LogWarning(
                    "3BMod chain-heavy finisher discarded: " +
                    "the next normal attack did not use an equipped chain.");
                return;
            }

            int finisherIndex = combos.Count - 1;
            // Chain heavy starts its coroutine as a child of the attack
            // routine. Dodge cancellation can leave that child running, so
            // stop it before Unity starts the forced finisher coroutine.
            weapon.StopAllCoroutines();
            WeaponCombo(weapon) = finisherIndex;
            state.PendingFinisher = false;
            Plugin.Log?.LogInfo(
                "3BMod chain-heavy finisher applied: " +
                $"comboIndex={finisherIndex}/{combos.Count - 1}, " +
                $"animation={combos[finisherIndex].Animation}.");
        }

        internal static bool TryStartNormalAttackAtInvulnerabilityEnd(
            PlayerWeapon weapon)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                weapon == null)
            {
                return false;
            }

            var player = weapon.playerFarming;
            var controller = player != null
                ? player.playerController
                : null;
            if (player == null ||
                controller == null ||
                player.state == null ||
                player.IsKnockedOut ||
                player.state.CURRENT_STATE !=
                    StateMachine.State.Attacking ||
                !weapon.DoingHeavyAttack ||
                controller.UntouchableTimer > 0f ||
                !InputManager.Gameplay.GetAttackButtonDown(player))
            {
                return false;
            }

            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            ComboState state;
            if (weaponData == null ||
                weaponData.PrimaryEquipmentType != EquipmentType.Chain ||
                weaponData.Combos == null ||
                weaponData.Combos.Count == 0 ||
                !ComboStates.TryGetValue(player, out state) ||
                !state.PendingFinisher)
            {
                return false;
            }

            // The native normal-attack entry only starts outside Attacking.
            // End the invulnerable chain-heavy coroutine after its effect has
            // expired, then let the same-frame native Update start the attack.
            weapon.StopAllCoroutines();
            weapon.DoingHeavyAttack = false;
            weapon.CurrentAttackState = PlayerWeapon.AttackState.CanBreak;
            player.state.CURRENT_STATE = StateMachine.State.Moving;
            Plugin.Log?.LogInfo(
                "3BMod chain-heavy normal attack unlocked: " +
                $"untouchableTimer={controller.UntouchableTimer:F3}.");
            return true;
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled || PlayerFarming.players == null)
            {
                return;
            }

            foreach (var player in PlayerFarming.players)
            {
                ComboState state;
                if (player != null &&
                    ComboStates.TryGetValue(player, out state))
                {
                    state.PendingFinisher = false;
                }
            }
        }
    }

    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.MakeUntouchable))]
    internal static class ChainHeavyFinisherArmPatch
    {
        [HarmonyPrefix]
        private static void Prefix(PlayerController __instance)
        {
            ChainHeavyFinisherComboMechanic.ArmFromChainHeavy(__instance);
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "DoAttackRoutine")]
    internal static class ChainHeavyFinisherAttackPatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            PlayerWeapon __instance,
            bool ForceHeavyAttack)
        {
            ChainHeavyFinisherComboMechanic.ApplyToNormalAttack(
                __instance,
                ForceHeavyAttack);
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "Update")]
    internal static class ChainHeavyNormalAttackUnlockPatch
    {
        [HarmonyPrefix]
        private static void Prefix(PlayerWeapon __instance)
        {
            ChainHeavyFinisherComboMechanic
                .TryStartNormalAttackAtInvulnerabilityEnd(__instance);
        }
    }

}
