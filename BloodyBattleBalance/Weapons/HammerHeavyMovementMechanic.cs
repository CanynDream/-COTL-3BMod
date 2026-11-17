using HarmonyLib;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class HammerHeavyMovementMechanic
    {
        internal const float ReleaseCurveDurationSeconds = 1f;
        internal const float SpeedMultiplierZeroSeconds = 0.4472136f;

        private sealed class MovementState
        {
            internal bool Active;
            internal bool LoggedActive;
            internal float ReleaseElapsed;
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
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                controller == null)
            {
                return;
            }

            var state = MovementStates.GetOrCreateValue(controller);
            var player = ControllerPlayer(controller);
            if (!IsHammerHeavyRelease(controller))
            {
                HammerHeavy360DamageMechanic.MaintainForPlayer(
                    player,
                    false);
                state.Active = false;
                state.ReleaseElapsed = 0f;
                if (state.LoggedActive)
                {
                    state.LoggedActive = false;
                    Plugin.DebugLog(
                        "3BMod hammer-heavy release movement ended; native " +
                        "movement handling resumed, " +
                        $"currentSpeed={controller.speed:F3}.");
                }
                return;
            }

            if (!state.Active)
            {
                state.Active = true;
                state.ReleaseElapsed = 0f;
                var normalSpeed = controller.GetPlayerMaxSpeed();
                Plugin.DebugLog(
                    "3BMod hammer-heavy release burst active: " +
                    $"normalSpeed={normalSpeed:F3}, " +
                    "curve=y=-10x^2+2, " +
                    $"duration={ReleaseCurveDurationSeconds:F2}s, " +
                    "initialMultiplier=2.00, finalMultiplier=0.00.");
            }

            if (!state.LoggedActive)
            {
                state.LoggedActive = true;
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
                state.ReleaseElapsed += Time.deltaTime;
                HammerHeavy360DamageMechanic.MaintainForPlayer(
                    player,
                    state.ReleaseElapsed <
                        SpeedMultiplierZeroSeconds);
                return;
            }

            var speedMultiplier = EvaluateSpeedMultiplier(
                state.ReleaseElapsed);
            var targetSpeed = controller.GetPlayerMaxSpeed() * speedMultiplier;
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

            state.ReleaseElapsed += Time.deltaTime;
            HammerHeavy360DamageMechanic.MaintainForPlayer(
                player,
                state.ReleaseElapsed <
                    SpeedMultiplierZeroSeconds);
        }

        internal static float EvaluateSpeedMultiplier(float elapsedSeconds)
        {
            var progress = Mathf.Clamp01(
                elapsedSeconds / ReleaseCurveDurationSeconds);
            return Mathf.Clamp(
                -10f * progress * progress + 2f,
                0f,
                2f);
        }

        internal static float GetRemainingDamageWindow(
            PlayerController controller)
        {
            if (controller == null ||
                !IsHammerHeavyRelease(controller))
            {
                return 0f;
            }

            var state = MovementStates.GetOrCreateValue(controller);
            return Mathf.Max(
                0f,
                SpeedMultiplierZeroSeconds -
                    state.ReleaseElapsed);
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled || PlayerFarming.players == null)
            {
                return;
            }

            foreach (var player in PlayerFarming.players)
            {
                var controller = player != null
                    ? player.playerController
                    : null;
                MovementState state;
                if (controller != null &&
                    MovementStates.TryGetValue(controller, out state))
                {
                    state.Active = false;
                    state.LoggedActive = false;
                    state.ReleaseElapsed = 0f;
                }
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
