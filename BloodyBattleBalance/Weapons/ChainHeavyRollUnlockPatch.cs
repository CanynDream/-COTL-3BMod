using HarmonyLib;
using System.Runtime.CompilerServices;

namespace BloodyBattleBalance.Weapons
{
    internal static class ChainHeavyRollUnlockPatch
    {
        private sealed class UnlockState
        {
            internal bool InjectedThisCall;
        }

        private static readonly ConditionalWeakTable<PlayerWeapon, UnlockState>
            UnlockStates =
                new ConditionalWeakTable<PlayerWeapon, UnlockState>();

        internal static bool ShouldUnlockRoll(PlayerFarming player)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                player == null ||
                player.playerController == null ||
                player.playerWeapon == null ||
                player.state == null ||
                player.state.CURRENT_STATE != StateMachine.State.Attacking ||
                player.playerController.UntouchableTimer > 0f)
            {
                return false;
            }

            return IsChainHeavyAttack(player) &&
                   ChainHeavyEnemyHitTracker.HasHitEnemy(player);
        }

        internal static bool IsChainHeavyInvulnerable(PlayerFarming player)
        {
            return GameModes.BloodyBattleDifficulty.IsEnabled &&
                   player != null &&
                   player.playerController != null &&
                   player.state != null &&
                   player.state.CURRENT_STATE ==
                       StateMachine.State.Attacking &&
                   player.playerController.UntouchableTimer > 0f &&
                   IsChainHeavyAttack(player);
        }

        private static bool IsChainHeavyAttack(PlayerFarming player)
        {
            var weapon = player.playerWeapon;
            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return weapon.DoingHeavyAttack &&
                   weaponData != null &&
                   weaponData.PrimaryEquipmentType == EquipmentType.Chain;
        }

        [HarmonyPatch(typeof(PlayerFarming), nameof(PlayerFarming.DodgeRoll))]
        private static class DodgeRollPatch
        {
            [HarmonyPrefix]
            private static void Prefix(PlayerFarming __instance)
            {
                if (!ShouldUnlockRoll(__instance) ||
                    !InputManager.Gameplay.GetDodgeButtonDown(__instance))
                {
                    return;
                }

                var weapon = __instance.playerWeapon;
                if (weapon.CurrentAttackState !=
                    PlayerWeapon.AttackState.Begin)
                {
                    return;
                }

                var state = UnlockStates.GetOrCreateValue(weapon);
                state.InjectedThisCall = true;
                weapon.StopAllCoroutines();
                weapon.CurrentAttackState = PlayerWeapon.AttackState.CanBreak;
            }

            [HarmonyPostfix]
            private static void Postfix(
                PlayerFarming __instance,
                bool __result)
            {
                if (!GameModes.BloodyBattleDifficulty.IsEnabled)
                {
                    return;
                }

                if (IsChainHeavyInvulnerable(__instance))
                {
                    if (__instance.DodgeQueued)
                    {
                        __instance.DodgeQueued = false;
                        Plugin.Log?.LogInfo(
                            "3BMod ignored chain-heavy dodge queued before " +
                            "invulnerability ended.");
                    }
                    return;
                }

                var weapon = __instance != null
                    ? __instance.playerWeapon
                    : null;
                if (weapon == null)
                {
                    return;
                }

                UnlockState state;
                if (!UnlockStates.TryGetValue(weapon, out state) ||
                    !state.InjectedThisCall)
                {
                    return;
                }

                state.InjectedThisCall = false;
                if (__result)
                {
                    Plugin.Log?.LogInfo(
                        "3BMod chain-heavy roll started: " +
                        $"untouchableTimer={__instance.playerController.UntouchableTimer:F3}, " +
                        "remaining chain-heavy recovery cancelled.");
                    return;
                }

                if (__instance.state.CURRENT_STATE ==
                        StateMachine.State.Attacking &&
                    weapon.DoingHeavyAttack &&
                    weapon.CurrentAttackState ==
                        PlayerWeapon.AttackState.CanBreak)
                {
                    weapon.CurrentAttackState =
                        PlayerWeapon.AttackState.Begin;
                }
            }
        }
    }
}
