using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyPatrolWormHitJumpMechanic
    {
        private const string TargetName =
            "Enemy Forest Patrol Worm Variant";

        private sealed class HitState
        {
            internal int NormalHitCount;
            internal int JumpTriggerCount;
        }

        private static readonly ConditionalWeakTable<
            EnemyPatroller,
            HitState> States =
                new ConditionalWeakTable<
                    EnemyPatroller,
                    HitState>();

        private static readonly List<EnemyPatroller> ActiveEnemies =
            new List<EnemyPatroller>(4);

        private static readonly AccessTools.FieldRef<
            EnemyPatroller,
            bool> ApplyingForce =
                AccessTools.FieldRefAccess<
                    EnemyPatroller,
                    bool>(
                        "ApplyingForce");

        private static readonly MethodInfo DiveMoveRoutineMethod =
            AccessTools.Method(
                typeof(EnemyPatroller),
                "DiveMoveRoutine");

        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            if (DiveMoveRoutineMethod == null)
            {
                Debug.LogError(
                    "[3B57.1] EnemyPatroller.DiveMoveRoutine " +
                    "was not found; sequence 94 immediate " +
                    "jump will stay disabled.");
                Trace(
                    "initialization failed: DiveMoveRoutine missing.");
                return;
            }

            Plugin.DebugLog(
                "[3B57.1] Sequence 94 hit-jump armed: " +
                "normalHits=2, heavyHits=1, immediate=true.");
            Trace(
                "module initialized: normalHits=2, " +
                "heavyHits=1, immediate=true.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ClearAll();
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            ClearAll();
            ActiveEnemies.Clear();
        }

        private static HitState GetState(
            EnemyPatroller enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = Path.GetFullPath(
                    Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(
                        directory,
                        "3b57.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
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

        private static bool IsTarget(EnemyPatroller enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static PlayerFarming FindPlayerAttacker(
            GameObject attacker)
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
            if (thrownAxe != null &&
                thrownAxe.playerFarming != null)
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
                    if (player != null)
                    {
                        return player;
                    }
                }
            }

            var projectile =
                attacker.GetComponent<Projectile>();
            if (projectile == null)
            {
                projectile =
                    attacker.GetComponentInParent<Projectile>();
            }
            if (projectile != null &&
                projectile.Owner != null)
            {
                player =
                    projectile.Owner.GetComponent<PlayerFarming>();
                if (player == null)
                {
                    player =
                        projectile.Owner
                            .GetComponentInParent<PlayerFarming>();
                }
                if (player != null)
                {
                    return player;
                }
            }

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
            }

            return player;
        }

        private static bool IsHeavyPlayerAttack(
            PlayerFarming player,
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (attackType == Health.AttackTypes.Heavy)
            {
                return true;
            }

            if (player.playerWeapon != null &&
                player.playerWeapon.DoingHeavyAttack)
            {
                return true;
            }

            return attacker.GetComponentInParent<ThrownAxe>() != null ||
                attacker.GetComponentInParent<ThrownDagger>() != null;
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

        private static bool StartImmediateJump(
            EnemyPatroller enemy,
            HitState state,
            PlayerFarming player,
            Health.AttackTypes attackType,
            string trigger)
        {
            if (DiveMoveRoutineMethod == null ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                return false;
            }

            try
            {
                enemy.StopAllCoroutines();
                ApplyingForce(enemy) = false;
                enemy.DisableForces = false;

                if (enemy.SimpleSpineFlashes != null)
                {
                    foreach (var flash in
                             enemy.SimpleSpineFlashes)
                    {
                        if (flash != null)
                        {
                            flash.FlashFillRed(1f);
                        }
                    }
                }

                if (CameraManager.instance != null)
                {
                    CameraManager.instance
                        .ShakeCameraForDuration(
                            0.6f,
                            0.8f,
                            0.3f,
                            false);
                }

                var routine =
                    DiveMoveRoutineMethod.Invoke(
                        enemy,
                        null) as IEnumerator;
                if (routine == null)
                {
                    Debug.LogError(
                        "[3B57.1] Sequence 94 DiveMoveRoutine " +
                        "returned no coroutine.");
                    return false;
                }

                enemy.StartCoroutine(routine);
                state.JumpTriggerCount++;
                state.NormalHitCount = 0;

                Plugin.DebugLog(
                    "[3B57.1] Sequence 94 immediate jump: " +
                    $"enemy={enemy.name}, trigger={trigger}, " +
                    $"attacker={player.name}, " +
                    $"attackType={attackType}, " +
                    $"triggerCount={state.JumpTriggerCount}.");
                Trace(
                    "immediate jump: " +
                    $"enemy={enemy.name}, trigger={trigger}, " +
                    $"attacker={player.name}, " +
                    $"attackType={attackType}, " +
                    $"triggerCount={state.JumpTriggerCount}.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[3B57.1] Sequence 94 immediate jump " +
                    $"failed: {exception}");
                Trace(
                    "immediate jump failed: " +
                    $"enemy={enemy.name}, " +
                    $"exception={exception.GetType().Name}.");
                return false;
            }
        }

        private static void ClearAll()
        {
            foreach (var enemy in ActiveEnemies)
            {
                if (enemy == null)
                {
                    continue;
                }

                var state = GetState(enemy);
                if (state.NormalHitCount != 0)
                {
                    Trace(
                        "counter cleared: " +
                        $"enemy={enemy.name}, " +
                        $"normalHits={state.NormalHitCount}.");
                }
                state.NormalHitCount = 0;
            }
        }

        [HarmonyPatch(
            typeof(EnemyPatroller),
            nameof(EnemyPatroller.OnHit))]
        private static class HitCounterPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyPatroller __instance,
                GameObject Attacker,
                Health.AttackTypes AttackType)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance) ||
                    __instance.health == null ||
                    __instance.health.HP <= 0f)
                {
                    return true;
                }

                var player =
                    FindPlayerAttacker(Attacker);
                if (player == null)
                {
                    return true;
                }

                var state = GetState(__instance);
                if (IsHeavyPlayerAttack(
                        player,
                        Attacker,
                        AttackType))
                {
                    if (StartImmediateJump(
                            __instance,
                            state,
                            player,
                            AttackType,
                            "heavy"))
                    {
                        return false;
                    }
                    return true;
                }

                if (!IsNormalPlayerAttack(AttackType))
                {
                    return true;
                }

                state.NormalHitCount++;
                Plugin.DebugLog(
                    "[3B57.1] Sequence 94 normal hit counted: " +
                    $"enemy={__instance.name}, " +
                    $"count={state.NormalHitCount}/2, " +
                    $"attacker={player.name}, " +
                    $"attackType={AttackType}.");
                Trace(
                    "normal hit counted: " +
                    $"enemy={__instance.name}, " +
                    $"count={state.NormalHitCount}/2, " +
                    $"attacker={player.name}, " +
                    $"attackType={AttackType}.");

                if (state.NormalHitCount < 2)
                {
                    return true;
                }

                if (StartImmediateJump(
                        __instance,
                        state,
                        player,
                        AttackType,
                        "normalHits"))
                {
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(
            typeof(EnemyPatroller),
            nameof(EnemyPatroller.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyPatroller __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Reset(__instance);
                if (!ActiveEnemies.Contains(__instance))
                {
                    ActiveEnemies.Add(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyPatroller),
            nameof(EnemyPatroller.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyPatroller __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Reset(__instance);
                ActiveEnemies.Remove(__instance);
            }
        }

        private static void Reset(EnemyPatroller enemy)
        {
            var state = GetState(enemy);
            state.NormalHitCount = 0;
            state.JumpTriggerCount = 0;
            ApplyingForce(enemy) = false;
            enemy.DisableForces = false;
        }
    }
}
