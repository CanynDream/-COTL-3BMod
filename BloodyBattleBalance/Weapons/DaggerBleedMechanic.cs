using HarmonyLib;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    internal static class DaggerBleedMechanic
    {
        internal const float DirectDamageMultiplier = 0.5f;
        internal const float TickInterval = 0.25f;
        internal const float DebuffDuration = 2.5f;
        internal const float TickDamagePerOriginalDamage = 0.1f;
        internal const int MaximumStacks = 10;

        private static readonly ConditionalWeakTable<
            ThrownDagger,
            HashSet<Health>> AppliedTargets =
                new ConditionalWeakTable<ThrownDagger, HashSet<Health>>();

        internal static bool TryGetPlayerWeapon(
            ThrownDagger dagger,
            out PlayerWeapon weapon,
            out PlayerFarming player)
        {
            weapon = null;
            player = null;
            if (dagger == null)
            {
                return false;
            }

            var owner = dagger.GetOwner();
            weapon = owner != null
                ? owner.GetComponent<PlayerWeapon>()
                : null;
            player = weapon != null ? weapon.playerFarming : null;
            return player != null;
        }

        internal static bool TryMarkProjectileTarget(
            ThrownDagger dagger,
            Health target)
        {
            if (dagger == null || target == null)
            {
                return false;
            }

            var targets = AppliedTargets.GetOrCreateValue(dagger);
            if (targets.Contains(target))
            {
                return false;
            }

            targets.Add(target);
            return true;
        }

        internal static void ApplyStack(
            Health target,
            float originalHeavyDamage,
            PlayerFarming player)
        {
            if (target == null || player == null || originalHeavyDamage <= 0f)
            {
                return;
            }

            var debuff = target.GetComponent<DaggerBleedDebuff>();
            if (debuff == null)
            {
                debuff = target.gameObject.AddComponent<DaggerBleedDebuff>();
                debuff.Initialize(target);
            }

            debuff.AddStack(originalHeavyDamage, player);
        }
    }

    [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
    internal static class DaggerBleedDamagePatch
    {
        private sealed class HitState
        {
            internal ThrownDagger Dagger;
            internal Health Target;
            internal float OriginalDamage;
            internal PlayerFarming Player;
        }

        [HarmonyPrefix]
        private static void Prefix(
            Health __instance,
            GameObject Attacker,
            ref float Damage,
            out HitState __state)
        {
            __state = null;
            if (__instance == null ||
                Damage <= 0f ||
                __instance.team == Health.Team.PlayerTeam ||
                Attacker == null)
            {
                return;
            }

            var dagger = Attacker.GetComponent<ThrownDagger>();
            PlayerWeapon weapon;
            PlayerFarming player;
            if (!DaggerBleedMechanic.TryGetPlayerWeapon(
                    dagger,
                    out weapon,
                    out player))
            {
                return;
            }

            var originalDamage = Damage;
            Damage *= DaggerBleedMechanic.DirectDamageMultiplier;
            __state = new HitState
            {
                Dagger = dagger,
                Target = __instance,
                OriginalDamage = originalDamage,
                Player = player
            };

            Debug.Log(
                "3BMod dagger heavy direct damage halved: " +
                $"target={__instance.name}, original={originalDamage:F2}, " +
                $"applied={Damage:F2}.");
        }

        [HarmonyPostfix]
        private static void Postfix(
            bool __result,
            HitState __state)
        {
            if (!__result ||
                __state == null ||
                !DaggerBleedMechanic.TryMarkProjectileTarget(
                    __state.Dagger,
                    __state.Target))
            {
                return;
            }

            DaggerBleedMechanic.ApplyStack(
                __state.Target,
                __state.OriginalDamage,
                __state.Player);
        }
    }
}
