using DG.Tweening;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class BlunderbussEmptyFireRecoilMechanic
    {
        internal static void ApplyHeavyRecoilIfAmmoAvailable(
            UnitObject unit,
            float angle,
            float knockbackModifier,
            float duration,
            bool appendForce)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                unit.DoKnockBack(
                    angle,
                    knockbackModifier,
                    duration,
                    appendForce);
                return;
            }

            var player = unit != null
                ? unit.GetComponent<PlayerFarming>()
                : null;
            if (player == null && unit != null)
            {
                player = unit.GetComponentInParent<PlayerFarming>();
            }
            var ammo = player != null &&
                       player.playerWeapon != null
                ? player.playerWeapon.blunderAmmo
                : null;
            if (ammo != null && ammo.blunderAmmo > 0f)
            {
                unit.DoKnockBack(
                    angle,
                    knockbackModifier,
                    duration,
                    appendForce);
                return;
            }

            Plugin.DebugLog(
                "3BMod suppressed empty blunderbuss-heavy recoil: " +
                $"ammo={(ammo != null ? ammo.blunderAmmo : 0f):F0}, " +
                $"knockback={knockbackModifier:F2}, duration={duration:F2}s.");
        }
    }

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
            __state = __instance != null &&
                      GameModes.BloodyBattleDifficulty.IsEnabled
                ? RechargeProgress(__instance)
                : 0f;
        }

        [HarmonyPostfix]
        private static void Postfix(BlunderAmmo __instance, float __state)
        {
            if (__instance == null ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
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

            Plugin.DebugLog(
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
            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                __state = 0f;
                return;
            }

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
            if (__instance == null ||
                __state <= 0f ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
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
            if (__instance == null ||
                !GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            var emptyHeavyShot =
                heavy &&
                !__result &&
                __instance.blunderAmmo != null &&
                __instance.blunderAmmo.blunderAmmo <= 0f;
            HeavyEmptyStates.GetOrCreateValue(__instance).Value =
                emptyHeavyShot;
            if (__result || !emptyHeavyShot)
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
            Plugin.DebugLog(
                "3BMod empty blunderbuss no-ammo animation matched jam: " +
                $"duration={track.Animation.Duration:F2}s, " +
                $"timeScale={track.TimeScale:F2}.");
        }

        internal static float GetHeavyAttackWait(PlayerWeapon weapon)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return 0.55f;
            }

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
                StrongBox<bool> state;
                if (weapon != null &&
                    HeavyEmptyStates.TryGetValue(weapon, out state))
                {
                    var track = weapon.skeletonAnimation != null
                        ? weapon.skeletonAnimation
                            .AnimationState.GetCurrent(0)
                        : null;
                    if (track != null)
                    {
                        track.TimeScale = 1f;
                    }
                    state.Value = false;
                }
            }
        }
    }

    [HarmonyPatch]
    internal static class BlunderbussHeavyEmptyWaitPatch
    {
        private static MethodBase TargetMethod()
        {
            var iteratorType =
                BlunderbussHeavyChargeMechanic.FindHeavyAttackIterator();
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

            if (!replaced)
            {
                Debug.LogWarning(
                    "[3BMod] Blunderbuss empty-fire wait transpiler target " +
                    "was not found; native wait time remains in effect.");
            }
        }
    }

    [HarmonyPatch]
    internal static class BlunderbussHeavyEmptyRecoilPatch
    {
        private static MethodBase TargetMethod()
        {
            var iteratorType =
                BlunderbussHeavyChargeMechanic.FindHeavyAttackIterator();
            return iteratorType != null
                ? AccessTools.Method(iteratorType, "MoveNext")
                : null;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var nativeRecoil = AccessTools.Method(
                typeof(UnitObject),
                nameof(UnitObject.DoKnockBack),
                new[]
                {
                    typeof(float),
                    typeof(float),
                    typeof(float),
                    typeof(bool)
                });
            var guardedRecoil = AccessTools.Method(
                typeof(BlunderbussEmptyFireRecoilMechanic),
                nameof(
                    BlunderbussEmptyFireRecoilMechanic
                        .ApplyHeavyRecoilIfAmmoAvailable));
            var replaced = false;

            foreach (var instruction in instructions)
            {
                if (!replaced &&
                    instruction.opcode == OpCodes.Callvirt &&
                    Equals(instruction.operand, nativeRecoil))
                {
                    yield return new CodeInstruction(
                        OpCodes.Call,
                        guardedRecoil)
                    {
                        labels = instruction.labels,
                        blocks = instruction.blocks
                    };
                    replaced = true;
                    continue;
                }

                yield return instruction;
            }

            if (!replaced)
            {
                Debug.LogWarning(
                    "[3BMod] Blunderbuss empty-fire recoil transpiler target " +
                    "was not found; native recoil remains in effect.");
            }
        }
    }
}
