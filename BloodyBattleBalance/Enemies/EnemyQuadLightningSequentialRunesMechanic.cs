using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyQuadLightningSequentialRunesMechanic
    {
        private const string TargetName =
            "Enemy Winter Quad Lightning Summoner";
        private const float RuneReleaseInterval = 0.25f;
        private const float BeamLength = 10f;
        private const float BeamThickness = 5f;
        private const float BeamWidth = 0.75f;
        private const float ExpansionSpeed = 5f;
        private const float ExpansionRadius = 6.5f;

        private static readonly int[] StraightClockwiseOrder =
            { 0, 2, 1, 3 };

        private static readonly int[] DiagonalCounterClockwiseOrder =
            { 0, 3, 2, 1 };

        private static readonly Vector3[] StraightDirections =
        {
            Vector3.up,
            Vector3.down,
            Vector3.right,
            Vector3.left
        };

        private static readonly Vector3[] DiagonalDirections =
        {
            new Vector3(1f, 1f),
            new Vector3(1f, -1f),
            new Vector3(-1f, -1f),
            new Vector3(-1f, 1f)
        };

        private static readonly List<EnemyQuadLightning> ActiveEnemies =
            new List<EnemyQuadLightning>(4);

        private static readonly Dictionary<
            EnemyQuadLightning,
            AttackState> States =
                new Dictionary<
                    EnemyQuadLightning,
                    AttackState>();

        private static readonly FieldInfo CurrentBeamPatternField =
            AccessTools.Field(
                typeof(EnemyQuadLightning),
                "currentBeamPattern");

        private static readonly FieldInfo DelayBeforeFirstRuneField =
            AccessTools.Field(
                typeof(EnemyQuadLightning),
                "delayBetweenRunesAndStrike");

        private static readonly FieldInfo BeamWidthField =
            AccessTools.Field(
                typeof(EnemyQuadLightning),
                "beamWidth");

        private static readonly FieldInfo LoadedLightningImpactField =
            AccessTools.Field(
                typeof(EnemyQuadLightning),
                "loadedLightningImpact");

        private static bool initialized;
        private static bool shuttingDown;

        private sealed class AttackState
        {
            internal Coroutine Routine;
        }

        internal static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            Plugin.DebugLog(
                "[3B80.0] Quad Lightning sequential runes armed: " +
                "straight=clockwise, diagonal=counter-clockwise, " +
                "interval=0.25s, first-discharge expansion=on.");
            Trace(
                "module initialized: " +
                $"interval={RuneReleaseInterval:F2}s " +
                "straightOrder=up,right,down,left " +
                "diagonalOrder=NE,NW,SW,SE.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                StopAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            StopAll("plugin shutdown");
            ActiveEnemies.Clear();
            States.Clear();
            initialized = false;
        }

        internal static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                System.IO.Directory.CreateDirectory(directory);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(
                        directory,
                        "3b80.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        internal static bool IsTarget(EnemyQuadLightning enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void StopAll(string reason)
        {
            var enemies = new List<EnemyQuadLightning>(ActiveEnemies);
            for (var index = 0;
                 index < enemies.Count;
                 index++)
            {
                StopAttack(
                    enemies[index],
                    reason);
            }

            Trace(
                "stopAll: " +
                $"reason={reason} enemies={enemies.Count}.");
        }

        private static void OnEnemyEnabled(EnemyQuadLightning enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var target = IsTarget(enemy);
            Trace(
                "OnEnable entered: " +
                $"name={enemy.gameObject.name} " +
                $"target={target} " +
                $"bloody={BloodyBattleDifficulty.IsEnabled}.");
            if (!target)
            {
                return;
            }

            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            var state = GetState(enemy);
            state.Routine = null;
            SetAllArrowsActive(enemy, false);
        }

        private static void OnEnemyDisabled(EnemyQuadLightning enemy)
        {
            if (enemy == null || !IsTarget(enemy))
            {
                return;
            }

            StopAttack(enemy, "enemy disabled");
            ActiveEnemies.Remove(enemy);
            States.Remove(enemy);
        }

        private static void StopAttack(
            EnemyQuadLightning enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            if (States.TryGetValue(enemy, out var state) &&
                state.Routine != null)
            {
                try
                {
                    enemy.StopCoroutine(state.Routine);
                }
                catch
                {
                }
                state.Routine = null;
            }

            SetAllArrowsActive(enemy, false);
            Trace(
                "attack stopped: " +
                $"instance={enemy.GetInstanceID()} " +
                $"reason={reason}.");
        }

        private static AttackState GetState(
            EnemyQuadLightning enemy)
        {
            if (!States.TryGetValue(enemy, out var state))
            {
                state = new AttackState();
                States[enemy] = state;
            }

            return state;
        }

        private static bool StartSequentialAttack(
            EnemyQuadLightning enemy)
        {
            if (enemy == null ||
                CurrentBeamPatternField == null)
            {
                return false;
            }

            var rawPattern =
                CurrentBeamPatternField.GetValue(enemy);
            if (rawPattern == null)
            {
                return false;
            }

            var diagonal =
                Convert.ToInt32(rawPattern) == 1;
            var state = GetState(enemy);
            if (state.Routine != null)
            {
                try
                {
                    enemy.StopCoroutine(state.Routine);
                }
                catch
                {
                }
            }

            state.Routine = enemy.StartCoroutine(
                RunSequentialAttack(
                    enemy,
                    state,
                    diagonal));
            return true;
        }

        private static IEnumerator RunSequentialAttack(
            EnemyQuadLightning enemy,
            AttackState state,
            bool diagonal)
        {
            try
            {
                SetAllArrowsActive(enemy, false);
                var audio = diagonal
                    ? enemy.RunesDiagonalSFX
                    : enemy.RunesStraightSFX;
                if (!string.IsNullOrEmpty(audio))
                {
                    AudioManager.Instance.PlayOneShot(
                        audio,
                        enemy.transform.position);
                }

                if (enemy.runes != null)
                {
                    enemy.runes.Play();
                }

                if (enemy.Spine != null)
                {
                    enemy.Spine.AnimationState.SetAnimation(
                        0,
                        enemy.AttackAnimation2,
                        false);
                    enemy.Spine.AnimationState.AddAnimation(
                        0,
                        enemy.IdleAnimation,
                        true,
                        0f);
                }

                var firstDelay = Mathf.Max(
                    ReadPrivateFloat(
                        DelayBeforeFirstRuneField,
                        enemy,
                        0.5f),
                    0f);
                yield return CoroutineStatics
                    .WaitForScaledSeconds(
                        firstDelay,
                        enemy.Spine);

                SpawnNativeCenterStrike(enemy);

                var preDischargeDelay = Mathf.Max(
                    enemy.delayBetweenRunesAndLightning -
                    firstDelay,
                    RuneReleaseInterval);
                var order = diagonal
                    ? DiagonalCounterClockwiseOrder
                    : StraightClockwiseOrder;
                var directions = diagonal
                    ? DiagonalDirections
                    : StraightDirections;

                Trace(
                    "sequence start: " +
                    $"instance={enemy.GetInstanceID()} " +
                    $"pattern={(diagonal ? "Diagonal" : "Straight")} " +
                    $"order={FormatOrder(order)} " +
                    $"interval={RuneReleaseInterval:F2}s " +
                    $"firstDelay={preDischargeDelay:F2}s.");

                for (var sequenceIndex = 0;
                     sequenceIndex < order.Length;
                     sequenceIndex++)
                {
                    if (!IsEnabled ||
                        enemy == null ||
                        enemy.health == null ||
                        enemy.health.HP <= 0f)
                    {
                        yield break;
                    }

                    var arrowIndex = order[sequenceIndex];
                    var direction = directions[arrowIndex];
                    SetAllArrowsActive(enemy, false);
                    SetArrow(enemy, arrowIndex, direction);

                    var delay = sequenceIndex == 0
                        ? preDischargeDelay
                        : RuneReleaseInterval;
                    yield return CoroutineStatics
                        .WaitForScaledSeconds(
                            delay,
                            enemy.Spine);

                    if (!IsEnabled ||
                        enemy == null ||
                        enemy.health == null ||
                        enemy.health.HP <= 0f)
                    {
                        yield break;
                    }

                    DischargeRune(enemy, direction);
                    if (sequenceIndex == 0)
                    {
                        SpawnFirstDischargeExpansion(enemy);
                        MMVibrate.Haptic(
                            MMVibrate.HapticTypes.HeavyImpact,
                            null,
                            false,
                            true,
                            null,
                            -1);
                    }

                    SetAllArrowsActive(enemy, false);
                    Trace(
                        "rune discharged: " +
                        $"instance={enemy.GetInstanceID()} " +
                        $"index={sequenceIndex + 1} " +
                        $"arrow={arrowIndex} " +
                        $"direction={FormatDirection(direction)} " +
                        $"position={Format(enemy.transform.position)}.");
                }
            }
            finally
            {
                if (enemy != null)
                {
                    SetAllArrowsActive(enemy, false);
                    Trace(
                        "sequence complete: " +
                        $"instance={enemy.GetInstanceID()}.");
                }

                state.Routine = null;
            }
        }

        private static void SpawnNativeCenterStrike(
            EnemyQuadLightning enemy)
        {
            var prefab = LoadedLightningImpactField?.GetValue(enemy)
                as GameObject;
            if (prefab == null)
            {
                Trace(
                    "center strike skipped: " +
                    $"instance={enemy.GetInstanceID()} " +
                    "reason=prefab not loaded.");
                return;
            }

            var position = enemy.transform.position;
            var lightning = ObjectPool.Spawn(
                prefab,
                position,
                Quaternion.identity);
            if (lightning == null)
            {
                return;
            }

            var attack = lightning.GetComponent<
                LightningStrikeAttack>();
            if (attack == null)
            {
                ObjectPool.Recycle(lightning);
                return;
            }

            attack.TriggerLightningStrike(
                enemy.health,
                position,
                () => ObjectPool.Recycle(lightning),
                false,
                false,
                LightningStrikeAttack.IndicatorSize.Normal,
                1f,
                1f,
                4f,
                "",
                true);
        }

        private static void DischargeRune(
            EnemyQuadLightning enemy,
            Vector3 direction)
        {
            if (!string.IsNullOrEmpty(enemy.LightningSFX))
            {
                AudioManager.Instance.PlayOneShot(
                    enemy.LightningSFX,
                    enemy.transform.position);
            }

            for (var layer = 0;
                 layer < BeamThickness;
                 layer++)
            {
                CreateBeam(
                    enemy,
                    enemy.transform.position,
                    enemy.transform.position +
                    direction * BeamLength);
            }
        }

        private static void CreateBeam(
            EnemyQuadLightning enemy,
            Vector3 from,
            Vector3 target)
        {
            var pointCount =
                (int)Vector3.Distance(from, target) + 2;
            var positions =
                new List<Vector3>(pointCount + 2);
            positions.Add(from);
            for (var index = 1;
                 index < pointCount + 1;
                 index++)
            {
                var fraction =
                    (float)index / (float)pointCount;
                var point = Vector3.Lerp(
                    from,
                    target,
                    fraction);
                var width = ReadPrivateFloat(
                    BeamWidthField,
                    enemy,
                    0.7f);
                point += (Vector3)(
                    UnityEngine.Random.insideUnitCircle *
                    width);
                positions.Add(point);
            }

            positions.Add(target);
            ArrowLightningBeam.CreateBeam(
                positions.ToArray(),
                true,
                BeamWidth,
                enemy.beamDuration,
                enemy.health.team,
                null,
                false,
                false,
                null,
                enemy.beamSignpost,
                0.1f,
                enemy.health,
                (Health.AttackFlags)0);
        }

        private static void SpawnFirstDischargeExpansion(
            EnemyQuadLightning enemy)
        {
            var position = enemy.transform.position;
            LightningRingExplosion.CreateExplosion(
                position,
                enemy.health.team,
                enemy.health,
                ExpansionSpeed,
                1f,
                -1f,
                false,
                1f,
                (Health.AttackFlags)0,
                false,
                ExpansionRadius,
                Array.Empty<UnitObject>());
            Trace(
                "first-discharge expansion: " +
                $"instance={enemy.GetInstanceID()} " +
                $"position={Format(position)} " +
                $"speed={ExpansionSpeed:F2} " +
                $"maxRadius={ExpansionRadius:F2}.");
        }

        private static void SetArrow(
            EnemyQuadLightning enemy,
            int arrowIndex,
            Vector3 direction)
        {
            if (enemy.directionalArrows == null ||
                arrowIndex < 0 ||
                arrowIndex >= enemy.directionalArrows.Length ||
                enemy.directionalArrows[arrowIndex] == null)
            {
                return;
            }

            var arrow = enemy.directionalArrows[arrowIndex];
            var angle = Utils.GetAngle(
                enemy.transform.position,
                enemy.transform.position + direction);
            arrow.eulerAngles =
                new Vector3(0f, 0f, angle);
            arrow.gameObject.SetActive(true);
        }

        private static void SetAllArrowsActive(
            EnemyQuadLightning enemy,
            bool active)
        {
            if (enemy == null ||
                enemy.directionalArrows == null)
            {
                return;
            }

            for (var index = 0;
                 index < enemy.directionalArrows.Length;
                 index++)
            {
                var arrow = enemy.directionalArrows[index];
                if (arrow != null &&
                    arrow.gameObject.activeSelf != active)
                {
                    arrow.gameObject.SetActive(active);
                }
            }
        }

        private static float ReadPrivateFloat(
            FieldInfo field,
            EnemyQuadLightning enemy,
            float fallback)
        {
            if (field == null)
            {
                return fallback;
            }

            try
            {
                return (float)field.GetValue(enemy);
            }
            catch
            {
                return fallback;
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
            if (name.EndsWith(
                    CloneSuffix,
                    StringComparison.Ordinal))
            {
                name = name
                    .Substring(
                        0,
                        name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static string FormatOrder(int[] order)
        {
            return string.Join(",", order);
        }

        private static string FormatDirection(Vector3 direction)
        {
            return $"({direction.x:F0},{direction.y:F0})";
        }

        private static string Format(Vector3 position)
        {
            return $"({position.x:F2},{position.y:F2})";
        }

        [HarmonyPatch(
            typeof(EnemyQuadLightning),
            nameof(EnemyQuadLightning.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyQuadLightning __instance)
            {
                OnEnemyEnabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyQuadLightning),
            nameof(EnemyQuadLightning.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyQuadLightning __instance)
            {
                OnEnemyDisabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyQuadLightning),
            "LightningAttack")]
        private static class LightningAttackPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyQuadLightning __instance)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    if (IsTarget(__instance))
                    {
                        Trace(
                            "native attack gate: " +
                            $"instance={__instance.GetInstanceID()} " +
                            $"bloody={BloodyBattleDifficulty.IsEnabled} " +
                            $"initialized={initialized}.");
                    }
                    return true;
                }

                var replaced =
                    StartSequentialAttack(__instance);
                Trace(
                    "LightningAttack patched: " +
                    $"instance={__instance.GetInstanceID()} " +
                    $"replaced={replaced}.");
                return !replaced;
            }
        }
    }
}
