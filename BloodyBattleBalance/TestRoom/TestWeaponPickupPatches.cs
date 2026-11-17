using HarmonyLib;
using src.UI.Prompts;
using System;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    [HarmonyPatch]
    internal static class TestWeaponPickupInteractPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(Interaction_WeaponPickUp),
                nameof(Interaction_WeaponPickUp.OnInteract),
                new[] { typeof(StateMachine) });
        }

        private static bool Prefix(Interaction_WeaponPickUp __instance, StateMachine state)
        {
            var marker = __instance.GetComponent<TestWeaponPickupMarker>();
            if (marker == null ||
                !TestRoomController.IsInTestRoom ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return true;
            }

            Plugin.DebugLog($"3BMod intercepted test weapon pickup: {marker.WeaponType}.");
            TestRoomController.HandleWeaponPicked(marker.WeaponType, state);
            HideWeaponPrompt(__instance);
            return false;
        }

        private static void HideWeaponPrompt(Interaction_WeaponPickUp interaction)
        {
            var prompt = AccessTools.Field(
                    typeof(Interaction_WeaponPickUp),
                    "_weaponPickupUI")
                ?.GetValue(interaction) as UIWeaponPickupPromptController;
            prompt?.Hide(true);
        }
    }

    [HarmonyPatch]
    internal static class TestWeaponPickupSecondaryInteractPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(Interaction_WeaponPickUp),
                nameof(Interaction_WeaponPickUp.OnSecondaryInteract),
                new[] { typeof(StateMachine) });
        }

        private static bool Prefix(Interaction_WeaponPickUp __instance, StateMachine state)
        {
            var marker = __instance.GetComponent<TestWeaponPickupMarker>();
            if (marker == null ||
                !TestRoomController.IsInTestRoom ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return true;
            }

            TestRoomController.HandleWeaponPicked(marker.WeaponType, state);
            var prompt = AccessTools.Field(
                    typeof(Interaction_WeaponPickUp),
                    "_weaponPickupUI")
                ?.GetValue(__instance) as UIWeaponPickupPromptController;
            prompt?.Hide(true);
            return false;
        }
    }

    [HarmonyPatch]
    internal static class TestWeaponPickupHighlightPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(Interaction_WeaponPickUp),
                nameof(Interaction_WeaponPickUp.IndicateHighlighted),
                new[] { typeof(PlayerFarming) });
        }

        private static bool Prefix(Interaction_WeaponPickUp __instance)
        {
            if (__instance.GetComponent<TestWeaponPickupMarker>() == null ||
                !TestRoomController.IsInTestRoom ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return true;
            }

            var prompt = AccessTools.Field(
                    typeof(Interaction_WeaponPickUp),
                    "_weaponPickupUI")
                ?.GetValue(__instance) as UIWeaponPickupPromptController;
            prompt?.Hide(true);
            return false;
        }
    }
}
