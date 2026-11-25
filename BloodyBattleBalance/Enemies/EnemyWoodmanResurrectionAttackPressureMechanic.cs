using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWoodmanResurrectionAttackPressureMechanic
    {
        private const string TargetName = "Enemy Woodman";
        private const int ResurrectingState = 2;
        private const float IntervalReductionPerResurrection = 0.25f;
        private const float LargeBloodPoolScale = 1.5f;

        private static readonly FieldInfo MyStateField =
            AccessTools.Field(
                typeof(EnemyWoodman),
                "MyState");
        private static readonly FieldInfo AttackDelayField =
            AccessTools.Field(
                typeof(EnemyWoodman),
                "AttackDelay");
        private static readonly FieldInfo MaxAttackDelayField =
            AccessTools.Field(
                typeof(EnemyWoodman),
                "MaxAttackDelay");
        private static readonly FieldInfo PermanentlyDeadField =
            AccessTools.Field(
                typeof(EnemyWoodman),
                "permanentlyDead");
        private static readonly List<ResurrectionState>
            ActiveResurrections = new List<ResurrectionState>(8);
        private static readonly Dictionary<int, float>
            LastAttackTimes = new Dictionary<int, float>();

        private static bool initialized;
        private static bool shuttingDown;
        private static int lastLoggedResurrectionCount = -1;

        internal static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            lastLoggedResurrectionCount = -1;
            EnemyBoomerangBloodTrailMechanic
                .EnsureSharedBloodPoolAssets();
            Trace(
                "sequence 61 armed: each other resurrecting woodman " +
                "shortens attack interval by 25%.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                lastLoggedResurrectionCount = -1;
                CleanupAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            CleanupAll("plugin shutdown");
            initialized = false;
            lastLoggedResurrectionCount = -1;
            Trace("sequence 61 disabled.");
        }

        private static void ApplyPressure(EnemyWoodman enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy))
            {
                return;
            }

            MaintainResurrection(enemy);
            var resurrectionCount =
                CountActiveResurrections();
            LogPressureChange(resurrectionCount);
            if (resurrectionCount <= 0 ||
                FindResurrection(enemy) != null)
            {
                return;
            }

            var intervalMultiplier = Mathf.Max(
                0f,
                1f -
                IntervalReductionPerResurrection *
                resurrectionCount);
            var spineScale =
                enemy.Spine != null
                    ? enemy.Spine.timeScale
                    : 1f;
            var nativeTick =
                Time.deltaTime *
                spineScale;

            if (intervalMultiplier <= 0.0001f)
            {
                SetPositiveTimerToAttack(
                    enemy,
                    AttackDelayField);
                SetPositiveTimerToAttack(
                    enemy,
                    MaxAttackDelayField);
                return;
            }

            var extraTick =
                nativeTick *
                ((1f / intervalMultiplier) - 1f);
            ReducePositiveTimer(
                enemy,
                AttackDelayField,
                extraTick);
            ReducePositiveTimer(
                enemy,
                MaxAttackDelayField,
                extraTick);
        }

        private static void MaintainResurrection(
            EnemyWoodman enemy)
        {
            var state = FindResurrection(enemy);
            if (state == null)
            {
                if (!IsPermanentlyDead(enemy) &&
                    HasNativeResurrectingState(enemy))
                {
                    BeginResurrection(
                        enemy,
                        "native state fallback");
                }
                return;
            }

            if (IsPermanentlyDead(enemy) ||
                enemy.health == null ||
                enemy.health.HP > 0f)
            {
                CompleteResurrection(
                    enemy,
                    IsPermanentlyDead(enemy)
                        ? "permanent death"
                        : "health revived");
                return;
            }

            TrySpawnPool(state);
        }

        private static ResurrectionState BeginResurrection(
            EnemyWoodman enemy,
            string reason)
        {
            if (enemy == null ||
                IsPermanentlyDead(enemy))
            {
                return null;
            }

            var existing = FindResurrection(enemy);
            if (existing != null)
            {
                TrySpawnPool(existing);
                return existing;
            }

            var state = new ResurrectionState(
                enemy,
                enemy.transform.position);
            ActiveResurrections.Add(state);
            LastAttackTimes.Remove(
                enemy.GetInstanceID());
            Trace(
                "resurrection started: " +
                $"object={enemy.GetInstanceID()}, " +
                $"name={enemy.name}, " +
                $"position={state.DeathPosition}, " +
                $"reason={reason}.");
            TrySpawnPool(state);
            return state;
        }

        private static void CompleteResurrection(
            EnemyWoodman enemy,
            string reason)
        {
            var state = FindResurrection(enemy);
            if (state == null)
            {
                return;
            }

            ActiveResurrections.Remove(state);
            ClearPool(state, reason);
            LastAttackTimes.Remove(
                enemy.GetInstanceID());
            Trace(
                "resurrection ended: " +
                $"object={enemy.GetInstanceID()}, " +
                $"name={enemy.name}, " +
                $"reason={reason}.");
        }

        private static ResurrectionState FindResurrection(
            EnemyWoodman enemy)
        {
            if (enemy == null)
            {
                return null;
            }

            for (var index =
                     ActiveResurrections.Count - 1;
                 index >= 0;
                 index--)
            {
                var state = ActiveResurrections[index];
                var tracked =
                    state.Enemy.Target as EnemyWoodman;
                if (tracked == null)
                {
                    ClearPool(
                        state,
                        "enemy reference lost");
                    ActiveResurrections.RemoveAt(index);
                    continue;
                }
                if (tracked == enemy)
                {
                    return state;
                }
            }

            return null;
        }

        private static void TrySpawnPool(
            ResurrectionState state)
        {
            if (state.BloodPool != null ||
                !IsEnabled)
            {
                return;
            }

            var enemy =
                state.Enemy.Target as EnemyWoodman;
            if (enemy == null ||
                enemy.transform.parent == null)
            {
                if (!state.PoolFailureLogged)
                {
                    state.PoolFailureLogged = true;
                    Trace(
                        "blood pool spawn deferred: " +
                        $"object={(enemy != null ? enemy.GetInstanceID() : 0)}, " +
                        $"parentMissing={enemy == null || enemy.transform.parent == null}.");
                }
                return;
            }

            GameObject spawned;
            var success =
                EnemyBoomerangBloodTrailMechanic
                    .SpawnPersistentSharedBloodPool(
                        state.DeathPosition,
                        enemy.transform.parent,
                        "woodman-resurrection",
                        LargeBloodPoolScale,
                        out spawned);
            if (success && spawned != null)
            {
                state.BloodPool = spawned;
                state.PoolFailureLogged = false;
                Trace(
                    "large resurrection blood pool spawned: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"poolId={spawned.GetInstanceID()}, " +
                    $"position={state.DeathPosition}, " +
                    $"scale={LargeBloodPoolScale:F2}, " +
                    $"lifetime=persistent.");
            }
            else if (!state.PoolFailureLogged)
            {
                state.PoolFailureLogged = true;
                Trace(
                    "large resurrection blood pool not ready: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"position={state.DeathPosition}.");
            }
        }

        private static void ClearPool(
            ResurrectionState state,
            string reason)
        {
            var pool = state.BloodPool;
            state.BloodPool = null;
            if (pool == null)
            {
                return;
            }

            var poolId = pool.GetInstanceID();
            if (pool.activeSelf)
            {
                var fadeStarted =
                    EnemyBoomerangBloodTrailMechanic
                        .DespawnPersistentSharedBloodPool(
                            pool,
                            reason);
                Trace(
                    "resurrection blood pool despawn requested: " +
                    $"poolId={poolId}, " +
                    $"reason={reason}, " +
                    $"nativeFade={fadeStarted}.");
            }
            else
            {
                UnityEngine.Object.Destroy(pool);
                Trace(
                    "resurrection blood pool already inactive: " +
                    $"poolId={poolId}, reason={reason}.");
            }
        }

        private static void CleanupAll(string reason)
        {
            for (var index =
                     ActiveResurrections.Count - 1;
                 index >= 0;
                 index--)
            {
                ClearPool(
                    ActiveResurrections[index],
                    reason);
            }
            ActiveResurrections.Clear();
            LastAttackTimes.Clear();
            lastLoggedResurrectionCount = -1;
        }

        private static void LogAttackStarted(
            EnemyWoodman enemy,
            float attackDistance)
        {
            if (!IsEnabled ||
                !IsTarget(enemy))
            {
                return;
            }

            var now = Time.time;
            var id = enemy.GetInstanceID();
            float previous;
            var sincePrevious =
                LastAttackTimes.TryGetValue(id, out previous)
                    ? now - previous
                    : -1f;
            LastAttackTimes[id] = now;

            var resurrectionCount =
                CountActiveResurrections();
            var intervalMultiplier = Mathf.Max(
                0f,
                1f -
                IntervalReductionPerResurrection *
                resurrectionCount);
            Trace(
                "attack started: " +
                $"object={id}, " +
                $"name={enemy.name}, " +
                $"time={now:F3}, " +
                $"sincePrevious={sincePrevious:F3}, " +
                $"resurrectionCount={resurrectionCount}, " +
                $"intervalMultiplier={intervalMultiplier:F2}, " +
                $"attackDelay={GetTimer(AttackDelayField, enemy):F3}, " +
                $"maxAttackDelay={GetTimer(MaxAttackDelayField, enemy):F3}, " +
                $"attackDistance={attackDistance:F2}.");
        }

        private static float GetTimer(
            FieldInfo field,
            EnemyWoodman enemy)
        {
            return field != null &&
                enemy != null
                    ? (float)field.GetValue(enemy)
                    : 0f;
        }

        private sealed class ResurrectionState
        {
            internal ResurrectionState(
                EnemyWoodman enemy,
                Vector3 deathPosition)
            {
                Enemy = new WeakReference(enemy);
                DeathPosition = deathPosition;
            }

            internal WeakReference Enemy { get; }
            internal Vector3 DeathPosition { get; }
            internal GameObject BloodPool { get; set; }
            internal bool PoolFailureLogged { get; set; }
        }

        private static int CountActiveResurrections()
        {
            var count = 0;
            for (var index =
                     ActiveResurrections.Count - 1;
                 index >= 0;
                 index--)
            {
                var state = ActiveResurrections[index];
                var candidate =
                    state.Enemy.Target as EnemyWoodman;
                if (candidate == null ||
                    candidate.gameObject == null ||
                    !candidate.gameObject.activeInHierarchy ||
                    !IsTarget(candidate) ||
                    IsPermanentlyDead(candidate) ||
                    candidate.health == null ||
                    candidate.health.HP > 0f)
                {
                    ClearPool(
                        state,
                        candidate == null
                            ? "enemy missing"
                            : "state no longer resurrecting");
                    ActiveResurrections.RemoveAt(index);
                    continue;
                }

                count++;
            }

            return count;
        }

        private static bool HasNativeResurrectingState(
            EnemyWoodman enemy)
        {
            if (MyStateField == null ||
                enemy == null)
            {
                return false;
            }

            var state = MyStateField.GetValue(enemy);
            return state != null &&
                Convert.ToInt32(state) == ResurrectingState;
        }

        private static bool IsPermanentlyDead(
            EnemyWoodman enemy)
        {
            return PermanentlyDeadField != null &&
                enemy != null &&
                (bool)PermanentlyDeadField.GetValue(enemy);
        }

        private static void ReducePositiveTimer(
            EnemyWoodman enemy,
            FieldInfo field,
            float amount)
        {
            if (field == null ||
                enemy == null)
            {
                return;
            }

            var value = (float)field.GetValue(enemy);
            if (value > 0f)
            {
                field.SetValue(enemy, value - amount);
            }
        }

        private static void SetPositiveTimerToAttack(
            EnemyWoodman enemy,
            FieldInfo field)
        {
            if (field == null ||
                enemy == null)
            {
                return;
            }

            var value = (float)field.GetValue(enemy);
            if (value > 0f)
            {
                field.SetValue(enemy, -0.001f);
            }
        }

        private static void LogPressureChange(
            int resurrectionCount)
        {
            if (lastLoggedResurrectionCount ==
                resurrectionCount)
            {
                return;
            }

            lastLoggedResurrectionCount =
                resurrectionCount;
            var intervalMultiplier = Mathf.Max(
                0f,
                1f -
                IntervalReductionPerResurrection *
                resurrectionCount);
            Trace(
                "resurrection pressure changed: " +
                $"count={resurrectionCount}, " +
                $"intervalMultiplier={intervalMultiplier:F2}, " +
                $"minimumInterval={intervalMultiplier <= 0.0001f}.");
        }

        internal static bool IsTarget(EnemyWoodman enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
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
                        "3b89.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B89.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            nameof(EnemyWoodman.Update))]
        private static class UpdatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWoodman __instance)
            {
                ApplyPressure(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            "OnDie")]
        private static class OnDiePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyWoodman __instance)
            {
                if (IsEnabled &&
                    IsTarget(__instance))
                {
                    BeginResurrection(
                        __instance,
                        "died");
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            "TryKillAllWoodmen")]
        private static class TryKillAllWoodmenPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                CleanupAll(
                    "all woodmen permanently dead");
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            "OnDisable")]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyWoodman __instance)
            {
                CompleteResurrection(
                    __instance,
                    "disabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyWoodman),
            "FightPlayer")]
        private static class FightPlayerPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyWoodman __instance,
                float AttackDistance)
            {
                LogAttackStarted(
                    __instance,
                    AttackDistance);
            }
        }
    }
}
