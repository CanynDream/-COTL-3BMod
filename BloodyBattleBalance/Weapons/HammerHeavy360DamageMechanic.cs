using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class HammerHeavy360DamageMechanic
    {
        private const float DurationPaddingSeconds = 0.03f;

        private sealed class DamageWindow
        {
            internal PlayerFarming Player;
            internal Swipe Swipe;
            internal float Radius;
        }

        private static readonly Dictionary<PlayerFarming, DamageWindow>
            ActiveWindows =
                new Dictionary<PlayerFarming, DamageWindow>();

        private static bool IsEnabled =>
            GameModes.BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B50.0] Hammer heavy 360-degree damage armed: " +
                "radius=native, duration=until speed bonus reaches zero.");
        }

        internal static void MaintainForPlayer(
            PlayerFarming player,
            bool windowActive)
        {
            if (player == null)
            {
                return;
            }

            DamageWindow window;
            if (!windowActive ||
                !IsEnabled ||
                !ActiveWindows.TryGetValue(player, out window) ||
                window.Swipe == null ||
                !window.Swipe.gameObject.activeInHierarchy)
            {
                ExpireWindow(player, windowActive
                    ? "swipe unavailable"
                    : "speed bonus reached zero");
            }
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                return;
            }

            var players = new List<PlayerFarming>(ActiveWindows.Keys);
            foreach (var player in players)
            {
                ExpireWindow(player, "difficulty disabled");
            }
        }

        private static bool IsHammerHeavySwipe(
            Health origin,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags,
            out PlayerFarming player,
            out PlayerWeapon weapon)
        {
            player = null;
            weapon = null;
            if (!IsEnabled ||
                origin == null ||
                attackType != Health.AttackTypes.Heavy ||
                !attackFlags.HasFlag(Health.AttackFlags.Penetration))
            {
                return false;
            }

            weapon = origin.GetComponent<PlayerWeapon>();
            player = weapon != null ? weapon.playerFarming : null;
            var weaponInfo = player != null
                ? player.CurrentWeaponInfo
                : null;
            var weaponData = weaponInfo != null
                ? weaponInfo.WeaponData
                : null;
            return player != null &&
                   weapon.DoingHeavyAttack &&
                   weaponData != null &&
                   weaponData.PrimaryEquipmentType ==
                       EquipmentType.Hammer;
        }

        private static void PrepareSwipeDuration(
            Swipe swipe,
            Health origin,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            PlayerFarming player;
            PlayerWeapon weapon;
            if (!IsHammerHeavySwipe(
                    origin,
                    attackType,
                    attackFlags,
                    out player,
                    out weapon))
            {
                return;
            }

            var remaining =
                HammerHeavyMovementMechanic.GetRemainingDamageWindow(
                    player.playerController);
            swipe.Duration = Mathf.Max(
                swipe.Duration,
                remaining + DurationPaddingSeconds);
        }

        private static void ConfigureSwipe(
            Swipe swipe,
            Health origin,
            float radius,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            PlayerFarming player;
            PlayerWeapon weapon;
            if (swipe == null ||
                !IsHammerHeavySwipe(
                    origin,
                    attackType,
                    attackFlags,
                    out player,
                    out weapon))
            {
                return;
            }

            var circle =
                swipe.damageCollider as CircleCollider2D;
            if (circle == null)
            {
                if (swipe.damageCollider != null)
                {
                    swipe.damageCollider.enabled = false;
                }
                circle =
                    swipe.gameObject.AddComponent<CircleCollider2D>();
                swipe.damageCollider = circle;
            }

            var localPlayerPosition =
                swipe.transform.InverseTransformPoint(
                    player.transform.position);
            circle.radius = radius;
            circle.offset = new Vector2(
                localPlayerPosition.x,
                localPlayerPosition.y);
            circle.isTrigger = true;
            circle.enabled = true;

            ExpireWindow(player, "replaced by new hammer swing");
            ActiveWindows[player] = new DamageWindow
            {
                Player = player,
                Swipe = swipe,
                Radius = radius
            };
            Plugin.DebugLog(
                "[3B50.0] Hammer heavy 360 damage active: " +
                $"player={player.name}, radius={radius:F3}, " +
                $"duration={swipe.Duration:F3}s.");
        }

        private static void ExpireWindow(
            PlayerFarming player,
            string reason)
        {
            if (player == null)
            {
                return;
            }

            DamageWindow window;
            if (!ActiveWindows.TryGetValue(player, out window))
            {
                return;
            }
            ActiveWindows.Remove(player);

            if (window.Swipe == null)
            {
                return;
            }

            if (window.Swipe.damageCollider != null)
            {
                window.Swipe.damageCollider.enabled = false;
            }
            window.Swipe.gameObject.SetActive(false);
            Object.Destroy(window.Swipe.gameObject);
            Plugin.DebugLog(
                "[3B50.0] Hammer heavy 360 damage ended: " +
                $"player={player.name}, reason={reason}, " +
                $"radius={window.Radius:F3}.");
        }

        [HarmonyPatch(typeof(Swipe), nameof(Swipe.Init))]
        private static class SwipeInitPatch
        {
            private static void Prefix(
                Swipe __instance,
                Health Origin,
                Health.AttackTypes AttackType,
                Health.AttackFlags AttackFlags)
            {
                PrepareSwipeDuration(
                    __instance,
                    Origin,
                    AttackType,
                    AttackFlags);
            }

            private static void Postfix(
                Swipe __instance,
                Health Origin,
                float Radius,
                Health.AttackTypes AttackType,
                Health.AttackFlags AttackFlags)
            {
                ConfigureSwipe(
                    __instance,
                    Origin,
                    Radius,
                    AttackType,
                    AttackFlags);
            }
        }
    }
}
