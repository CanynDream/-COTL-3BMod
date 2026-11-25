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
    internal static class EnemyJailerAttackWindupSwitchingMechanic
    {
        internal const string TargetName = "Enemy Jailer";
        internal const float WindupMultiplier = 1.5f;
        internal const float AttackSwitchBufferSeconds = 2f;

        private static readonly FieldInfo[] DelayFields =
            CreateAttackFields("_delay");

        private static readonly FieldInfo[] TimeScaleFields =
            CreateAttackFields("_timeScaleMultiplier");

        private static readonly List<EnemyJailerTimingObserver>
            ActiveObservers =
                new List<EnemyJailerTimingObserver>(4);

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
                "sequence 35 armed: all attack windups=150%, " +
                "animation time scales=66.667%, " +
                $"attack switch buffer={AttackSwitchBufferSeconds:F1}s.");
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
            Trace("sequence 35 disabled.");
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
            EnemyJailer enemy,
            string reason)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var observer =
                enemy.GetComponent<EnemyJailerTimingObserver>();
            if (observer == null)
            {
                observer =
                    enemy.gameObject
                        .AddComponent<EnemyJailerTimingObserver>();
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
            EnemyJailer enemy,
            string reason,
            bool resumePendingAttack)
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

                observer.Restore(
                    reason,
                    resumePendingAttack);
                return;
            }
        }

        internal static void Unregister(
            EnemyJailerTimingObserver observer)
        {
            ActiveObservers.Remove(observer);
        }

        internal static bool IsTarget(EnemyJailer enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        internal static bool IsAttackState(
            EnemyJailer.JailerState state)
        {
            return state >= EnemyJailer.JailerState.Attack_0 &&
                state <= EnemyJailer.JailerState.Attack_5;
        }

        internal static FieldInfo GetTimeScaleField(int attackIndex)
        {
            return TimeScaleFields[attackIndex];
        }

        internal static FieldInfo GetDelayField(int attackIndex)
        {
            return DelayFields[attackIndex];
        }

        private static FieldInfo[] CreateAttackFields(string suffix)
        {
            var fields = new FieldInfo[6];
            for (var attackIndex = 0;
                 attackIndex < fields.Length;
                 attackIndex++)
            {
                fields[attackIndex] =
                    AccessTools.Field(
                        typeof(EnemyJailer),
                        $"attack_{attackIndex}{suffix}");
            }
            return fields;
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
                        "3b91.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B91.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyJailer),
            "OnEnable")]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJailer __instance)
            {
                Arm(__instance, "enabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyJailer),
            "OnDisable")]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyJailer __instance)
            {
                Restore(
                    __instance,
                    "disabled",
                    false);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJailer),
            "OnDie")]
        private static class OnDiePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyJailer __instance)
            {
                Restore(
                    __instance,
                    "died",
                    false);
            }
        }

        [HarmonyPatch(
            typeof(EnemyJailer),
            "OnStateChange")]
        private static class OnStateChangePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyJailer __instance,
                EnemyJailer.JailerState newState,
                EnemyJailer.JailerState prevState)
            {
                var observer =
                    __instance.GetComponent<EnemyJailerTimingObserver>();
                return observer == null ||
                    !observer.QueueAttackSwitch(
                        newState,
                        prevState);
            }
        }
    }

    internal sealed class EnemyJailerTimingObserver : MonoBehaviour
    {
        private EnemyJailer enemy;
        private readonly float[] originalTimeScales = new float[6];
        private readonly float[] targetTimeScales = new float[6];
        private bool capturedOriginals;
        private bool armed;
        private bool pendingAttackSwitch;
        private EnemyJailer.JailerState pendingAttackState;
        private Coroutine attackSwitchRoutine;

        internal EnemyJailer Enemy => enemy;

        internal void Configure(EnemyJailer jailer)
        {
            enemy = jailer;
        }

        internal void Arm(string reason)
        {
            if (enemy == null)
            {
                enemy = GetComponent<EnemyJailer>();
            }

            if (enemy == null ||
                !EnemyJailerAttackWindupSwitchingMechanic.IsTarget(enemy) ||
                !EnemyJailerAttackWindupSwitchingMechanic.IsEnabled)
            {
                return;
            }

            CaptureOriginals();
            armed = true;
            var scaleSummary = string.Empty;
            var delaySummary = string.Empty;
            for (var attackIndex = 0;
                 attackIndex < 6;
                 attackIndex++)
            {
                SetTimeScale(attackIndex, targetTimeScales[attackIndex]);

                if (attackIndex > 0)
                {
                    scaleSummary += ", ";
                    delaySummary += "/";
                }

                scaleSummary +=
                    $"{originalTimeScales[attackIndex]:F3}->" +
                    $"{targetTimeScales[attackIndex]:F3}";
                delaySummary +=
                    $"{GetEffectiveWindup(attackIndex):F3}";
            }

            EnemyJailerAttackWindupSwitchingMechanic.Trace(
                "observer armed: " +
                $"object={enemy.GetInstanceID()}, " +
                $"name={enemy.name}, " +
                $"scales=[{scaleSummary}], " +
                $"effectiveWindups=[{delaySummary}], " +
                $"reason={reason}.");
        }

        internal void Restore(string reason)
        {
            Restore(reason, true);
        }

        internal void Restore(
            string reason,
            bool resumePendingAttack)
        {
            if (enemy == null)
            {
                return;
            }

            var hadChanges =
                armed ||
                pendingAttackSwitch;
            if (!hadChanges)
            {
                return;
            }

            var pendingState = pendingAttackState;
            var hadPendingAttack = pendingAttackSwitch;
            CancelPendingAttackSwitch("restore: " + reason);
            if (capturedOriginals)
            {
                for (var attackIndex = 0;
                     attackIndex < 6;
                     attackIndex++)
                {
                    SetTimeScale(
                        attackIndex,
                        originalTimeScales[attackIndex]);
                }
            }

            armed = false;
            EnemyJailerAttackWindupSwitchingMechanic.Trace(
                "observer restored: " +
                $"object={enemy.GetInstanceID()}, " +
                $"reason={reason}.");

            if (resumePendingAttack &&
                hadPendingAttack &&
                enemy.health != null &&
                enemy.health.HP > 0f &&
                enemy.gameObject.activeInHierarchy)
            {
                EnemyJailerAttackWindupSwitchingMechanic.Trace(
                    "pending attack resumed natively: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"state={pendingState}, " +
                    $"reason={reason}.");
                enemy.CURRENT_JAILER_STATE = pendingState;
            }
        }

        internal bool QueueAttackSwitch(
            EnemyJailer.JailerState newState,
            EnemyJailer.JailerState prevState)
        {
            if (!armed ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                !EnemyJailerAttackWindupSwitchingMechanic
                    .IsAttackState(newState) ||
                !EnemyJailerAttackWindupSwitchingMechanic
                    .IsAttackState(prevState) ||
                newState == prevState)
            {
                return false;
            }

            if (pendingAttackSwitch)
            {
                CancelPendingAttackSwitch(
                    "replaced by " + newState);
            }

            pendingAttackSwitch = true;
            pendingAttackState = newState;
            if (enemy.Spine != null &&
                enemy.Spine.AnimationState != null)
            {
                enemy.Spine.AnimationState.SetAnimation(
                    0,
                    "idle",
                    true);
            }
            EnemyJailerAttackWindupSwitchingMechanic.Trace(
                "attack switch buffer started: " +
                $"object={enemy.GetInstanceID()}, " +
                $"{prevState}->{newState}, " +
                $"seconds=" +
                $"{EnemyJailerAttackWindupSwitchingMechanic.AttackSwitchBufferSeconds:F1}.");
            attackSwitchRoutine =
                StartCoroutine(BufferAttackSwitch(newState, prevState));
            return true;
        }

        private void Awake()
        {
            enemy = GetComponent<EnemyJailer>();
        }

        private void Update()
        {
            if (enemy == null)
            {
                enemy = GetComponent<EnemyJailer>();
            }

            if (enemy == null ||
                !EnemyJailerAttackWindupSwitchingMechanic.IsTarget(enemy))
            {
                return;
            }

            if (!EnemyJailerAttackWindupSwitchingMechanic.IsEnabled)
            {
                Restore("feature disabled");
                return;
            }

            if (!armed)
            {
                Arm("runtime re-arm");
            }
        }

        private void OnDestroy()
        {
            Restore("observer destroyed", false);
            EnemyJailerAttackWindupSwitchingMechanic.Unregister(this);
        }

        private IEnumerator BufferAttackSwitch(
            EnemyJailer.JailerState targetState,
            EnemyJailer.JailerState previousState)
        {
            yield return CoroutineStatics.WaitForScaledSeconds(
                EnemyJailerAttackWindupSwitchingMechanic
                    .AttackSwitchBufferSeconds,
                enemy.Spine);

            if (!pendingAttackSwitch ||
                pendingAttackState != targetState ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                !armed)
            {
                yield break;
            }

            pendingAttackSwitch = false;
            attackSwitchRoutine = null;
            EnemyJailerAttackWindupSwitchingMechanic.Trace(
                "attack switch buffer completed: " +
                $"object={enemy.GetInstanceID()}, " +
                $"{previousState}->{targetState}.");
            enemy.CURRENT_JAILER_STATE = targetState;
        }

        private void CancelPendingAttackSwitch(string reason)
        {
            if (!pendingAttackSwitch &&
                attackSwitchRoutine == null)
            {
                return;
            }

            if (attackSwitchRoutine != null)
            {
                StopCoroutine(attackSwitchRoutine);
            }

            attackSwitchRoutine = null;
            pendingAttackSwitch = false;
            EnemyJailerAttackWindupSwitchingMechanic.Trace(
                "attack switch buffer cancelled: " +
                $"object={(enemy != null ? enemy.GetInstanceID() : 0)}, " +
                $"reason={reason}.");
        }

        private void CaptureOriginals()
        {
            if (capturedOriginals ||
                enemy == null)
            {
                return;
            }

            for (var attackIndex = 0;
                 attackIndex < 6;
                 attackIndex++)
            {
                originalTimeScales[attackIndex] =
                    GetTimeScale(attackIndex);
                targetTimeScales[attackIndex] =
                    originalTimeScales[attackIndex] /
                    EnemyJailerAttackWindupSwitchingMechanic
                        .WindupMultiplier;
            }

            capturedOriginals = true;
        }

        private float GetEffectiveWindup(int attackIndex)
        {
            var delayField =
                EnemyJailerAttackWindupSwitchingMechanic
                    .GetDelayField(attackIndex);
            if (delayField == null ||
                enemy == null)
            {
                return 0f;
            }

            var delay =
                (float)delayField.GetValue(enemy);
            var scale =
                targetTimeScales[attackIndex];
            return scale > 0.0001f
                ? delay / scale
                : delay;
        }

        private float GetTimeScale(int attackIndex)
        {
            var field =
                EnemyJailerAttackWindupSwitchingMechanic
                    .GetTimeScaleField(attackIndex);
            return field != null && enemy != null
                ? (float)field.GetValue(enemy)
                : 1f;
        }

        private void SetTimeScale(
            int attackIndex,
            float value)
        {
            var field =
                EnemyJailerAttackWindupSwitchingMechanic
                    .GetTimeScaleField(attackIndex);
            if (field != null &&
                enemy != null)
            {
                field.SetValue(enemy, value);
            }
        }
    }
}
