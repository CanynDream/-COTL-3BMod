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
    internal static class EnemyOoglerTeleportAttackMechanic
    {
        private const string TargetName = "Enemy Oogler";
        internal const float TeleportIntervalSeconds = 4.3f;
        private const float TeleportLeadSafetySeconds = 0.15f;
        private const float DefaultBellCastSeconds = 1f;

        private delegate IEnumerator InstanceEnumerator(
            EnemyOogler enemy);

        private delegate IEnumerator TeleportEnumerator(
            EnemyOogler enemy,
            Vector3 destination);

        private delegate Vector3 PointGetter(
            EnemyOogler enemy);

        private sealed class OoglerState
        {
            internal bool DefensiveAttackCaptured;
            internal bool OriginalDefensiveAttack;
            internal bool NativeSummonGateBlockedLogged;
            internal bool FervourDropSuppressedLogged;
            internal bool FervourOnHitSuppressedLogged;
            internal int PreAttackCount;
            internal int TeleportCount;

            internal void ResetOnEnable()
            {
                DefensiveAttackCaptured = false;
                OriginalDefensiveAttack = false;
                NativeSummonGateBlockedLogged = false;
                PreAttackCount = 0;
                TeleportCount = 0;
            }
        }

        private static readonly ConditionalWeakTable<
            EnemyOogler,
            OoglerState> States =
                new ConditionalWeakTable<
                    EnemyOogler,
                    OoglerState>();

        private static readonly List<EnemyOogler> ActiveEnemies =
            new List<EnemyOogler>(8);

        private static readonly FieldInfo TargetObjectField =
            AccessTools.Field(
                typeof(EnemyOogler),
                "TargetObject");

        private static readonly FieldInfo BellCastTimeField =
            AccessTools.Field(
                typeof(EnemyOogler),
                "BellCastTime");

        private static readonly FieldInfo MyStateField =
            AccessTools.Field(
                typeof(EnemyOogler),
                "MyState");

        private static readonly AccessTools.FieldRef<
            EnemyOogler,
            bool> QueuedTeleport =
                AccessTools.FieldRefAccess<
                    EnemyOogler,
                    bool>(
                        "QueuedTeleport");

        private static readonly InstanceEnumerator NativeWaitForTarget =
            CreateEnumeratorDelegate("WaitForTarget");

        private static readonly InstanceEnumerator NativeSpawnClones =
            CreateEnumeratorDelegate("SpawnClones");

        private static readonly PointGetter NativeDistantRandomPoint =
            CreatePointGetter("GetDistantRandomPoint");

        private static readonly TeleportEnumerator NativeTeleport =
            CreateTeleportDelegate(
                "CastTeleportMechanicRoutine");

        private static bool initialized;
        private static bool shuttingDown;

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized =
                TargetObjectField != null &&
                BellCastTimeField != null &&
                MyStateField != null &&
                NativeWaitForTarget != null &&
                NativeSpawnClones != null &&
                NativeDistantRandomPoint != null &&
                NativeTeleport != null;

            Trace(
                "module initialized: " +
                $"initialized={initialized}, " +
                $"interval={TeleportIntervalSeconds:F1}s, " +
                $"waitForTarget={NativeWaitForTarget != null}, " +
                $"spawnClones={NativeSpawnClones != null}, " +
                $"teleport={NativeTeleport != null}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                StopAllDrivers("blood battle disabled");
                for (var index = ActiveEnemies.Count - 1;
                     index >= 0;
                     index--)
                {
                    var enemy = ActiveEnemies[index];
                    if (enemy == null)
                    {
                        ActiveEnemies.RemoveAt(index);
                        continue;
                    }

                    RestoreNativeBehavior(
                        enemy,
                        "blood battle disabled");
                }
                return;
            }

            for (var index = ActiveEnemies.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveEnemies[index];
                if (enemy == null)
                {
                    ActiveEnemies.RemoveAt(index);
                    continue;
                }

                if (!enemy.IsClone)
                {
                    ApplyDefensiveAttackOverride(enemy);
                }
                var driver = EnsureDriver(enemy);
                if (driver != null)
                {
                    driver.BeginDriving(true);
                }
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            StopAllDrivers("plugin shutdown");
            for (var index = ActiveEnemies.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveEnemies[index];
                if (enemy != null)
                {
                    RestoreNativeBehavior(
                        enemy,
                        "plugin shutdown");
                }
            }
            ActiveEnemies.Clear();
            initialized = false;
        }

        internal static bool CanDrive(EnemyOogler enemy)
        {
            return IsEnabled &&
                enemy != null &&
                enemy.gameObject != null &&
                enemy.gameObject.activeInHierarchy &&
                enemy.enabled &&
                !enemy.IsClone &&
                enemy.health != null &&
                enemy.health.HP > 0f &&
                IsTarget(enemy);
        }

        internal static float GetPreAttackLeadSeconds(
            EnemyOogler enemy)
        {
            var bellCast = DefaultBellCastSeconds;
            if (BellCastTimeField != null &&
                enemy != null)
            {
                var raw = BellCastTimeField.GetValue(enemy);
                if (raw != null)
                {
                    bellCast = Convert.ToSingle(raw);
                }
            }

            if (bellCast <= 0f)
            {
                bellCast = DefaultBellCastSeconds;
            }

            return bellCast + TeleportLeadSafetySeconds;
        }

        internal static object GetTarget(
            EnemyOogler enemy)
        {
            return enemy == null
                ? null
                : TargetObjectField.GetValue(enemy);
        }

        internal static IEnumerator RunAttackTeleportCycle(
            EnemyOogler enemy,
            EnemyOoglerTeleportAttackDriver driver)
        {
            var state = GetState(enemy);
            var scheduledTeleportStartTime =
                driver.ScheduledTeleportStartTime;

            enemy.StopAllCoroutines();
            QueuedTeleport(enemy) = false;
            state.PreAttackCount++;
            Trace(
                "pre-teleport native summon started: " +
                $"enemy={enemy.name}, " +
                $"attack={state.PreAttackCount}, " +
                $"scheduledTeleport={scheduledTeleportStartTime:F3}, " +
                $"now={Time.time:F3}.");

            yield return enemy.StartCoroutine(
                NativeSpawnClones(enemy));

            enemy.StopAllCoroutines();
            QueuedTeleport(enemy) = false;

            while (CanDrive(enemy) &&
                   Time.time <
                    driver.ScheduledTeleportStartTime)
            {
                yield return null;
            }

            if (!CanDrive(enemy) ||
                TargetObjectField.GetValue(enemy) == null)
            {
                Trace(
                    "teleport cycle canceled before native teleport: " +
                    $"enemy={enemy.name}, " +
                    $"canDrive={CanDrive(enemy)}, " +
                    $"target={TargetObjectField.GetValue(enemy) != null}.");
                yield break;
            }

            var destination =
                NativeDistantRandomPoint(enemy);
            driver.NotifyTeleportStarting();
            state.TeleportCount++;
            Trace(
                "native teleport scheduled start: " +
                $"enemy={enemy.name}, " +
                $"teleport={state.TeleportCount}, " +
                $"destination={destination}, " +
                $"now={Time.time:F3}.");

            yield return enemy.StartCoroutine(
                NativeTeleport(enemy, destination));

            Trace(
                "native teleport visual completed: " +
                $"enemy={enemy.name}, " +
                $"teleport={state.TeleportCount}, " +
                $"now={Time.time:F3}.");

            yield return null;

            var bellCast = GetPreAttackLeadSeconds(enemy) -
                TeleportLeadSafetySeconds;
            var deadline = Time.time + bellCast + 3f;
            var sawPostAttack = false;
            while (CanDrive(enemy) &&
                   Time.time < deadline)
            {
                var myState = GetMyState(enemy);
                if (myState == 2)
                {
                    sawPostAttack = true;
                }
                else if (sawPostAttack && myState == 0)
                {
                    break;
                }

                yield return null;
            }

            Trace(
                "post-teleport native summon completed: " +
                $"enemy={enemy.name}, " +
                $"teleport={state.TeleportCount}, " +
                $"sawAttack={sawPostAttack}, " +
                $"now={Time.time:F3}.");
        }

        private static OoglerState GetState(
            EnemyOogler enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static bool IsTarget(
            EnemyOogler enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static bool IsOriginalTarget(
            EnemyOogler enemy)
        {
            return IsEnabled &&
                IsTarget(enemy) &&
                !enemy.IsClone;
        }

        internal static bool IsGeneratedShadow(
            EnemyOogler enemy)
        {
            return IsEnabled &&
                IsTarget(enemy) &&
                enemy.IsClone;
        }

        internal static bool IsOriginalTargetForSwap(
            EnemyOogler enemy)
        {
            return IsOriginalTarget(enemy);
        }

        internal static bool IsTeleporting(
            EnemyOogler enemy)
        {
            return enemy != null &&
                GetMyState(enemy) == 1;
        }

        internal static bool IsAttacking(
            EnemyOogler enemy)
        {
            return enemy != null &&
                GetMyState(enemy) == 2;
        }

        internal static void SetMyState(
            EnemyOogler enemy,
            int state)
        {
            if (enemy == null ||
                MyStateField == null)
            {
                return;
            }

            MyStateField.SetValue(
                enemy,
                Enum.ToObject(
                    MyStateField.FieldType,
                    state));
        }

        internal static int GetMyStateForDiagnostics(
            EnemyOogler enemy)
        {
            return enemy == null
                ? -1
                : GetMyState(enemy);
        }

        internal static void SetTarget(
            EnemyOogler enemy,
            GameObject target)
        {
            if (enemy != null)
            {
                TargetObjectField.SetValue(enemy, target);
            }
        }

        internal static IEnumerator
            CreateWaitForTargetRoutine(
                EnemyOogler enemy)
        {
            return NativeWaitForTarget(enemy);
        }

        internal static bool TryPrepareOriginForShadowSwap(
            EnemyOogler enemy,
            string reason)
        {
            if (!IsOriginalTarget(enemy))
            {
                return false;
            }

            var driver =
                enemy.GetComponent<
                    EnemyOoglerTeleportAttackDriver>();
            if (driver == null)
            {
                Trace(
                    "teleport cooldown recalculation rejected: " +
                    $"enemy={enemy.name}, reason={reason}, " +
                    "driver missing.");
                return false;
            }

            var teleporting = IsTeleporting(enemy);
            if (teleporting)
            {
                driver.StopDriving(
                    "shadow hit interrupted native teleport");
                enemy.StopAllCoroutines();
                QueuedTeleport(enemy) = false;
                if (enemy.health != null)
                {
                    enemy.health.invincible = false;
                    enemy.health.SetDrawBurnParticles(true);
                }
                enemy.UsePathing = true;
                enemy.SeperateObject = true;
                enemy.DisableForces = false;
                enemy.ClearPaths();
                if (enemy.rb != null)
                {
                    enemy.rb.velocity = Vector3.zero;
                }
                if (enemy.state != null)
                {
                    enemy.state.CURRENT_STATE =
                        StateMachine.State.Idle;
                }
                SetMyState(enemy, 0);
                if (enemy.Spine != null &&
                    enemy.Spine.AnimationState != null &&
                    !string.IsNullOrEmpty(enemy.idleAnim))
                {
                    enemy.Spine.AnimationState.ClearTrack(0);
                    enemy.Spine.AnimationState.SetAnimation(
                        0,
                        enemy.idleAnim,
                        true);
                }

                Trace(
                    "native teleport interrupted for immediate shadow swap: " +
                    $"enemy={enemy.name}, reason={reason}.");
            }

            driver.RecalculateTeleportCooldown(reason);
            if (teleporting)
            {
                driver.BeginDriving();
            }
            return true;
        }

        private static int GetMyState(
            EnemyOogler enemy)
        {
            var value = MyStateField.GetValue(enemy);
            return value == null
                ? -1
                : Convert.ToInt32(value);
        }

        private static EnemyOoglerTeleportAttackDriver EnsureDriver(
            EnemyOogler enemy)
        {
            if (enemy == null ||
                enemy.gameObject == null)
            {
                return null;
            }

            var driver =
                enemy.GetComponent<
                    EnemyOoglerTeleportAttackDriver>();
            if (driver == null)
            {
                driver = enemy.gameObject
                    .AddComponent<
                        EnemyOoglerTeleportAttackDriver>();
            }

            if (driver == null)
            {
                return null;
            }

            driver.Enemy = enemy;
            driver.enabled = true;
            return driver;
        }

        internal static void ApplyDefensiveAttackOverride(
            EnemyOogler enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.DefensiveAttackCaptured)
            {
                state.OriginalDefensiveAttack =
                    enemy.DefensiveAttack;
                state.DefensiveAttackCaptured = true;
            }
            enemy.DefensiveAttack = false;
        }

        private static void StopAllDrivers(string reason)
        {
            for (var index = ActiveEnemies.Count - 1;
                 index >= 0;
                 index--)
            {
                var enemy = ActiveEnemies[index];
                if (enemy == null)
                {
                    continue;
                }

                var driver =
                    enemy.GetComponent<
                        EnemyOoglerTeleportAttackDriver>();
                if (driver != null)
                {
                    driver.StopDriving(reason);
                }
            }
        }

        private static void RestoreNativeBehavior(
            EnemyOogler enemy,
            string reason)
        {
            if (enemy == null ||
                enemy.gameObject == null)
            {
                return;
            }

            enemy.StopAllCoroutines();
            QueuedTeleport(enemy) = false;

            if (enemy.health != null)
            {
                enemy.health.invincible = false;
            }

            enemy.UsePathing = true;
            enemy.SeperateObject = true;
            enemy.DisableForces = false;
            var state = GetState(enemy);
            if (state.DefensiveAttackCaptured)
            {
                enemy.DefensiveAttack =
                    state.OriginalDefensiveAttack;
                state.DefensiveAttackCaptured = false;
            }
            enemy.ClearPaths();
            if (enemy.rb != null)
            {
                enemy.rb.velocity = Vector3.zero;
            }
            if (enemy.state != null)
            {
                enemy.state.CURRENT_STATE =
                    StateMachine.State.Idle;
            }

            if (enemy.gameObject.activeInHierarchy &&
                enemy.health != null &&
                enemy.health.HP > 0f)
            {
                enemy.StartCoroutine(
                    NativeWaitForTarget(enemy));
            }

            Trace(
                "native behavior restored: " +
                $"enemy={enemy.name}, reason={reason}.");
        }

        private static void OnEnemyEnabled(
            EnemyOogler enemy)
        {
            var target = IsTarget(enemy);
            Trace(
                "OnEnable entered: " +
                $"enemy={enemy.GetInstanceID()}, " +
                $"name={enemy.name}, " +
                $"target={target}, " +
                $"clone={enemy.IsClone}, " +
                $"bloody={BloodyBattleDifficulty.IsEnabled}.");
            if (!target)
            {
                return;
            }

            var state = GetState(enemy);
            state.ResetOnEnable();
            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            if (!IsEnabled ||
                enemy.IsClone)
            {
                return;
            }

            var driver = EnsureDriver(enemy);
            if (driver != null)
            {
                driver.BeginDriving(true);
            }
        }

        private static void OnEnemyDisabled(
            EnemyOogler enemy,
            string reason)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            Trace(
                "OnDisable entered: " +
                $"enemy={enemy.GetInstanceID()}, " +
                $"name={enemy.name}, reason={reason}.");
            var state = GetState(enemy);
            if (state.DefensiveAttackCaptured)
            {
                enemy.DefensiveAttack =
                    state.OriginalDefensiveAttack;
            }
            var driver =
                enemy.GetComponent<
                    EnemyOoglerTeleportAttackDriver>();
            if (driver != null)
            {
                driver.StopDriving(reason);
            }

            ActiveEnemies.Remove(enemy);
            States.Remove(enemy);
        }

        private static void PrepareEnemyHit(
            EnemyOogler enemy)
        {
            if (!IsOriginalTarget(enemy))
            {
                return;
            }

            QueuedTeleport(enemy) = true;
        }

        private static void OnEnemyHit(
            EnemyOogler enemy)
        {
            if (!IsOriginalTarget(enemy))
            {
                return;
            }

            QueuedTeleport(enemy) = false;
            Trace(
                "hit-triggered native teleport suppressed: " +
                $"enemy={enemy.name}, " +
                $"now={Time.time:F3}.");
        }

        private static void RemoveGeneratedShadowFervour(
            DropLootOnDeath drop,
            EnemyOogler shadow)
        {
            if (!IsGeneratedShadow(shadow) ||
                drop.LootToDrop !=
                    InventoryItem.ITEM_TYPE.BLACK_SOUL)
            {
                return;
            }

            drop.LootToDrop =
                InventoryItem.ITEM_TYPE.NONE;
            var state = GetState(shadow);
            if (!state.FervourDropSuppressedLogged)
            {
                state.FervourDropSuppressedLogged = true;
                Trace(
                    "generated shadow death fervour removed: " +
                    $"enemy={shadow.name}.");
            }
        }

        private static bool SuppressGeneratedShadowFervourOnHit(
            Health health)
        {
            var shadow =
                health.GetComponent<EnemyOogler>();
            if (!IsGeneratedShadow(shadow))
            {
                return true;
            }

            var state = GetState(shadow);
            if (!state.FervourOnHitSuppressedLogged)
            {
                state.FervourOnHitSuppressedLogged = true;
                Trace(
                    "generated shadow on-hit fervour suppressed: " +
                    $"enemy={shadow.name}.");
            }
            return false;
        }

        private static string NormalizeTargetName(
            string rawName)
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
                    name = name.Substring(
                        closingBracket + 2);
                }
            }
            else if (name.StartsWith(
                "#",
                StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace > 1 &&
                    int.TryParse(
                        name.Substring(
                            1,
                            firstSpace - 1),
                        out _))
                {
                    name = name.Substring(
                        firstSpace + 1);
                }
            }

            if (name.EndsWith(
                ")",
                StringComparison.Ordinal))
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
                            countText.Substring(
                                0,
                                slash),
                            out _) &&
                        int.TryParse(
                            countText.Substring(
                                slash + 1),
                            out _))
                    {
                        name = name.Substring(
                            0,
                            countStart);
                    }
                }
            }

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(
                CloneSuffix,
                StringComparison.Ordinal))
            {
                name = name
                    .Substring(
                        0,
                        name.Length -
                            CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static InstanceEnumerator
            CreateEnumeratorDelegate(string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemyOogler),
                methodName);
            return method == null
                ? null
                : (InstanceEnumerator)
                    Delegate.CreateDelegate(
                        typeof(InstanceEnumerator),
                        method);
        }

        private static PointGetter CreatePointGetter(
            string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemyOogler),
                methodName);
            return method == null
                ? null
                : (PointGetter)
                    Delegate.CreateDelegate(
                        typeof(PointGetter),
                        method);
        }

        private static TeleportEnumerator
            CreateTeleportDelegate(string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemyOogler),
                methodName,
                new[]
                {
                    typeof(Vector3)
                });
            return method == null
                ? null
                : (TeleportEnumerator)
                    Delegate.CreateDelegate(
                        typeof(TeleportEnumerator),
                        method);
        }

        internal static void Trace(string message)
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
                        "3b84.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyOogler),
            nameof(EnemyOogler.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyOogler __instance)
            {
                OnEnemyEnabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyOogler),
            nameof(EnemyOogler.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyOogler __instance)
            {
                OnEnemyDisabled(
                    __instance,
                    "OnDisable");
            }
        }

        [HarmonyPatch(
            typeof(EnemyOogler),
            nameof(EnemyOogler.OnHit))]
        private static class OnHitPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyOogler __instance)
            {
                PrepareEnemyHit(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyOogler __instance)
            {
                OnEnemyHit(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyOogler),
            nameof(EnemyOogler.CanSpawnClones))]
        private static class CanSpawnClonesPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyOogler __instance)
            {
                if (!IsOriginalTarget(__instance))
                {
                    return true;
                }

                var state = GetState(__instance);
                if (!state.NativeSummonGateBlockedLogged)
                {
                    state.NativeSummonGateBlockedLogged = true;
                    Trace(
                        "native unscheduled summon gate blocked: " +
                        $"enemy={__instance.name}.");
                }
                return false;
            }
        }

        [HarmonyPatch(
            typeof(DropLootOnDeath),
            nameof(DropLootOnDeath.Play))]
        private static class RemoveShadowFervourDropPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                DropLootOnDeath __instance)
            {
                var shadow =
                    __instance.GetComponent<EnemyOogler>();
                if (shadow != null)
                {
                    RemoveGeneratedShadowFervour(
                        __instance,
                        shadow);
                }
            }
        }

        [HarmonyPatch(
            typeof(Health),
            "HandleFervourOnHit")]
        private static class SuppressShadowFervourOnHitPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                Health __instance)
            {
                return SuppressGeneratedShadowFervourOnHit(
                    __instance);
            }
        }
    }

    internal sealed class EnemyOoglerTeleportAttackDriver :
        MonoBehaviour
    {
        private enum CooldownRecalculationStage
        {
            None,
            BeforeTeleport,
            AfterTeleport
        }

        internal EnemyOogler Enemy;

        private Coroutine routine;
        private float scheduledTeleportStartTime;
        private bool teleportStartedThisCycle;
        private CooldownRecalculationStage
            cooldownRecalculationStage;

        internal float ScheduledTeleportStartTime =>
            scheduledTeleportStartTime;

        internal void NotifyTeleportStarting()
        {
            teleportStartedThisCycle = true;
        }

        internal void RecalculateTeleportCooldown(
            string reason)
        {
            scheduledTeleportStartTime =
                Time.time +
                EnemyOoglerTeleportAttackMechanic
                    .TeleportIntervalSeconds;
            cooldownRecalculationStage =
                teleportStartedThisCycle
                    ? CooldownRecalculationStage.AfterTeleport
                    : CooldownRecalculationStage.BeforeTeleport;
            EnemyOoglerTeleportAttackMechanic.Trace(
                "teleport cooldown recalculated: " +
                $"enemy={(Enemy != null ? Enemy.name : "<null>")}, " +
                $"time={scheduledTeleportStartTime:F3}, " +
                $"teleportStarted={teleportStartedThisCycle}, " +
                $"reason={reason}.");
        }

        internal void BeginDriving(bool resetSchedule = false)
        {
            if (Enemy == null ||
                Enemy.gameObject == null)
            {
                EnemyOoglerTeleportAttackMechanic.Trace(
                    "driver start rejected: enemy missing.");
                return;
            }

            EnemyOoglerTeleportAttackMechanic.Trace(
                "driver start requested: " +
                $"enemy={Enemy.name}, " +
                $"hp={(Enemy.health != null ? Enemy.health.HP : -1f):F2}, " +
                $"room={GameManager.RoomActive}, " +
                $"clone={Enemy.IsClone}.");
            StopDriving("begin driving");
            if (resetSchedule)
            {
                scheduledTeleportStartTime = 0f;
            }
            enabled = true;
            routine = StartCoroutine(Run());
        }

        internal void StopDriving(string reason)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            EnemyOoglerTeleportAttackMechanic.Trace(
                "driver stopped: " +
                $"enemy={(Enemy != null ? Enemy.name : "<null>")}, " +
                $"reason={reason}.");
        }

        private IEnumerator Run()
        {
            // SpawnClones marks IsClone only after the pooled OnEnable.
            yield return null;

            if (Enemy == null ||
                Enemy.IsClone)
            {
                EnemyOoglerTeleportAttackMechanic.Trace(
                    "driver rejected generated shadow: " +
                    $"enemy={(Enemy != null ? Enemy.name : "<null>")}, " +
                    $"clone={(Enemy != null && Enemy.IsClone)}.");
                routine = null;
                enabled = false;
                yield break;
            }

            EnemyOoglerTeleportAttackMechanic
                .ApplyDefensiveAttackOverride(Enemy);
            var waitingLogged = false;
            while (Enemy != null)
            {
                if (!EnemyOoglerTeleportAttackMechanic
                    .CanDrive(Enemy))
                {
                    if (!waitingLogged)
                    {
                        waitingLogged = true;
                        var active =
                            Enemy.gameObject != null &&
                            Enemy.gameObject.activeInHierarchy;
                        EnemyOoglerTeleportAttackMechanic.Trace(
                            "driver waiting for runtime readiness: " +
                            $"enemy={Enemy.name}, " +
                            $"hp={(Enemy.health != null ? Enemy.health.HP : -1f):F2}, " +
                            $"active={active}, " +
                            $"enabled={Enemy.enabled}, " +
                            $"room={GameManager.RoomActive}, " +
                            $"clone={Enemy.IsClone}.");
                    }
                    yield return null;
                    continue;
                }

                if (waitingLogged)
                {
                    waitingLogged = false;
                    EnemyOoglerTeleportAttackMechanic.Trace(
                        "driver runtime ready: " +
                        $"enemy={Enemy.name}, " +
                        $"hp={Enemy.health.HP:F2}, " +
                        $"room={GameManager.RoomActive}.");
                }

                if (!GameManager.RoomActive)
                {
                    yield return null;
                    continue;
                }

                var target =
                    EnemyOoglerTeleportAttackMechanic
                        .GetTarget(Enemy);
                if (target == null)
                {
                    yield return null;
                    continue;
                }

                if (Mathf.Approximately(
                    scheduledTeleportStartTime,
                    0f))
                {
                    scheduledTeleportStartTime =
                        Time.time +
                        EnemyOoglerTeleportAttackMechanic
                            .TeleportIntervalSeconds;
                    EnemyOoglerTeleportAttackMechanic.Trace(
                        "first teleport scheduled: " +
                        $"enemy={Enemy.name}, " +
                        $"time={scheduledTeleportStartTime:F3}, " +
                        $"interval=4.3s.");
                }

                var preAttackLead =
                    EnemyOoglerTeleportAttackMechanic
                        .GetPreAttackLeadSeconds(Enemy);
                var preAttackStartTime =
                    scheduledTeleportStartTime -
                    preAttackLead;

                if (Time.time < preAttackStartTime)
                {
                    yield return null;
                    continue;
                }

                teleportStartedThisCycle = false;
                cooldownRecalculationStage =
                    CooldownRecalculationStage.None;
                yield return
                    EnemyOoglerTeleportAttackMechanic
                        .RunAttackTeleportCycle(
                            Enemy,
                            this);

                if (!EnemyOoglerTeleportAttackMechanic
                    .CanDrive(Enemy))
                {
                    break;
                }

                if (cooldownRecalculationStage !=
                    CooldownRecalculationStage.AfterTeleport)
                {
                    scheduledTeleportStartTime +=
                        EnemyOoglerTeleportAttackMechanic
                            .TeleportIntervalSeconds;
                }
                while (scheduledTeleportStartTime <= Time.time)
                {
                    scheduledTeleportStartTime +=
                        EnemyOoglerTeleportAttackMechanic
                            .TeleportIntervalSeconds;
                }
            }

            routine = null;
        }
    }
}
