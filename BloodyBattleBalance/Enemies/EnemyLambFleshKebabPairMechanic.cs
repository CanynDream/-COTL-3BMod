using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyLambFleshKebabPairMechanic
    {
        private const string KebabName = "Enemy Kebab";
        private const string LambFleshName = "Enemy Lamb Flesh";
        private const float NativeMovementExitDistance = 0.5f;
        private const float LeapStartDistance = 1f;
        private const float LandingOverlapDistance = 1f;
        private const float HealFraction = 0.25f;

        private sealed class PairState
        {
            internal EnemyKebab Target;
            internal Coroutine JumpRoutine;
            internal float LastRedirectTraceTime;
            internal bool MovementStarted;
            internal bool Jumping;
            internal bool LandingReady;
            internal bool Controlled;
            internal bool SuppressLandingDamage;
            internal bool Consumed;

            internal void ResetOnEnable()
            {
                Target = null;
                JumpRoutine = null;
                LastRedirectTraceTime = 0f;
                MovementStarted = false;
                Jumping = false;
                LandingReady = false;
                Controlled = false;
                SuppressLandingDamage = false;
                Consumed = false;
            }
        }

        private static readonly ConditionalWeakTable<
            EnemyLambFlesh,
            PairState> States =
                new ConditionalWeakTable<
                    EnemyLambFlesh,
                    PairState>();

        private static readonly List<EnemyKebab> ActiveKebabs =
            new List<EnemyKebab>(8);

        private static readonly List<EnemyLambFlesh> ActiveLambFleshes =
            new List<EnemyLambFlesh>(16);

        private static readonly AccessTools.FieldRef<
            EnemyLambFlesh,
            GameObject> TargetObject =
                AccessTools.FieldRefAccess<
                    EnemyLambFlesh,
                    GameObject>(
                        "targetObject");

        private static readonly AccessTools.FieldRef<
            EnemyLambFlesh,
            EnemyLambFlesh> MergeTarget =
                AccessTools.FieldRefAccess<
                    EnemyLambFlesh,
                    EnemyLambFlesh>(
                        "mergeTarget");

        private static readonly AccessTools.FieldRef<
            EnemyLambFlesh,
            bool> Merging =
                AccessTools.FieldRefAccess<
                    EnemyLambFlesh,
                    bool>(
                        "merging");

        private static readonly AccessTools.FieldRef<
            EnemyLambFlesh,
            Coroutine> WaitForTargetRoutine =
                AccessTools.FieldRefAccess<
                    EnemyLambFlesh,
                    Coroutine>(
                        "WaitForTargetRoutine");

        private static readonly AccessTools.FieldRef<
            EnemyLambFlesh,
            GameObject> LoadedIndicator =
                AccessTools.FieldRefAccess<
                    EnemyLambFlesh,
                    GameObject>(
                        "loadedIndicator");

        private static readonly AccessTools.FieldRef<
            EnemyLambFlesh,
            GameObject> CurrentIndicator =
                AccessTools.FieldRefAccess<
                    EnemyLambFlesh,
                    GameObject>(
                        "currentIndicator");

        private static readonly AccessTools.FieldRef<
            UnitObject,
            float> MovementSpeed =
                AccessTools.FieldRefAccess<
                    UnitObject,
                    float>(
                        "speed");

        private static readonly AccessTools.FieldRef<
            UnitObject,
            float> MoveX =
                AccessTools.FieldRefAccess<
                    UnitObject,
                    float>(
                        "moveVX");

        private static readonly AccessTools.FieldRef<
            UnitObject,
            float> MoveY =
                AccessTools.FieldRefAccess<
                    UnitObject,
                    float>(
                        "moveVY");

        private static readonly Func<
            EnemyLambFlesh,
            IEnumerator> MovementRoutine =
                CreateEnumeratorDelegate(
                    "MovementRoutine");

        private static readonly Func<
            EnemyLambFlesh,
            IEnumerator> NativeWaitForTarget =
                CreateEnumeratorDelegate(
                    "WaitForTarget");

        private static readonly Func<
            EnemyLambFlesh,
            GameObject,
            IEnumerator> DodgeRoutine =
                CreateDodgeDelegate();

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
                MovementRoutine != null &&
                NativeWaitForTarget != null &&
                DodgeRoutine != null;

            if (!initialized)
            {
                Plugin.DebugLog(
                    "[3B82.0] Lamb Flesh pairing disabled: " +
                    $"movement={MovementRoutine != null}, " +
                    $"wait={NativeWaitForTarget != null}, " +
                    $"dodge={DodgeRoutine != null}.");
                Trace(
                    "initialization failed: " +
                    $"movement={MovementRoutine != null}, " +
                    $"wait={NativeWaitForTarget != null}, " +
                    $"dodge={DodgeRoutine != null}.");
                return;
            }

            Plugin.DebugLog(
                "[3B82.0] Lamb Flesh to Kebab pairing armed: " +
                "trackDistance=1.0, nativeSpeed=true, " +
                "landingFollowsTarget=true, heal=25% maxHP.");
            Trace(
                "module initialized: " +
                $"leapStart={LeapStartDistance:F2}, " +
                $"landingOverlap={LandingOverlapDistance:F2}, " +
                $"heal={HealFraction:P0}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            initialized = false;
            ActiveKebabs.Clear();
            ActiveLambFleshes.Clear();
        }

        internal static void OnKebabEnabled(EnemyKebab kebab)
        {
            if (kebab == null)
            {
                return;
            }

            var target = IsKebab(kebab);
            Trace(
                "36 OnEnable entered: " +
                $"name={kebab.gameObject.name} " +
                $"target={target} " +
                $"bloody={BloodyBattleDifficulty.IsEnabled}.");
            if (!target)
            {
                return;
            }

            if (!ActiveKebabs.Contains(kebab))
            {
                ActiveKebabs.Add(kebab);
            }
        }

        internal static void OnKebabDisabled(
            EnemyKebab kebab,
            string reason)
        {
            if (kebab != null)
            {
                var health = kebab.health;
                Trace(
                    "36 removed from pair registry: " +
                    $"kebab={kebab.GetInstanceID()} " +
                    $"reason={reason} " +
                    $"activeSelf={kebab.gameObject.activeSelf} " +
                    $"activeInHierarchy={kebab.gameObject.activeInHierarchy} " +
                    $"enabled={kebab.enabled} " +
                    $"hp={(health != null ? health.HP : -1f):F2} " +
                    $"invincible={(health != null && health.invincible)} " +
                    $"untouchable={(health != null && health.untouchable)}.");
                ActiveKebabs.Remove(kebab);
            }
        }

        internal static void PrepareLambFlesh(
            EnemyLambFlesh enemy)
        {
            if (enemy == null || !IsLambFlesh(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            state.ResetOnEnable();
            if (!ActiveLambFleshes.Contains(enemy))
            {
                ActiveLambFleshes.Add(enemy);
            }

            Trace(
                "37 OnEnable entered: " +
                $"name={enemy.gameObject.name} " +
                $"bloody={BloodyBattleDifficulty.IsEnabled}." );
        }

        internal static void AttachController(
            EnemyLambFlesh enemy)
        {
            if (enemy == null || !IsLambFlesh(enemy))
            {
                return;
            }

            if (enemy.GetComponent<
                    EnemyLambFleshKebabPairController>() == null)
            {
                enemy.gameObject.AddComponent<
                    EnemyLambFleshKebabPairController>();
            }
        }

        internal static void OnLambFleshDisabled(
            EnemyLambFlesh enemy)
        {
            if (enemy == null || !IsLambFlesh(enemy))
            {
                return;
            }

            RestoreState(
                enemy,
                "enemy disabled",
                resumeNative: false);
            ActiveLambFleshes.Remove(enemy);
            States.Remove(enemy);
        }

        internal static void OnLambFleshDied(
            EnemyLambFlesh enemy)
        {
            if (enemy == null || !IsLambFlesh(enemy))
            {
                return;
            }

            RestoreState(
                enemy,
                "enemy died",
                resumeNative: false);
        }

        internal static void UpdateController(
            EnemyLambFleshKebabPairController controller)
        {
            if (controller == null)
            {
                return;
            }

            var enemy = controller.Owner;
            if (enemy == null || !IsLambFlesh(enemy) || !IsEnabled)
            {
                return;
            }

            var state = GetState(enemy);
            if (state.Consumed)
            {
                return;
            }

            if (state.LandingReady)
            {
                CompleteNativeLanding(enemy, state);
                return;
            }

            if (
                state.Jumping ||
                enemy.health == null ||
                enemy.health.HP <= 0f)
            {
                return;
            }

            if (enemy.health.invincible ||
                enemy.health.untouchable ||
                enemy.MyState != EnemyLambFlesh.State.Idle)
            {
                return;
            }

            if (!IsValidKebab(state.Target))
            {
                var hadPair = state.Controlled;
                if (state.Target != null)
                {
                    Trace(
                        "pair target lost: " +
                        $"flesh={enemy.GetInstanceID()} " +
                        "reason=invalid.");
                }

                var nextTarget = FindClosestKebab(enemy);
                if (nextTarget == null)
                {
                    if (hadPair)
                    {
                        state.MovementStarted = false;
                        state.Controlled = false;
                        ClearPairTarget(enemy);
                    }

                    return;
                }

                if (hadPair)
                {
                    state.MovementStarted = false;
                    ClearPairTarget(enemy);
                }

                state.Target = nextTarget;
                state.Controlled = true;
                Trace(
                    "pair target acquired: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    $"kebab={state.Target.GetInstanceID()} " +
                    $"distance={Distance(enemy, state.Target):F3}.");
            }

            var target = state.Target;
            if (!IsValidKebab(target))
            {
                return;
            }

            SetPairTarget(enemy, target);
            var distance = Distance(enemy, target);
            if (distance <= LeapStartDistance)
            {
                BeginNativeLeap(enemy, target, state);
                return;
            }

            if (!state.MovementStarted)
            {
                StartNativeMovement(enemy, target, state);
            }
        }

        private static void StartNativeMovement(
            EnemyLambFlesh enemy,
            EnemyKebab target,
            PairState state)
        {
            try
            {
                enemy.StopAllCoroutines();
            }
            catch
            {
            }

            WaitForTargetRoutine(enemy) = null;
            SetPairTarget(enemy, target);
            Merging(enemy) = false;
            state.Controlled = true;
            state.MovementStarted = true;
            enemy.StartCoroutine(MovementRoutine(enemy));
            Trace(
                "native tracking started: " +
                $"flesh={enemy.GetInstanceID()} " +
                $"kebab={target.GetInstanceID()} " +
                $"distance={Distance(enemy, target):F3}.");
        }

        private static void BeginNativeLeap(
            EnemyLambFlesh enemy,
            EnemyKebab target,
            PairState state)
        {
            var oldRoutine = WaitForTargetRoutine(enemy);
            if (oldRoutine != null)
            {
                try
                {
                    enemy.StopCoroutine(oldRoutine);
                }
                catch
                {
                }

                WaitForTargetRoutine(enemy) = null;
            }

            enemy.StopAllCoroutines();
            enemy.ClearPaths();
            MovementSpeed(enemy) = 0f;
            MoveX(enemy) = 0f;
            MoveY(enemy) = 0f;
            if (enemy.rb != null)
            {
                enemy.rb.velocity = Vector2.zero;
            }

            state.Jumping = true;
            state.MovementStarted = false;
            state.LastRedirectTraceTime = 0f;
            Merging(enemy) = true;
            state.Controlled = true;
            state.SuppressLandingDamage = true;
            SetPairTarget(enemy, target);

            var existingIndicator = CurrentIndicator(enemy);
            if (existingIndicator != null)
            {
                ObjectPool.Recycle(existingIndicator);
                CurrentIndicator(enemy) = null;
            }

            var loadedIndicator = LoadedIndicator(enemy);
            LoadedIndicator(enemy) = null;
            try
            {
                state.JumpRoutine = enemy.StartCoroutine(
                    DodgeRoutine(enemy, target.gameObject));
                Trace(
                    "native leap started: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    $"kebab={target.GetInstanceID()} " +
                    $"distance={Distance(enemy, target):F3}.");
            }
            catch (Exception exception)
            {
                state.Jumping = false;
                state.JumpRoutine = null;
                state.SuppressLandingDamage = false;
                Merging(enemy) = false;
                Trace(
                    "native leap failed: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    $"exception={exception.GetType().Name}: " +
                    exception.Message);
            }
            finally
            {
                LoadedIndicator(enemy) = loadedIndicator;
            }

            Trace(
                "native leap presentation filtered: " +
                $"flesh={enemy.GetInstanceID()} " +
                $"warningSuppressed={loadedIndicator != null} " +
                "landingDamageSuppressed=True.");
        }

        private static bool FinishNativeLeap(
            EnemyLambFlesh enemy,
            PairState state)
        {
            state.Jumping = false;
            state.JumpRoutine = null;
            state.SuppressLandingDamage = false;

            var target = state.Target;
            if (!IsValidKebab(target))
            {
                state.Target = null;
                state.MovementStarted = false;
                state.Controlled = false;
                Merging(enemy) = false;
                ClearPairTarget(enemy);
                Trace(
                    "landing rejected: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    "reason=target-invalid.");
                return false;
            }

            enemy.transform.position =
                target.transform.position;
            var distance = Distance(enemy, target);
            if (distance > LandingOverlapDistance)
            {
                state.MovementStarted = false;
                state.LandingReady = false;
                Merging(enemy) = false;
                Trace(
                    "landing rejected: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    $"kebab={target.GetInstanceID()} " +
                    $"distance={distance:F3} " +
                    $"limit={LandingOverlapDistance:F2}.");
                return false;
            }

            state.LandingReady = true;
            Merging(enemy) = true;
            Trace(
                "landing overlap accepted: " +
                $"flesh={enemy.GetInstanceID()} " +
                $"kebab={target.GetInstanceID()} " +
                $"distance={distance:F3}.");
            return true;
        }

        private static void CompleteNativeLanding(
            EnemyLambFlesh enemy,
            PairState state)
        {
            state.LandingReady = false;
            var target = state.Target;
            if (!IsValidKebab(target))
            {
                state.Target = null;
                state.MovementStarted = false;
                state.Controlled = false;
                Merging(enemy) = false;
                ClearPairTarget(enemy);
                Trace(
                    "landing completion rejected: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    "reason=target-invalid.");
                return;
            }

            var distance = Distance(enemy, target);
            if (distance > LandingOverlapDistance)
            {
                state.MovementStarted = false;
                Merging(enemy) = false;
                Trace(
                    "landing completion rejected: " +
                    $"flesh={enemy.GetInstanceID()} " +
                    $"kebab={target.GetInstanceID()} " +
                    $"distance={distance:F3} " +
                    $"limit={LandingOverlapDistance:F2}.");
                return;
            }

            var targetHealth = target.health;
            var maximumHealth =
                targetHealth != null
                    ? targetHealth.totalHP
                    : 0f;
            var beforeHealth =
                targetHealth != null
                    ? targetHealth.HP
                    : 0f;
            var requestedHealing =
                maximumHealth * HealFraction;
            if (targetHealth != null)
            {
                targetHealth.Heal(requestedHealing);
            }

            var hpBar = target.GetComponent<ShowHPBar>();
            if (hpBar != null)
            {
                hpBar.OnHit(
                    target.gameObject,
                    Vector3.zero,
                    Health.AttackTypes.Melee,
                    false);
            }

            var afterHealth =
                targetHealth != null
                    ? targetHealth.HP
                    : 0f;
            state.Consumed = true;
            Merging(enemy) = false;
            Trace(
                "landing completed: " +
                $"flesh={enemy.GetInstanceID()} " +
                $"kebab={target.GetInstanceID()} " +
                $"distance={distance:F3} " +
                $"hp={beforeHealth:F2}->{afterHealth:F2} " +
                $"requested={requestedHealing:F2} " +
                $"max={maximumHealth:F2} " +
                $"hpBarRefreshed={hpBar != null}.");

            ObjectPool.Recycle(enemy.gameObject);
        }

        private static void SetPairTarget(
            EnemyLambFlesh enemy,
            EnemyKebab target)
        {
            TargetObject(enemy) =
                target != null ? target.gameObject : null;
            MergeTarget(enemy) = null;
        }

        private static void ClearPairTarget(
            EnemyLambFlesh enemy)
        {
            TargetObject(enemy) = null;
            MergeTarget(enemy) = null;
        }

        private static EnemyKebab FindClosestKebab(
            EnemyLambFlesh enemy)
        {
            EnemyKebab closest = null;
            var closestDistance = float.MaxValue;
            var position =
                (Vector2)enemy.transform.position;

            for (var index = ActiveKebabs.Count - 1;
                 index >= 0;
                 index--)
            {
                var candidate = ActiveKebabs[index];
                if (!IsValidKebab(candidate))
                {
                    if (candidate != null)
                    {
                        var health = candidate.health;
                        Trace(
                            "pair target candidate rejected: " +
                            $"kebab={candidate.GetInstanceID()} " +
                            $"activeSelf={candidate.gameObject.activeSelf} " +
                            $"activeInHierarchy={candidate.gameObject.activeInHierarchy} " +
                            $"hp={(health != null ? health.HP : -1f):F2} " +
                            $"max={(health != null ? health.totalHP : -1f):F2}.");
                    }

                    ActiveKebabs.RemoveAt(index);
                    continue;
                }

                var distance = Vector2.Distance(
                    position,
                    candidate.transform.position);
                if (distance >= closestDistance)
                {
                    continue;
                }

                closest = candidate;
                closestDistance = distance;
            }

            return closest;
        }

        private static float Distance(
            EnemyLambFlesh enemy,
            EnemyKebab target)
        {
            return Vector2.Distance(
                enemy.transform.position,
                target.transform.position);
        }

        private static bool IsKebab(EnemyKebab kebab)
        {
            return kebab != null &&
                kebab.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        kebab.gameObject.name),
                    KebabName,
                    StringComparison.Ordinal);
        }

        private static bool IsValidKebab(EnemyKebab kebab)
        {
            return IsKebab(kebab) &&
                kebab.gameObject.activeInHierarchy &&
                kebab.health != null &&
                kebab.health.HP > 0f;
        }

        private static bool IsLambFlesh(
            EnemyLambFlesh enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    LambFleshName,
                    StringComparison.Ordinal);
        }

        private static void RestoreAll(string reason)
        {
            var enemies = new List<EnemyLambFlesh>(
                ActiveLambFleshes);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                RestoreState(
                    enemies[index],
                    reason,
                    resumeNative: !shuttingDown);
            }

            Trace(
                "restoreAll: " +
                $"reason={reason} " +
                $"fleshes={enemies.Count}.");
        }

        private static void RestoreState(
            EnemyLambFlesh enemy,
            string reason,
            bool resumeNative)
        {
            if (enemy == null)
            {
                return;
            }

            if (!States.TryGetValue(enemy, out var state))
            {
                return;
            }

            if (!state.Jumping)
            {
                try
                {
                    enemy.StopAllCoroutines();
                }
                catch
                {
                }

                WaitForTargetRoutine(enemy) = null;
            }

            Merging(enemy) = false;
            ClearPairTarget(enemy);
            state.Target = null;
            state.JumpRoutine = null;
            state.MovementStarted = false;
            state.Jumping = false;
            state.LandingReady = false;
            state.Controlled = false;
            state.SuppressLandingDamage = false;
            state.Consumed = false;

            if (resumeNative &&
                enemy.gameObject.activeInHierarchy)
            {
                WaitForTargetRoutine(enemy) =
                    enemy.StartCoroutine(
                        NativeWaitForTarget(enemy));
            }

            Trace(
                "restore: " +
                $"flesh={enemy.GetInstanceID()} " +
                $"reason={reason}.");
        }

        private static PairState GetState(
            EnemyLambFlesh enemy)
        {
            return States.GetOrCreateValue(enemy);
        }

        private static Func<EnemyLambFlesh, IEnumerator>
            CreateEnumeratorDelegate(string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemyLambFlesh),
                methodName);
            if (method == null)
            {
                return null;
            }

            return (Func<EnemyLambFlesh, IEnumerator>)
                Delegate.CreateDelegate(
                    typeof(Func<
                        EnemyLambFlesh,
                        IEnumerator>),
                    method);
        }

        private static Func<
            EnemyLambFlesh,
            GameObject,
            IEnumerator> CreateDodgeDelegate()
        {
            var method = AccessTools.Method(
                typeof(EnemyLambFlesh),
                "DodgeIE",
                new[] { typeof(GameObject) });
            if (method == null)
            {
                return null;
            }

            return (Func<
                EnemyLambFlesh,
                GameObject,
                IEnumerator>)
                    Delegate.CreateDelegate(
                        typeof(Func<
                            EnemyLambFlesh,
                            GameObject,
                            IEnumerator>),
                        method);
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

            const string cloneSuffix = "(Clone)";
            if (name.EndsWith(
                    cloneSuffix,
                    StringComparison.Ordinal))
            {
                name = name
                    .Substring(
                        0,
                        name.Length - cloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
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
                        "3b82.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private static IEnumerator EmptyRoutine()
        {
            yield break;
        }

        private static IEnumerator YieldForLeapHandoff()
        {
            yield return null;
        }

        [HarmonyPatch(
            typeof(EnemyKebab),
            nameof(EnemyKebab.OnEnable))]
        private static class KebabOnEnablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyKebab __instance)
            {
                OnKebabEnabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyKebab),
            nameof(EnemyKebab.OnDisable))]
        private static class KebabOnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyKebab __instance)
            {
                OnKebabDisabled(
                    __instance,
                    "OnDisable");
            }
        }

        [HarmonyPatch(
            typeof(EnemyKebab),
            nameof(EnemyKebab.OnDie))]
        private static class KebabOnDiePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyKebab __instance)
            {
                OnKebabDisabled(
                    __instance,
                    "OnDie");
            }
        }

        [HarmonyPatch(
            typeof(EnemyLambFlesh),
            nameof(EnemyLambFlesh.OnEnable))]
        private static class LambFleshOnEnablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyLambFlesh __instance)
            {
                PrepareLambFlesh(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyLambFlesh __instance)
            {
                AttachController(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyLambFlesh),
            nameof(EnemyLambFlesh.OnDisable))]
        private static class LambFleshOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyLambFlesh __instance)
            {
                OnLambFleshDisabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyLambFlesh),
            nameof(EnemyLambFlesh.OnDie))]
        private static class LambFleshOnDiePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyLambFlesh __instance)
            {
                OnLambFleshDied(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyLambFlesh),
            "WaitForTarget")]
        private static class WaitForTargetPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyLambFlesh __instance,
                ref IEnumerator __result)
            {
                if (!IsLambFlesh(__instance))
                {
                    return true;
                }

                Trace(
                    "WaitForTarget entered: " +
                    $"flesh={__instance.GetInstanceID()} " +
                    $"bloody={BloodyBattleDifficulty.IsEnabled} " +
                    $"initialized={initialized}.");
                if (!IsEnabled)
                {
                    Trace(
                        "WaitForTarget gate: " +
                        $"flesh={__instance.GetInstanceID()} " +
                        "reason=pairing-disabled.");
                    return true;
                }

                var state = GetState(__instance);
                if (state.Jumping)
                {
                    if (FinishNativeLeap(
                            __instance,
                            state))
                    {
                        __result = EmptyRoutine();
                        return false;
                    }
                }

                if (!IsValidKebab(state.Target))
                {
                    state.Target = FindClosestKebab(
                        __instance);
                    state.MovementStarted = false;
                }

                var target = state.Target;
                if (!IsValidKebab(target))
                {
                    if (state.Controlled)
                    {
                        ClearPairTarget(__instance);
                        state.MovementStarted = false;
                        state.Controlled = false;
                    }

                    return true;
                }

                if (__instance.health != null)
                {
                    __instance.health.untouchable = false;
                    __instance.health.invincible = false;
                }

                var distance = Distance(
                    __instance,
                    target);
                if (distance <= LeapStartDistance)
                {
                    state.MovementStarted = false;
                    __result = YieldForLeapHandoff();
                    Trace(
                        "WaitForTarget yielded for leap handoff: " +
                        $"flesh={__instance.GetInstanceID()} " +
                        $"kebab={target.GetInstanceID()} " +
                        $"distance={distance:F3} " +
                        $"nativeExit={NativeMovementExitDistance:F2}.");
                    return false;
                }

                SetPairTarget(__instance, target);
                Merging(__instance) = false;
                state.Controlled = true;
                state.MovementStarted = true;
                __result = MovementRoutine(__instance);
                Trace(
                    "WaitForTarget replaced with native movement: " +
                    $"flesh={__instance.GetInstanceID()} " +
                    $"kebab={target.GetInstanceID()} " +
                    $"distance={distance:F3}.");
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyLambFlesh),
            "get_CurrentDodgeTargetPosition")]
        private static class CurrentDodgeTargetPositionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyLambFlesh __instance,
                ref Vector3 __result)
            {
                if (!IsEnabled ||
                    !IsLambFlesh(__instance) ||
                    !States.TryGetValue(
                        __instance,
                        out var state) ||
                    !state.Jumping ||
                    !IsValidKebab(state.Target))
                {
                    return;
                }

                __result =
                    state.Target.transform.position;
                var now = Time.unscaledTime;
                if (now - state.LastRedirectTraceTime <
                    0.25f)
                {
                    return;
                }

                state.LastRedirectTraceTime = now;
                Trace(
                    "jump landing follows target: " +
                    $"flesh={__instance.GetInstanceID()} " +
                    $"kebab={state.Target.GetInstanceID()} " +
                    $"target={__result} " +
                    $"distance={Distance(__instance, state.Target):F3}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyLambFlesh),
            "DealLandingDamage")]
        private static class DealLandingDamagePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyLambFlesh __instance)
            {
                if (!IsEnabled ||
                    !IsLambFlesh(__instance) ||
                    !States.TryGetValue(
                        __instance,
                        out var state) ||
                    !state.Jumping ||
                    !state.SuppressLandingDamage)
                {
                    return true;
                }

                Trace(
                    "landing damage suppressed: " +
                    $"flesh={__instance.GetInstanceID()} " +
                    $"target={state.Target?.GetInstanceID()}.");
                return false;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyLambFleshKebabPairController :
        MonoBehaviour
    {
        private EnemyLambFlesh owner;

        internal EnemyLambFlesh Owner
        {
            get
            {
                if (owner == null)
                {
                    owner =
                        GetComponent<EnemyLambFlesh>();
                }

                return owner;
            }
        }

        private void Update()
        {
            EnemyLambFleshKebabPairMechanic
                .UpdateController(this);
        }
    }
}
