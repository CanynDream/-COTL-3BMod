using HarmonyLib;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class GauntletHeavyHitRecoilMechanic
    {
        private static readonly AccessTools.FieldRef<PlayerController, PlayerFarming>
            ControllerPlayer =
                AccessTools.FieldRefAccess<PlayerController, PlayerFarming>(
                    "playerFarming");
        private static readonly AccessTools.FieldRef<PlayerController, PlayerWeapon>
            ControllerWeapon =
                AccessTools.FieldRefAccess<PlayerController, PlayerWeapon>(
                    "playerWeapon");

        internal static bool IsGauntletHeavy(PlayerController controller)
        {
            if (controller == null)
            {
                return false;
            }

            var player = ControllerPlayer(controller);
            var weapon = ControllerWeapon(controller);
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
                   weaponData.PrimaryEquipmentType == EquipmentType.Gauntlet;
        }
    }

    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.CancelLunge))]
    internal static class GauntletHeavyHitRecoilPatch
    {
        [HarmonyPrefix]
        private static void Prefix(
            PlayerController __instance,
            ref float hitKnockback)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                Mathf.Approximately(hitKnockback, 0f) ||
                !GauntletHeavyHitRecoilMechanic.IsGauntletHeavy(__instance))
            {
                return;
            }

            Plugin.DebugLog(
                "3BMod gauntlet-heavy hit recoil suppressed: " +
                $"nativeKnockback={hitKnockback:F3}, playerPosition=" +
                $"{__instance.transform.position}.");
            hitKnockback = 0f;
        }
    }
}
