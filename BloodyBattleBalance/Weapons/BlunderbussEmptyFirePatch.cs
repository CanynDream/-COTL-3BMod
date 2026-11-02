using DG.Tweening;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    [HarmonyPatch(typeof(BlunderAmmo), nameof(BlunderAmmo.JamBlunderbuss))]
    internal static class BlunderbussEmptyFireRecoveryPatch
    {
        private const float EmptyFireJamDuration = 0.3f;
        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            RechargeProgress =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderRecharge");
        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            RechargeDuration =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderRechargeTimerReload");
        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            JamRemaining =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderJam");

        [HarmonyPrefix]
        private static void Prefix(
            BlunderAmmo __instance,
            out float __state)
        {
            __state = __instance != null
                ? RechargeProgress(__instance)
                : 0f;
        }

        [HarmonyPostfix]
        private static void Postfix(BlunderAmmo __instance, float __state)
        {
            if (__instance == null)
            {
                return;
            }

            RechargeProgress(__instance) = __state;
            JamRemaining(__instance) = EmptyFireJamDuration;
            if (__instance.radialChargeImage != null)
            {
                __instance.radialChargeImage.DOKill(false);
                var duration = RechargeDuration(__instance);
                __instance.radialChargeImage.fillAmount =
                    duration > 0f
                        ? Mathf.Clamp01(__state / duration)
                        : 0f;
            }

            if (__instance.Images.Count > 0)
            {
                var jamImage = __instance.Images[0].transform;
                jamImage.DOKill(false);
                jamImage.localScale = Vector3.one * 1.5f;
                jamImage.DOScale(Vector3.one, EmptyFireJamDuration);
            }

            Debug.Log(
                "3BMod empty blunderbuss fire preserved ammo recovery: " +
                $"progress={__state:F3}s, jam={EmptyFireJamDuration:F2}s.");
        }
    }

    [HarmonyPatch(typeof(BlunderAmmo), nameof(BlunderAmmo.FixedUpdate))]
    internal static class BlunderbussEmptyFireUpdatePatch
    {
        private static readonly AccessTools.FieldRef<BlunderAmmo, float>
            JamRemaining =
                AccessTools.FieldRefAccess<BlunderAmmo, float>(
                    "blunderJam");

        [HarmonyPrefix]
        private static void Prefix(
            BlunderAmmo __instance,
            out float __state)
        {
            __state = __instance != null
                ? JamRemaining(__instance)
                : 0f;
            if (__state > 0f)
            {
                // Let the native recovery branch run during the shortened jam.
                JamRemaining(__instance) = 0f;
            }
        }

        [HarmonyPostfix]
        private static void Postfix(
            BlunderAmmo __instance,
            float __state)
        {
            if (__instance == null || __state <= 0f)
            {
                return;
            }

            JamRemaining(__instance) =
                Mathf.Max(0f, __state - Time.deltaTime);
        }
    }

    [HarmonyPatch(typeof(PlayerWeapon), "DoBlunderbussAttack")]
    internal static class BlunderbussEmptyFireAnimationPatch
    {
        private const float EmptyFireJamDuration = 0.3f;
        private static readonly ConditionalWeakTable<
            PlayerWeapon,
            StrongBox<bool>> HeavyEmptyStates =
                new ConditionalWeakTable<PlayerWeapon, StrongBox<bool>>();

        [HarmonyPostfix]
        private static void Postfix(
            PlayerWeapon __instance,
            bool __result,
            bool heavy)
        {
            if (__instance == null)
            {
                return;
            }

            HeavyEmptyStates.GetOrCreateValue(__instance).Value =
                heavy && !__result;
            if (__result)
            {
                return;
            }

            var track = __instance.skeletonAnimation
                .AnimationState.GetCurrent(0);
            if (track == null ||
                track.Animation == null ||
                track.Animation.Duration <= 0f)
            {
                return;
            }

            track.TimeScale =
                track.Animation.Duration / EmptyFireJamDuration;
            Debug.Log(
                "3BMod empty blunderbuss no-ammo animation matched jam: " +
                $"duration={track.Animation.Duration:F2}s, " +
                $"timeScale={track.TimeScale:F2}.");
        }

        internal static float GetHeavyAttackWait(PlayerWeapon weapon)
        {
            StrongBox<bool> state;
            if (weapon != null &&
                HeavyEmptyStates.TryGetValue(weapon, out state) &&
                state.Value)
            {
                state.Value = false;
                return EmptyFireJamDuration;
            }

            return 0.55f;
        }
    }

    [HarmonyPatch]
    internal static class BlunderbussHeavyEmptyWaitPatch
    {
        private static MethodBase TargetMethod()
        {
            var iteratorType = AccessTools.Inner(
                typeof(PlayerWeapon),
                "<DoBlunderHeavyAttack>d__164");
            return iteratorType != null
                ? AccessTools.Method(iteratorType, "MoveNext")
                : null;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var resolveWait = AccessTools.Method(
                typeof(BlunderbussEmptyFireAnimationPatch),
                nameof(BlunderbussEmptyFireAnimationPatch.GetHeavyAttackWait));
            var replaced = false;

            foreach (var instruction in instructions)
            {
                if (!replaced &&
                    instruction.opcode == OpCodes.Ldc_R4 &&
                    instruction.operand is float duration &&
                    Mathf.Approximately(duration, 0.55f))
                {
                    var resolve = new CodeInstruction(
                        OpCodes.Ldloc_1);
                    resolve.labels.AddRange(instruction.labels);
                    yield return resolve;
                    yield return new CodeInstruction(OpCodes.Call, resolveWait);
                    replaced = true;
                    continue;
                }

                yield return instruction;
            }
        }
    }
}
