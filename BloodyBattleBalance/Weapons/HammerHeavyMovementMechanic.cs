using HarmonyLib;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class HammerHeavyMovementMechanic
    {
        private const float MovementSpeedFraction = 0.5f;

        private sealed class MovementState
        {
            internal bool LoggedActive;
        }

        private static readonly ConditionalWeakTable<PlayerController, MovementState>
            MovementStates =
                new ConditionalWeakTable<PlayerController, MovementState>();
        private static readonly AccessTools.FieldRef<PlayerController, StateMachine>
            ControllerState =
                AccessTools.FieldRefAccess<PlayerController, StateMachine>(
                    "state");
        private static readonly AccessTools.FieldRef<PlayerController, PlayerFarming>
            ControllerPlayer =
                AccessTools.FieldRefAccess<PlayerController, PlayerFarming>(
                    "playerFarming");
        private static readonly AccessTools.FieldRef<PlayerController, UnitObject>
            PlayerUnit =
                AccessTools.FieldRefAccess<PlayerController, UnitObject>(
                    "unitObject");

        internal static void MaintainMovementSpeed(
            PlayerController controller)
        {
            if (controller == null)
            {
                return;
            }

            var state = MovementStates.GetOrCreateValue(controller);
            if (!IsHammerHeavyRelease(controller))
            {
                if (state.LoggedActive)
                {
                    state.LoggedActive = false;
                    Debug.Log(
                        "3BMod hammer-heavy release movement ended; native " +
                        "movement handling resumed, " +
                        $"currentSpeed={controller.speed:F3}.");
                }
                return;
            }

            if (!state.LoggedActive)
            {
                state.LoggedActive = true;
                var normalSpeed = controller.GetPlayerMaxSpeed();
                Debug.Log(
                    "3BMod hammer-heavy release movement active: " +
                    $"normalSpeed={normalSpeed:F3}, " +
                    $"targetSpeed={normalSpeed * MovementSpeedFraction:F3}, " +
                    $"fraction={MovementSpeedFraction:F2}.");
            }

            if (!HasMovementInput(controller))
            {
                controller.speed = 0f;
                var unit = PlayerUnit(controller);
                if (unit != null)
                {
                    unit.vx = 0f;
                    unit.vy = 0f;
                }
                return;
            }

            var targetSpeed =
                controller.GetPlayerMaxSpeed() * MovementSpeedFraction;
            controller.speed = targetSpeed;
            controller.forceDir = Utils.GetAngle(
                Vector3.zero,
                new Vector3(controller.xDir, controller.yDir));

            var playerUnit = PlayerUnit(controller);
            if (playerUnit != null)
            {
                var radians = controller.forceDir * Mathf.Deg2Rad;
                playerUnit.vx = controller.speed * Mathf.Cos(radians);
                playerUnit.vy = controller.speed * Mathf.Sin(radians);
            }
        }

        internal static bool IsHammerHeavyRelease(
            PlayerController controller)
        {
            if (controller == null)
            {
                return false;
            }

            var stateMachine = ControllerState(controller);
            if (stateMachine == null ||
                stateMachine.CURRENT_STATE !=
                    StateMachine.State.Attacking)
            {
                return false;
            }

            var player = ControllerPlayer(controller);
            var weapon = player != null ? player.playerWeapon : null;
            if (player == null ||
                weapon == null ||
                !weapon.DoingHeavyAttack)
            {
                return false;
            }

            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return weaponData != null &&
                   weaponData.PrimaryEquipmentType == EquipmentType.Hammer;
        }

        private static bool HasMovementInput(PlayerController controller)
        {
            return Mathf.Abs(controller.xDir) >
                       PlayerController.MinInputForMovement ||
                   Mathf.Abs(controller.yDir) >
                       PlayerController.MinInputForMovement;
        }
    }

    [HarmonyPatch(typeof(PlayerController), "Update")]
    internal static class HammerHeavyMovementSpeedPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PlayerController __instance)
        {
            HammerHeavyMovementMechanic.MaintainMovementSpeed(__instance);
        }
    }
}
