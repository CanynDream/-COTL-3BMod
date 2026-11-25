using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyNecromancerChargeSummonMechanic
    {
        internal const string TargetName = "Enemy Necromancer";
        internal const int TopUpThreshold = 2;
        internal const int MaximumMinions = 4;
        internal const float DesiredMoveForce = 3000f;

        private static readonly MethodInfo GetAliveMinionsMethod =
            AccessTools.Method(
                typeof(EnemyNecromancer),
                "GetAliveMinions");

        private static readonly MethodInfo DoSummonMethod =
            AccessTools.Method(
                typeof(EnemyNecromancer),
                "DoSummon");

        private static readonly MethodInfo DoCloseCombatAttackMethod =
            AccessTools.Method(
                typeof(EnemyNecromancer),
                "DoCloseCombatAttack");

        private static readonly FieldInfo LoadedMinionAssetField =
            AccessTools.Field(
                typeof(EnemyNecromancer),
                "loadedMinionAsset");

        private static readonly List<EnemyNecromancerEnhancementObserver>
            ActiveObservers =
                new List<EnemyNecromancerEnhancementObserver>(4);

        private static bool initialized;
        private static bool shuttingDown;

        internal static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            Trace(
                "sequence 42 armed: moveForce=3000, " +
                "native melee after charge, " +
                $"top-up below {TopUpThreshold} to {MaximumMinions}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                ArmAll("blood battle enabled");
                return;
            }

            RestoreAll("blood battle disabled");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            initialized = false;
            Trace("sequence 42 disabled.");
        }

        private static void ArmAll(string reason)
        {
            if (!IsEnabled)
            {
                return;
            }

            for (var index = ActiveObservers.Count - 1;
                 index >= 0;
                 index--)
            {
                var observer = ActiveObservers[index];
                if (observer == null)
                {
                    ActiveObservers.RemoveAt(index);
                    continue;
                }

                observer.Arm(reason);
            }
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveObservers.Count - 1;
                 index >= 0;
                 index--)
            {
                var observer = ActiveObservers[index];
                if (observer == null)
                {
                    ActiveObservers.RemoveAt(index);
                    continue;
                }

                observer.Restore(reason);
            }
        }

        private static void Arm(
            EnemyNecromancer enemy,
            string reason)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var observer =
                enemy.GetComponent<EnemyNecromancerEnhancementObserver>();
            if (observer == null)
            {
                observer =
                    enemy.gameObject
                        .AddComponent<EnemyNecromancerEnhancementObserver>();
            }

            if (observer == null)
            {
                Trace(
                    "could not attach observer: " +
                    $"object={enemy.GetInstanceID()}.");
                return;
            }

            if (!ActiveObservers.Contains(observer))
            {
                ActiveObservers.Add(observer);
            }

            observer.Configure(enemy);
            if (IsEnabled)
            {
                observer.Arm(reason);
            }
        }

        private static void Restore(
            EnemyNecromancer enemy,
            string reason)
        {
            for (var index = ActiveObservers.Count - 1;
                 index >= 0;
                 index--)
            {
                var observer = ActiveObservers[index];
                if (observer == null)
                {
                    ActiveObservers.RemoveAt(index);
                    continue;
                }

                if (observer.Enemy != enemy)
                {
                    continue;
                }

                observer.Restore(reason);
                return;
            }
        }

        internal static void Unregister(
            EnemyNecromancerEnhancementObserver observer)
        {
            ActiveObservers.Remove(observer);
        }

        internal static bool IsTarget(EnemyNecromancer enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        internal static int GetAliveMinions(EnemyNecromancer enemy)
        {
            if (enemy == null ||
                GetAliveMinionsMethod == null)
            {
                return 0;
            }

            try
            {
                return (int)GetAliveMinionsMethod.Invoke(
                    enemy,
                    null);
            }
            catch (Exception exception)
            {
                Trace(
                    "GetAliveMinions failed: " +
                    $"{exception.GetType().Name}: " +
                    exception.Message);
                return 0;
            }
        }

        internal static bool HasLoadedMinionAsset(
            EnemyNecromancer enemy)
        {
            if (enemy == null ||
                LoadedMinionAssetField == null)
            {
                return true;
            }

            return LoadedMinionAssetField.GetValue(enemy) as GameObject !=
                null;
        }

        internal static IEnumerator CreateNativeSummon(
            EnemyNecromancer enemy)
        {
            return CreateNativeCoroutine(
                enemy,
                DoSummonMethod,
                "DoSummon");
        }

        internal static IEnumerator CreateNativeMelee(
            EnemyNecromancer enemy)
        {
            return CreateNativeCoroutine(
                enemy,
                DoCloseCombatAttackMethod,
                "DoCloseCombatAttack");
        }

        private static IEnumerator CreateNativeCoroutine(
            EnemyNecromancer enemy,
            MethodInfo method,
            string methodName)
        {
            if (enemy == null ||
                method == null)
            {
                Trace(
                    $"could not create native {methodName}: " +
                    $"enemy={(enemy != null)}, method={(method != null)}.");
                return null;
            }

            try
            {
                return method.Invoke(enemy, null) as IEnumerator;
            }
            catch (Exception exception)
            {
                Trace(
                    $"native {methodName} invocation failed: " +
                    $"{exception.GetType().Name}: " +
                    exception.Message);
                return null;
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

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return StripSpawnIndexSuffix(name);
        }

        private static string StripSpawnIndexSuffix(string name)
        {
            if (!name.EndsWith(")", StringComparison.Ordinal))
            {
                return name;
            }

            var openParenthesis = name.LastIndexOf(
                " (",
                StringComparison.Ordinal);
            if (openParenthesis < 0)
            {
                return name;
            }

            var slash = name.IndexOf(
                '/',
                openParenthesis + 2);
            if (slash < 0 ||
                slash >= name.Length - 1)
            {
                return name;
            }

            if (!int.TryParse(
                    name.Substring(
                        openParenthesis + 2,
                        slash - openParenthesis - 2),
                    out _) ||
                !int.TryParse(
                    name.Substring(
                        slash + 1,
                        name.Length - slash - 2),
                    out _))
            {
                return name;
            }

            return name
                .Substring(0, openParenthesis)
                .TrimEnd();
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
                        "3b90.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B90.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyNecromancer),
            "OnEnable")]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyNecromancer __instance)
            {
                Arm(__instance, "enabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyNecromancer),
            "OnDisable")]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyNecromancer __instance)
            {
                Restore(__instance, "disabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyNecromancer),
            "OnDie")]
        private static class OnDiePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyNecromancer __instance)
            {
                Restore(__instance, "died");
            }
        }

        [HarmonyPatch(
            typeof(EnemyNecromancer),
            "DoSummon")]
        private static class DoSummonPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyNecromancer __instance)
            {
                var observer =
                    __instance.GetComponent<
                        EnemyNecromancerEnhancementObserver>();
                if (observer != null)
                {
                    observer.NativeDoSummonCreated();
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyNecromancer),
            "DoThrowMinionsAttack")]
        private static class DoThrowMinionsAttackPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyNecromancer __instance)
            {
                var observer =
                    __instance.GetComponent<
                        EnemyNecromancerEnhancementObserver>();
                if (observer != null)
                {
                    observer.NativeThrowCreated();
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyNecromancer),
            "KillAllMinions")]
        private static class KillAllMinionsPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyNecromancer __instance)
            {
                var observer =
                    __instance.GetComponent<
                        EnemyNecromancerEnhancementObserver>();
                return observer == null ||
                    !observer.ConsumeTopUpClearSuppression();
            }
        }
    }

    internal sealed class EnemyNecromancerEnhancementObserver :
        MonoBehaviour
    {
        private EnemyNecromancer enemy;
        private float originalMoveForce;
        private int originalMeleeAttackCount;
        private int originalNumToSpawn;
        private bool capturedOriginals;
        private bool armed;
        private bool chargeObserved;
        private bool meleeInProgress;
        private bool summonInProgress;
        private bool mechanicTopUp;
        private bool suppressNextMinionClear;
        private bool forcedMeleeNeedsNativeCycle;
        private bool nativeCycleWaitLogged;
        private int expectedAliveMinions;
        private float summonDeadline;
        private float nextTopUpAllowedAt;
        private float chargeStartedAt;
        private float meleeStartedAt;
        private float nextAssetMissingLogAt;

        internal EnemyNecromancer Enemy => enemy;

        internal void Configure(EnemyNecromancer necromancer)
        {
            enemy = necromancer;
        }

        internal void Arm(string reason)
        {
            if (enemy == null)
            {
                enemy = GetComponent<EnemyNecromancer>();
            }

            if (enemy == null ||
                !EnemyNecromancerChargeSummonMechanic.IsTarget(enemy) ||
                !EnemyNecromancerChargeSummonMechanic.IsEnabled)
            {
                return;
            }

            CaptureOriginals();
            armed = true;
            enemy.MoveForce =
                EnemyNecromancerChargeSummonMechanic
                    .DesiredMoveForce;

            EnemyNecromancerChargeSummonMechanic.Trace(
                "observer armed: " +
                $"object={enemy.GetInstanceID()}, " +
                $"name={enemy.name}, " +
                $"moveForce={originalMoveForce:F2}->" +
                $"{enemy.MoveForce:F2}, " +
                $"meleeCount={originalMeleeAttackCount}, " +
                $"numToSpawn={originalNumToSpawn}, " +
                $"reason={reason}.");
        }

        internal void Restore(string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var hadChanges =
                armed ||
                meleeInProgress ||
                summonInProgress ||
                suppressNextMinionClear;
            if (!hadChanges)
            {
                return;
            }

            if (capturedOriginals)
            {
                enemy.MoveForce = originalMoveForce;
                enemy.MeleeAttackCount = originalMeleeAttackCount;
                enemy.NumToSpawn = originalNumToSpawn;
            }

            armed = false;
            chargeObserved = false;
            meleeInProgress = false;
            summonInProgress = false;
            mechanicTopUp = false;
            suppressNextMinionClear = false;
            forcedMeleeNeedsNativeCycle = false;
            nativeCycleWaitLogged = false;
            expectedAliveMinions = 0;

            EnemyNecromancerChargeSummonMechanic.Trace(
                "observer restored: " +
                $"object={enemy.GetInstanceID()}, " +
                $"moveForce={enemy.MoveForce:F2}, " +
                $"meleeCount={enemy.MeleeAttackCount}, " +
                $"numToSpawn={enemy.NumToSpawn}, " +
                $"reason={reason}.");
        }

        internal void NativeDoSummonCreated()
        {
            if (!armed ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                return;
            }

            ReleaseForcedMeleeCycle("native DoSummon");
            if (summonInProgress)
            {
                return;
            }

            BeginSummonObservation(
                false,
                EnemyNecromancerChargeSummonMechanic.MaximumMinions,
                "native DoSummon");
        }

        internal void NativeThrowCreated()
        {
            if (!armed ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                return;
            }

            ReleaseForcedMeleeCycle("native DoThrowMinionsAttack");
        }

        internal bool ConsumeTopUpClearSuppression()
        {
            if (!suppressNextMinionClear)
            {
                return false;
            }

            if (!armed ||
                !mechanicTopUp ||
                !summonInProgress ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                suppressNextMinionClear = false;
                return false;
            }

            suppressNextMinionClear = false;
            EnemyNecromancerChargeSummonMechanic.Trace(
                "native minion clear suppressed for top-up: " +
                $"object={enemy.GetInstanceID()}, " +
                $"spawnTarget={expectedAliveMinions}.");
            return true;
        }

        private void Awake()
        {
            enemy = GetComponent<EnemyNecromancer>();
        }

        private void Update()
        {
            if (enemy == null)
            {
                enemy = GetComponent<EnemyNecromancer>();
            }

            if (enemy == null ||
                !EnemyNecromancerChargeSummonMechanic.IsTarget(enemy))
            {
                return;
            }

            if (!EnemyNecromancerChargeSummonMechanic.IsEnabled)
            {
                Restore("feature disabled");
                return;
            }

            if (!armed)
            {
                Arm("runtime re-arm");
            }

            if (!armed ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                enemy.health.IsCharmed)
            {
                if (summonInProgress)
                {
                    CompleteSummon("interrupted or charmed");
                }
                if (meleeInProgress)
                {
                    CompleteMelee(
                        "interrupted or charmed",
                        false);
                }
                return;
            }

            ObserveMeleeCompletion();
            ObserveChargeCompletion();
            ObserveSummonCompletion();

            if (!meleeInProgress &&
                !summonInProgress)
            {
                TryStartTopUp();
            }
        }

        private void OnDestroy()
        {
            Restore("observer destroyed");
            EnemyNecromancerChargeSummonMechanic.Unregister(this);
        }

        private void CaptureOriginals()
        {
            if (capturedOriginals ||
                enemy == null)
            {
                return;
            }

            originalMoveForce = enemy.MoveForce;
            originalMeleeAttackCount = enemy.MeleeAttackCount;
            originalNumToSpawn = enemy.NumToSpawn;
            capturedOriginals = true;
        }

        private void ObserveChargeCompletion()
        {
            if (enemy.state == null)
            {
                return;
            }

            var state = enemy.state.CURRENT_STATE;
            if (state == StateMachine.State.Moving)
            {
                if (!chargeObserved)
                {
                    chargeObserved = true;
                    chargeStartedAt = Time.time;
                    EnemyNecromancerChargeSummonMechanic.Trace(
                        "charge started: " +
                        $"object={enemy.GetInstanceID()}, " +
                        $"moveForce={enemy.MoveForce:F2}.");
                }
                return;
            }

            if (!chargeObserved ||
                state != StateMachine.State.Idle)
            {
                return;
            }

            chargeObserved = false;
            var duration =
                Mathf.Max(0f, Time.time - chargeStartedAt);

            if (forcedMeleeNeedsNativeCycle)
            {
                if (!nativeCycleWaitLogged)
                {
                    nativeCycleWaitLogged = true;
                    EnemyNecromancerChargeSummonMechanic.Trace(
                        "post-melee charge released to native cycle: " +
                        $"object={enemy.GetInstanceID()}, " +
                        $"chargeDuration={duration:F3}s.");
                }
                return;
            }

            StartNativeMelee(duration);
        }

        private void StartNativeMelee(float chargeDuration)
        {
            if (!armed ||
                meleeInProgress ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                enemy.health.IsCharmed)
            {
                return;
            }

            enemy.StopAllCoroutines();
            enemy.MeleeAttackCount = 1;
            var nativeMelee =
                EnemyNecromancerChargeSummonMechanic
                    .CreateNativeMelee(enemy);
            if (nativeMelee == null)
            {
                enemy.MeleeAttackCount =
                    originalMeleeAttackCount;
                EnemyNecromancerChargeSummonMechanic.Trace(
                    "native melee unavailable after charge: " +
                    $"object={enemy.GetInstanceID()}.");
                return;
            }

            meleeInProgress = true;
            meleeStartedAt = Time.time;
            enemy.StartCoroutine(nativeMelee);
            EnemyNecromancerChargeSummonMechanic.Trace(
                "native melee started after charge: " +
                $"object={enemy.GetInstanceID()}, " +
                $"chargeDuration={chargeDuration:F3}s, " +
                $"meleeCount={enemy.MeleeAttackCount}.");
        }

        private void ObserveMeleeCompletion()
        {
            if (!meleeInProgress)
            {
                return;
            }

            if (enemy.state != null &&
                enemy.state.CURRENT_STATE ==
                StateMachine.State.Attacking)
            {
                return;
            }

            CompleteMelee(
                "native attack finished",
                true);
        }

        private void CompleteMelee(
            string reason,
            bool waitForNativeCycle)
        {
            if (!meleeInProgress)
            {
                return;
            }

            meleeInProgress = false;
            forcedMeleeNeedsNativeCycle =
                waitForNativeCycle;
            nativeCycleWaitLogged = false;
            if (enemy != null &&
                capturedOriginals)
            {
                enemy.MeleeAttackCount =
                    originalMeleeAttackCount;
            }

            EnemyNecromancerChargeSummonMechanic.Trace(
                "forced melee completed: " +
                $"object={(enemy != null ? enemy.GetInstanceID() : 0)}, " +
                $"elapsed={(enemy != null ? Mathf.Max(0f, Time.time - meleeStartedAt) : 0f):F3}s, " +
                $"reason={reason}.");
        }

        private void ReleaseForcedMeleeCycle(string reason)
        {
            if (!forcedMeleeNeedsNativeCycle)
            {
                return;
            }

            forcedMeleeNeedsNativeCycle = false;
            nativeCycleWaitLogged = false;
            EnemyNecromancerChargeSummonMechanic.Trace(
                "forced melee cycle released: " +
                $"object={enemy.GetInstanceID()}, " +
                $"reason={reason}.");
        }

        private void TryStartTopUp()
        {
            if (enemy.state == null ||
                enemy.state.CURRENT_STATE != StateMachine.State.Idle ||
                Time.unscaledTime < nextTopUpAllowedAt)
            {
                return;
            }

            var alive =
                EnemyNecromancerChargeSummonMechanic
                    .GetAliveMinions(enemy);
            if (alive >=
                EnemyNecromancerChargeSummonMechanic.TopUpThreshold)
            {
                return;
            }

            if (!EnemyNecromancerChargeSummonMechanic
                    .HasLoadedMinionAsset(enemy))
            {
                if (Time.unscaledTime >= nextAssetMissingLogAt)
                {
                    nextAssetMissingLogAt =
                        Time.unscaledTime + 2f;
                    EnemyNecromancerChargeSummonMechanic.Trace(
                        "top-up waiting for minion asset: " +
                        $"object={enemy.GetInstanceID()}, " +
                        $"alive={alive}.");
                }
                return;
            }

            var missing =
                EnemyNecromancerChargeSummonMechanic.MaximumMinions -
                alive;
            if (missing <= 0)
            {
                return;
            }

            enemy.StopAllCoroutines();
            originalNumToSpawn = enemy.NumToSpawn;
            enemy.NumToSpawn = missing;
            mechanicTopUp = true;
            suppressNextMinionClear = true;
            summonInProgress = true;
            expectedAliveMinions =
                EnemyNecromancerChargeSummonMechanic.MaximumMinions;
            summonDeadline = Time.unscaledTime + 4f;

            var nativeSummon =
                EnemyNecromancerChargeSummonMechanic
                    .CreateNativeSummon(enemy);
            if (nativeSummon == null)
            {
                CompleteSummon("native summon unavailable");
                return;
            }

            enemy.StartCoroutine(nativeSummon);
            EnemyNecromancerChargeSummonMechanic.Trace(
                "top-up summon started: " +
                $"object={enemy.GetInstanceID()}, " +
                $"alive={alive}, " +
                $"missing={missing}, " +
                $"target={expectedAliveMinions}, " +
                $"numToSpawn={enemy.NumToSpawn}.");
        }

        private void ObserveSummonCompletion()
        {
            if (!summonInProgress ||
                enemy == null)
            {
                return;
            }

            var alive =
                EnemyNecromancerChargeSummonMechanic
                    .GetAliveMinions(enemy);
            if (alive >= expectedAliveMinions)
            {
                CompleteSummon(
                    $"target reached alive={alive}");
                return;
            }

            if (Time.unscaledTime < summonDeadline)
            {
                return;
            }

            CompleteSummon(
                $"deadline alive={alive}");
        }

        private void BeginSummonObservation(
            bool fromMechanic,
            int expected,
            string reason)
        {
            if (!capturedOriginals)
            {
                CaptureOriginals();
            }

            summonInProgress = true;
            mechanicTopUp = fromMechanic;
            expectedAliveMinions = expected;
            summonDeadline = Time.unscaledTime + 4f;

            EnemyNecromancerChargeSummonMechanic.Trace(
                "summon observation started: " +
                $"object={enemy.GetInstanceID()}, " +
                $"fromMechanic={fromMechanic}, " +
                $"target={expected}, " +
                $"reason={reason}.");
        }

        private void CompleteSummon(string reason)
        {
            if (!summonInProgress)
            {
                return;
            }

            var alive =
                enemy != null
                    ? EnemyNecromancerChargeSummonMechanic
                        .GetAliveMinions(enemy)
                    : 0;

            if (enemy != null &&
                capturedOriginals)
            {
                enemy.NumToSpawn = originalNumToSpawn;
            }

            summonInProgress = false;
            mechanicTopUp = false;
            suppressNextMinionClear = false;
            expectedAliveMinions = 0;
            nextTopUpAllowedAt =
                Time.unscaledTime + 0.5f;

            EnemyNecromancerChargeSummonMechanic.Trace(
                "summon observation completed: " +
                $"object={(enemy != null ? enemy.GetInstanceID() : 0)}, " +
                $"alive={alive}, " +
                $"numToSpawn={(enemy != null ? enemy.NumToSpawn : 0)}, " +
                $"reason={reason}.");
        }
    }
}
