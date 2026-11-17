using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyScuttleSwiperDashMechanic
    {
        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Forest Scamp", true },
                { "Enemy Forest Scamp - Scout Spawn", true },
                { "Enemy Shadow Scamp", true },
                { "Enemy Forest Chaser Worm", true },
                { "Enemy Forest Chaser Worm Big", true }
            };

        private static readonly ConditionalWeakTable<
            EnemyScuttleSwiper,
            MechanicState> States =
                new ConditionalWeakTable<
                    EnemyScuttleSwiper,
                    MechanicState>();

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(
                typeof(EnemyScuttleSwiper),
                "TargetObject");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B36] EnemyScuttleSwiper dash windup protection armed: " +
                "normal attacks deal damage without interrupting the " +
                "SignPostAttack phase; dash direction refreshes from the " +
                "target position at launch.");
        }

        private static MechanicState GetState(
            EnemyScuttleSwiper enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static string NormalizeTargetName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();

            // Test-room spawns prefix the prefab name with "[index]".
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

            // Test-room batches append " (instance/count)".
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

        internal static bool IsTarget(EnemyScuttleSwiper enemy)
        {
            return enemy != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        private static PlayerFarming FindPlayerAttacker(
            GameObject attacker)
        {
            if (attacker == null)
            {
                return null;
            }

            var player = attacker.GetComponent<PlayerFarming>();
            if (player != null)
            {
                return player;
            }

            player = PlayerFarming.GetPlayerFarmingComponent(attacker);
            if (player != null)
            {
                return player;
            }

            var owner = Health.GetSpellOwner(attacker);
            return owner != null
                ? PlayerFarming.GetPlayerFarmingComponent(owner)
                : null;
        }

        private static bool IsNormalPlayerAttack(
            Health.AttackTypes attackType)
        {
            switch (attackType)
            {
                case Health.AttackTypes.Melee:
                case Health.AttackTypes.Projectile:
                case Health.AttackTypes.Bullet:
                case Health.AttackTypes.NoKnockBack:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsHeavyPlayerAttack(
            PlayerFarming player,
            GameObject attacker)
        {
            var weapon = player.playerWeapon;
            if (weapon != null && weapon.DoingHeavyAttack)
            {
                return true;
            }

            return attacker.GetComponentInParent<ThrownAxe>() != null ||
                attacker.GetComponentInParent<ThrownDagger>() != null;
        }

        private static bool ShouldProtectWindup(
            EnemyScuttleSwiper enemy,
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                enemy.state == null ||
                enemy.state.CURRENT_STATE !=
                    StateMachine.State.SignPostAttack ||
                !IsNormalPlayerAttack(attackType))
            {
                return false;
            }

            var player = FindPlayerAttacker(attacker);
            return player != null &&
                !IsHeavyPlayerAttack(player, attacker);
        }

        internal static void RefreshDashDirection(
            EnemyScuttleSwiper enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy.state == null ||
                TargetObjectField == null)
            {
                return;
            }

            var target = TargetObjectField.GetValue(enemy)
                as GameObject;
            if (target == null)
            {
                return;
            }

            var angle = Utils.GetAngle(
                enemy.transform.position,
                target.transform.position);
            enemy.state.LookAngle = angle;
            enemy.state.facingAngle = angle;
            GetState(enemy).WindupHitLogged = false;

            Plugin.DebugLog(
                "[3B36] ScuttleSwiper dash direction refreshed at launch: " +
                $"enemy={enemy.name}, target={target.name}, " +
                $"angle={angle:F2}.");
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            nameof(EnemyScuttleSwiper.OnEnable))]
        private static class ResetOnEnablePatch
        {
            private static void Postfix(EnemyScuttleSwiper __instance)
            {
                GetState(__instance).WindupHitLogged = false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            nameof(EnemyScuttleSwiper.OnHit))]
        private static class PreserveWindupPatch
        {
            private static void Prefix(
                EnemyScuttleSwiper __instance,
                GameObject Attacker,
                Health.AttackTypes AttackType,
                out bool __state)
            {
                __state = false;
                if (!ShouldProtectWindup(
                        __instance,
                        Attacker,
                        AttackType) ||
                    !__instance.CanBeInterrupted)
                {
                    return;
                }

                __state = true;
                __instance.CanBeInterrupted = false;

                var state = GetState(__instance);
                if (!state.WindupHitLogged)
                {
                    state.WindupHitLogged = true;
                    Plugin.DebugLog(
                        "[3B36] ScuttleSwiper windup sustained through " +
                        $"normal attack: enemy={__instance.name}, " +
                        $"attacker={(Attacker != null ? Attacker.name : "<none>")}, " +
                        $"attackType={AttackType}, disrupt=false.");
                }
            }

            private static Exception Finalizer(
                EnemyScuttleSwiper __instance,
                bool __state,
                Exception __exception)
            {
                if (__state && __instance != null)
                {
                    __instance.CanBeInterrupted = true;
                }

                return __exception;
            }
        }

        [HarmonyPatch]
        private static class ReleaseTimeDirectionPatch
        {
            private static MethodBase TargetMethod()
            {
                Type iteratorType = null;
                foreach (var nestedType in typeof(EnemyScuttleSwiper)
                    .GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic))
                {
                    if (nestedType.Name.StartsWith(
                            "<AttackRoutine>d__",
                            StringComparison.Ordinal))
                    {
                        iteratorType = nestedType;
                        break;
                    }
                }

                return iteratorType != null
                    ? AccessTools.Method(iteratorType, "MoveNext")
                    : null;
            }

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(
                IEnumerable<CodeInstruction> instructions)
            {
                var original = new List<CodeInstruction>(
                    instructions);
                var attackTowardsPlayerField = AccessTools.Field(
                    typeof(EnemyScuttleSwiper),
                    nameof(EnemyScuttleSwiper.AttackTowardsPlayer));
                var refreshMethod = AccessTools.Method(
                    typeof(EnemyScuttleSwiperDashMechanic),
                    nameof(RefreshDashDirection));
                var inserted = false;

                for (var index = 0;
                     index < original.Count;
                     index++)
                {
                    var instruction = original[index];
                    if (instruction.opcode != OpCodes.Ldfld ||
                        !Equals(
                            instruction.operand,
                            attackTowardsPlayerField))
                    {
                        continue;
                    }

                    // The iterator holds the enemy in local 1. Refresh the
                    // aim after the windup loop and immediately before the
                    // native branch selects its dash direction.
                    original.Insert(
                        index,
                        new CodeInstruction(OpCodes.Ldloc_1));
                    original.Insert(
                        index + 1,
                        new CodeInstruction(
                            OpCodes.Call,
                            refreshMethod));
                    inserted = true;
                    break;
                }

                if (!inserted)
                {
                    Debug.LogWarning(
                        "[3B36] Could not locate the ScuttleSwiper " +
                        "AttackRoutine dash-direction branch.");
                }

                return original;
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleSwiper),
            "AttackRoutine")]
        private static class ResetAttackLogPatch
        {
            private static void Postfix(EnemyScuttleSwiper __instance)
            {
                GetState(__instance).WindupHitLogged = false;
            }
        }

        private sealed class MechanicState
        {
            internal bool WindupHitLogged;
        }
    }
}
