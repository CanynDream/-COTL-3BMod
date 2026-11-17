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

        private sealed class ReactionSuppressionState
        {
            internal int Depth;
            internal bool LoggedReactionSuppression;
            internal bool LoggedKnockbackSuppression;
        }

        private static readonly ConditionalWeakTable<
            ThrownDagger,
            HashSet<Health>> AppliedTargets =
                new ConditionalWeakTable<ThrownDagger, HashSet<Health>>();
        private static readonly ConditionalWeakTable<
            UnitObject,
            ReactionSuppressionState> ReactionSuppressions =
                new ConditionalWeakTable<UnitObject, ReactionSuppressionState>();
        private static int hitStopSuppressionDepth;

        internal static bool TryGetPlayerWeapon(
            ThrownDagger dagger,
            out PlayerWeapon weapon,
            out PlayerFarming player)
        {
            weapon = null;
            player = null;
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                dagger == null)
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

            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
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

        internal static bool DealTickDamage(
            Health target,
            float damage,
            GameObject attacker)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                target == null ||
                damage <= 0f ||
                attacker == null)
            {
                return false;
            }

            var unit = target.GetComponentInParent<UnitObject>();
            var state = unit != null
                ? ReactionSuppressions.GetOrCreateValue(unit)
                : null;
            if (state != null)
            {
                if (state.Depth == 0)
                {
                    state.LoggedReactionSuppression = false;
                    state.LoggedKnockbackSuppression = false;
                }
                state.Depth++;
            }

            // These flags cover both normal hit shake and the killing-blow
            // shake inside the synchronous Health.DealDamage call.
            var screenshakeOnHit = target.ScreenshakeOnHit;
            var screenshakeOnDie = target.ScreenshakeOnDie;
            target.ScreenshakeOnHit = false;
            target.ScreenshakeOnDie = false;
            BeginHitStopSuppression();

            try
            {
                return target.DealDamage(
                    damage,
                    attacker,
                    target.transform.position,
                    false,
                    Health.AttackTypes.NoReaction,
                    true,
                    Health.AttackFlags.DoesntChargeRelics);
            }
            finally
            {
                EndHitStopSuppression();

                if (target != null)
                {
                    target.ScreenshakeOnHit = screenshakeOnHit;
                    target.ScreenshakeOnDie = screenshakeOnDie;
                }

                if (unit != null &&
                    ReactionSuppressions.TryGetValue(unit, out state))
                {
                    state.Depth--;
                    if (state.Depth <= 0)
                    {
                        ReactionSuppressions.Remove(unit);
                    }
                }
            }
        }

        internal static bool IsHitStopSuppressed()
        {
            return hitStopSuppressionDepth > 0;
        }

        private static void BeginHitStopSuppression()
        {
            hitStopSuppressionDepth++;
        }

        private static void EndHitStopSuppression()
        {
            if (hitStopSuppressionDepth > 0)
            {
                hitStopSuppressionDepth--;
            }
        }

        internal static bool IsBleedReactionSuppressed(UnitObject unit)
        {
            ReactionSuppressionState state;
            return unit != null &&
                   ReactionSuppressions.TryGetValue(unit, out state) &&
                   state.Depth > 0;
        }

        internal static void LogSuppressedReaction(
            UnitObject unit,
            string source)
        {
            ReactionSuppressionState state;
            if (unit == null ||
                !ReactionSuppressions.TryGetValue(unit, out state) ||
                state.Depth <= 0 ||
                state.LoggedReactionSuppression)
            {
                return;
            }

            state.LoggedReactionSuppression = true;
            Plugin.DebugLog(
                "3BMod dagger bleed suppressed enemy reaction: " +
                $"target={unit.name}, source={source}.");
        }

        internal static void LogSuppressedKnockback(
            UnitObject unit,
            string source)
        {
            ReactionSuppressionState state;
            if (unit == null ||
                !ReactionSuppressions.TryGetValue(unit, out state) ||
                state.Depth <= 0 ||
                state.LoggedKnockbackSuppression)
            {
                return;
            }

            state.LoggedKnockbackSuppression = true;
            Plugin.DebugLog(
                "3BMod dagger bleed suppressed enemy knockback: " +
                $"target={unit.name}, source={source}.");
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
        [HarmonyPriority(Priority.High)]
        private static void Prefix(
            Health __instance,
            GameObject Attacker,
            ref float Damage,
            Health.AttackTypes AttackType,
            out HitState __state)
        {
            __state = null;
            if (__instance == null ||
                Damage <= 0f ||
                AttackType == Health.AttackTypes.NoReaction ||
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

            Plugin.DebugLog(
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

    [HarmonyPatch(typeof(EnemyArcher), nameof(EnemyArcher.OnHitEarly))]
    internal static class DaggerBleedArcherEarlyReactionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            EnemyArcher __instance,
            Health.AttackTypes AttackType)
        {
            if (AttackType != Health.AttackTypes.NoReaction ||
                !DaggerBleedMechanic.IsBleedReactionSuppressed(__instance))
            {
                return true;
            }

            DaggerBleedMechanic.LogSuppressedReaction(
                __instance,
                nameof(EnemyArcher.OnHitEarly));
            return false;
        }
    }

    [HarmonyPatch(typeof(EnemyArcher), nameof(EnemyArcher.OnHit))]
    internal static class DaggerBleedArcherReactionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            EnemyArcher __instance,
            Health.AttackTypes AttackType)
        {
            if (AttackType != Health.AttackTypes.NoReaction ||
                !DaggerBleedMechanic.IsBleedReactionSuppressed(__instance))
            {
                return true;
            }

            DaggerBleedMechanic.LogSuppressedReaction(
                __instance,
                nameof(EnemyArcher.OnHit));
            return false;
        }
    }

    [HarmonyPatch(
        typeof(UnitObject),
        nameof(UnitObject.DoKnockBack),
        new[]
        {
            typeof(GameObject),
            typeof(float),
            typeof(float),
            typeof(bool)
        })]
    internal static class DaggerBleedAttackerKnockbackPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(UnitObject __instance)
        {
            if (!DaggerBleedMechanic.IsBleedReactionSuppressed(__instance))
            {
                return true;
            }

            DaggerBleedMechanic.LogSuppressedKnockback(
                __instance,
                nameof(UnitObject.DoKnockBack) + "(GameObject)");
            return false;
        }
    }

    [HarmonyPatch(
        typeof(UnitObject),
        nameof(UnitObject.DoKnockBack),
        new[]
        {
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(bool)
        })]
    internal static class DaggerBleedDirectionalKnockbackPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(UnitObject __instance)
        {
            if (!DaggerBleedMechanic.IsBleedReactionSuppressed(__instance))
            {
                return true;
            }

            DaggerBleedMechanic.LogSuppressedKnockback(
                __instance,
                nameof(UnitObject.DoKnockBack) + "(float)");
            return false;
        }
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.HitStop))]
    internal static class DaggerBleedHitStopPatch
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            return !DaggerBleedMechanic.IsHitStopSuppressed();
        }
    }
}
