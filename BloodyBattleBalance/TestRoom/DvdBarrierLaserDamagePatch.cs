using HarmonyLib;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    [HarmonyPatch(typeof(Health), "DealDamage")]
    internal static class DvdBarrierLaserDamagePatch
    {
        [HarmonyPrefix]
        private static bool SuppressDamageWhileGray(
            Health __instance,
            float Damage,
            GameObject Attacker,
            ref Vector3 AttackLocation,
            bool dealDamageImmediately,
            ref bool __result,
            out float __state)
        {
            __state = 0f;
            if (__instance == null ||
                Attacker == null ||
                __instance.team != Health.Team.PlayerTeam)
            {
                return true;
            }

            var group =
                Attacker.GetComponentInParent<DvdBarrierEyeGroup>();
            if (group == null)
            {
                return true;
            }

            // The gameplay hit test uses the correct eye-to-eye beam, but the
            // inherited impact call passes the beam midpoint. Native hit VFX
            // must originate from the player who was actually hit.
            AttackLocation = __instance.transform.position;
            __state = GetHealthPool(__instance);
            Plugin.DebugLog(
                $"[DEBUG-3b392] Health.DealDamage from DVD laser: " +
                $"immediate={dealDamageImmediately}, " +
                $"damage={Damage:F2}, " +
                $"gray={group.IsLaserDamageSuppressed}, " +
                $"pool={__state:F2}.");
            if (!group.IsLaserDamageSuppressed)
            {
                return true;
            }

            __result = false;
            return false;
        }

        [HarmonyPostfix]
        private static void NotifyActualLaserHit(
            Health __instance,
            GameObject Attacker,
            bool dealDamageImmediately,
            bool __result,
            float __state)
        {
            if (!dealDamageImmediately ||
                !__result ||
                __instance == null ||
                Attacker == null ||
                __instance.team != Health.Team.PlayerTeam)
            {
                return;
            }

            var group =
                Attacker.GetComponentInParent<DvdBarrierEyeGroup>();
            if (group == null)
            {
                return;
            }

            var currentPool = GetHealthPool(__instance);
            Plugin.DebugLog(
                $"[DEBUG-3b392] Immediate laser result: " +
                $"success={__result}, before={__state:F2}, " +
                $"after={currentPool:F2}.");
            if (__result)
            {
                group.NotifyPlayerLaserHit();
            }
        }

        private static float GetHealthPool(Health health)
        {
            return health.HP +
                health.BlueHearts +
                health.BlackHearts +
                health.FireHearts +
                health.IceHearts +
                health.SpiritHearts;
        }

        [HarmonyPatch(typeof(DealDamageOnCollision), "CheckCollision")]
        private static class SuppressCollisionCallbackWhileGray
        {
            [HarmonyPrefix]
            private static bool Prefix(DealDamageOnCollision __instance)
            {
                if (__instance == null)
                {
                    return true;
                }

                var group =
                    __instance.GetComponentInParent<DvdBarrierEyeGroup>();
                return group == null ||
                    !group.IsLaserDamageSuppressed;
            }
        }
    }
}
