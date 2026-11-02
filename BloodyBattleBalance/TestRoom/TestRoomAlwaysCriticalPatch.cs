using HarmonyLib;
using System.Reflection;

namespace BloodyBattleBalance.TestRoom
{
    [HarmonyPatch]
    internal static class TestRoomAlwaysCriticalPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(PlayerWeapon), "GetCritChance");
        }

        [HarmonyPostfix]
        private static void Postfix(ref float __result)
        {
            if (TestRoomCheatMenu.ShouldForceCriticalHit)
            {
                // Swipe performs Random.Range(0, 1) < CritChance. Returning the
                // clamped maximum keeps the native critical-damage and hit-effect
                // path intact while guaranteeing every eligible hit crits.
                __result = 1f;
            }
        }
    }
}
