using HarmonyLib;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class BlunderbussFullChargeCue
    {
        private const float MaximumAimingScale = 2.5f;
        private const float ChargedThreshold = 2.49f;
        private const float PulseDuration = 0.16f;
        private const float PulseScale = 0.1f;
        private static readonly Color LockColor =
            new Color(1f, 0.78f, 0.22f, 1f);

        private sealed class CueState
        {
            internal bool Triggered;
            internal bool PulseApplied;
            internal float TriggeredAt;
            internal Color TargetColor;
            internal Vector3 BaseScale;
            internal bool HasBaseScale;
        }

        private static readonly ConditionalWeakTable<
            CurseChargeBar,
            CueState> CueStates =
                new ConditionalWeakTable<CurseChargeBar, CueState>();

        internal static void Reset(CurseChargeBar chargeBar)
        {
            if (chargeBar == null)
            {
                return;
            }

            var state = CueStates.GetOrCreateValue(chargeBar);
            RestorePulse(chargeBar, state);
            state.Triggered = false;
            state.PulseApplied = false;
            state.TriggeredAt = 0f;
        }

        internal static void Apply(
            CurseChargeBar chargeBar,
            Vector3 scale)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                chargeBar == null ||
                chargeBar.AimingRecticule == null)
            {
                return;
            }

            var player = FindPlayer(chargeBar);
            if (player == null ||
                !IsFullChargeContext(player))
            {
                return;
            }

            var state = CueStates.GetOrCreateValue(chargeBar);
            if (!state.Triggered &&
                scale.x >= ChargedThreshold)
            {
                Trigger(chargeBar, player, state);
            }

            if (!state.Triggered)
            {
                return;
            }

            var elapsed = Time.unscaledTime - state.TriggeredAt;
            if (elapsed < PulseDuration)
            {
                var phase = Mathf.Clamp01(elapsed / PulseDuration);
                var envelope = Mathf.Sin(phase * Mathf.PI);
                var pulse = 1f + PulseScale * envelope;
                chargeBar.AimingRecticule.transform.localScale =
                    new Vector3(
                        scale.x * pulse,
                        scale.y,
                        scale.z / pulse);

                if (chargeBar.ProjectileChargeTarget != null)
                {
                    chargeBar.ProjectileChargeTarget.color =
                        Color.Lerp(
                            state.TargetColor,
                            LockColor,
                            0.85f * envelope);
                }

                state.PulseApplied = true;
            }
            else if (state.PulseApplied)
            {
                if (chargeBar.ProjectileChargeTarget != null)
                {
                    chargeBar.ProjectileChargeTarget.color =
                        state.TargetColor;
                }

                state.PulseApplied = false;
            }
        }

        private static void Trigger(
            CurseChargeBar chargeBar,
            PlayerFarming player,
            CueState state)
        {
            state.Triggered = true;
            state.TriggeredAt = Time.unscaledTime;
            state.TargetColor =
                chargeBar.ProjectileChargeTarget != null
                    ? chargeBar.ProjectileChargeTarget.color
                    : Color.white;
            state.BaseScale =
                chargeBar.AimingRecticule.transform.localScale;
            state.HasBaseScale = true;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/weapon/metal_small",
                    player.gameObject);
            }

            if (GameManager.GetInstance() != null)
            {
                MMVibrate.Haptic(
                    MMVibrate.HapticTypes.LightImpact,
                    player,
                    false,
                    true,
                    GameManager.GetInstance(),
                    -1);
            }

            Plugin.DebugLog(
                "3BMod blunderbuss full-charge lock cue fired: " +
                $"player={player.name}, scale=" +
                $"{MaximumAimingScale:F1}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled || PlayerFarming.players == null)
            {
                return;
            }

            foreach (var player in PlayerFarming.players)
            {
                if (player == null || player.HeavyChargeBars == null)
                {
                    continue;
                }

                foreach (var chargeBar in player.HeavyChargeBars)
                {
                    if (chargeBar == null)
                    {
                        continue;
                    }

                    CueState state;
                    if (CueStates.TryGetValue(chargeBar, out state))
                    {
                        RestorePulse(chargeBar, state);
                        state.Triggered = false;
                        state.TriggeredAt = 0f;
                    }
                }
            }
        }

        private static void RestorePulse(
            CurseChargeBar chargeBar,
            CueState state)
        {
            if (chargeBar.AimingRecticule != null)
            {
                if (state.HasBaseScale)
                {
                    chargeBar.AimingRecticule.transform.localScale =
                        state.BaseScale;
                }
            }

            if (chargeBar.ProjectileChargeTarget != null &&
                state.PulseApplied)
            {
                chargeBar.ProjectileChargeTarget.color =
                    state.TargetColor;
            }

            state.PulseApplied = false;
            state.HasBaseScale = false;
        }

        private static PlayerFarming FindPlayer(
            CurseChargeBar chargeBar)
        {
            foreach (var player in PlayerFarming.players)
            {
                if (player != null &&
                    player.HeavyChargeBars != null &&
                    player.HeavyChargeBars.Contains(chargeBar))
                {
                    return player;
                }
            }

            return null;
        }

        private static bool IsFullChargeContext(PlayerFarming player)
        {
            var weapon = player.playerWeapon;
            var weaponInfo = player.CurrentWeaponInfo;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return weapon != null &&
                   weapon.DoingHeavyAttack &&
                   player.state != null &&
                   player.state.CURRENT_STATE ==
                       StateMachine.State.ChargingHeavyAttack &&
                   weaponData != null &&
                   weaponData.PrimaryEquipmentType ==
                       EquipmentType.Blunderbuss;
        }
    }

    [HarmonyPatch(
        typeof(CurseChargeBar),
        nameof(CurseChargeBar.ShowProjectileCharge))]
    internal static class BlunderbussFullChargeCueResetPatch
    {
        [HarmonyPrefix]
        private static void Prefix(CurseChargeBar __instance)
        {
            BlunderbussFullChargeCue.Reset(__instance);
        }
    }

    [HarmonyPatch(
        typeof(CurseChargeBar),
        nameof(CurseChargeBar.SetAimingRecticuleScaleAndRotation))]
    internal static class BlunderbussFullChargeCueVisualPatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            CurseChargeBar __instance,
            Vector3 scale)
        {
            BlunderbussFullChargeCue.Apply(__instance, scale);
        }
    }
}
