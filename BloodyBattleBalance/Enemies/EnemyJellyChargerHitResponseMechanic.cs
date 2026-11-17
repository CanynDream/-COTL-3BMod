using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyJellyChargerHitResponseMechanic
    {
        private const float FortyEightBounceStrength = 0.35f;
        private const float FortyEightBounceDuration = 0.22f;

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Forest Charger", true },
                { "Enemy Forest Exploding Charger", true }
            };

        private static readonly AccessTools.FieldRef<
            EnemyJellyCharger,
            bool> ChargeAttacking =
                AccessTools.FieldRefAccess<
                    EnemyJellyCharger,
                    bool>("chargeAttacking");

        private static readonly MethodInfo AttackEndMethod =
            AccessTools.Method(
                typeof(EnemyJellyCharger),
                "AttackEnd");

        private static readonly FieldInfo IsHitField =
            AccessTools.Field(
                typeof(EnemyExploder),
                "isHit");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            if (AttackEndMethod == null ||
                IsHitField == null)
            {
                Debug.LogError(
                    "[3B52.1] EnemyJellyCharger hit-response " +
                    "fields were not found; sequence 84/85 " +
                    "responses will be skipped.");
                return;
            }

            Plugin.DebugLog(
                "[3B52.1] Sequence 84/85 charge hit responses " +
                "armed: " +
                "84=interruptAndBounce, 85=immediateExplode, " +
                $"bounce={FortyEightBounceStrength:F2}/" +
                $"{FortyEightBounceDuration:F2}s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                Plugin.DebugLog(
                    "[3B52.1] Charge hit responses disabled.");
            }
        }

        internal static void Shutdown()
        {
            Plugin.DebugLog(
                "[3B52.1] Charge hit responses shut down.");
        }

        private static string NormalizeTargetName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();
            if (name.StartsWith("[", StringComparison.Ordinal))
            {
                var closingBracket = name.IndexOf(
                    "] ",
                    StringComparison.Ordinal);
                if (closingBracket >= 0)
                {
                    name = name.Substring(closingBracket + 2);
                }
            }
            else if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace > 1 &&
                    int.TryParse(
                        name.Substring(1, firstSpace - 1),
                        out _))
                {
                    name = name.Substring(firstSpace + 1);
                }
            }

            if (name.EndsWith(")", StringComparison.Ordinal))
            {
                var countStart = name.LastIndexOf(
                    " (",
                    StringComparison.Ordinal);
                if (countStart >= 0)
                {
                    var countText = name.Substring(
                        countStart + 2,
                        name.Length - countStart - 3);
                    var slash = countText.IndexOf('/');
                    if (slash > 0 &&
                        slash < countText.Length - 1 &&
                        int.TryParse(
                            countText.Substring(0, slash),
                            out _) &&
                        int.TryParse(
                            countText.Substring(slash + 1),
                            out _))
                    {
                        name = name.Substring(0, countStart);
                    }
                }
            }

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static bool IsTarget(
            EnemyJellyCharger enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        private static bool IsFortyEight(
            EnemyJellyCharger enemy)
        {
            return IsTarget(enemy) &&
                NormalizeTargetName(enemy.gameObject.name) ==
                    "Enemy Forest Charger";
        }

        private static PlayerFarming FindPlayerAttacker(
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (attacker == null)
            {
                return null;
            }

            var player =
                attacker.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player =
                    attacker.GetComponentInParent<PlayerFarming>();
            }
            if (player != null)
            {
                return player;
            }

            var thrownAxe =
                attacker.GetComponentInParent<ThrownAxe>();
            if (thrownAxe != null)
            {
                return thrownAxe.playerFarming;
            }

            var thrownDagger =
                attacker.GetComponentInParent<ThrownDagger>();
            if (thrownDagger != null)
            {
                var owner = thrownDagger.GetOwner();
                if (owner != null)
                {
                    player =
                        owner.GetComponent<PlayerFarming>();
                    if (player == null)
                    {
                        player =
                            owner.GetComponentInParent<
                                PlayerFarming>();
                    }
                    return player;
                }
            }

            if (attackType == Health.AttackTypes.Bullet)
            {
                var spellOwner = Health.GetSpellOwner(attacker);
                if (spellOwner != null)
                {
                    player =
                        spellOwner.GetComponent<PlayerFarming>();
                    if (player == null)
                    {
                        player =
                            spellOwner.GetComponentInParent<
                                PlayerFarming>();
                    }
                    if (player != null)
                    {
                        return player;
                    }
                }
            }

            return null;
        }

        private static bool IsPlayerWeaponDamage(
            Health.AttackTypes attackType)
        {
            switch (attackType)
            {
                case Health.AttackTypes.Melee:
                case Health.AttackTypes.Heavy:
                case Health.AttackTypes.Projectile:
                case Health.AttackTypes.Bullet:
                case Health.AttackTypes.NoKnockBack:
                    return true;
                default:
                    return false;
            }
        }

        private static bool ShouldRespond(
            EnemyJellyCharger enemy,
            GameObject attacker,
            Health.AttackTypes attackType,
            out PlayerFarming player)
        {
            player = FindPlayerAttacker(attacker, attackType);
            return IsEnabled &&
                IsTarget(enemy) &&
                ChargeAttacking(enemy) &&
                IsPlayerWeaponDamage(attackType) &&
                player != null;
        }

        private static void ApplyResponse(
            EnemyJellyCharger enemy,
            GameObject attacker,
            Vector3 attackLocation,
            Health.AttackTypes attackType)
        {
            PlayerFarming player;
            if (!ShouldRespond(
                    enemy,
                    attacker,
                    attackType,
                    out player))
            {
                return;
            }

            var previousIsHit =
                (bool)IsHitField.GetValue(enemy);
            if (!IsFortyEight(enemy))
            {
                // EnemyExploder.OnHit marks hit-triggered explosions
                // as player-team. Restore native self-destruct team
                // semantics so a counterattack explosion damages players.
                IsHitField.SetValue(enemy, false);
            }

            try
            {
                AttackEndMethod.Invoke(enemy, null);
            }
            catch (Exception exception)
            {
                IsHitField.SetValue(
                    enemy,
                    previousIsHit);
                Debug.LogError(
                    "[3B52.1] Could not invoke native AttackEnd " +
                    $"for {enemy.name}: {exception}");
                return;
            }

            if (IsFortyEight(enemy))
            {
                enemy.DoKnockBack(
                    player.gameObject,
                    FortyEightBounceStrength,
                    FortyEightBounceDuration,
                    false);
                Plugin.DebugLog(
                    "[3B52.1] Sequence 84 charge interrupted: " +
                    $"enemy={enemy.name}, " +
                    $"attacker={player.name}, " +
                    $"attackType={attackType}, " +
                    $"attackLocation={attackLocation}, " +
                    $"bounce={FortyEightBounceStrength:F2}/" +
                    $"{FortyEightBounceDuration:F2}s.");
                return;
            }

            Plugin.DebugLog(
                "[3B52.1] Sequence 85 charge hit: " +
                $"enemy={enemy.name}, " +
                $"attacker={player.name}, " +
                $"attackType={attackType}, " +
                $"attackLocation={attackLocation}, " +
                "explosionTeam=KillAll, " +
                "immediateExplode=true.");
        }

        [HarmonyPatch(
            typeof(EnemyJellyCharger),
            nameof(EnemyJellyCharger.OnHit))]
        private static class ChargeHitResponsePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJellyCharger __instance,
                GameObject Attacker,
                Vector3 AttackLocation,
                Health.AttackTypes AttackType)
            {
                ApplyResponse(
                    __instance,
                    Attacker,
                    AttackLocation,
                    AttackType);
            }
        }
    }
}
