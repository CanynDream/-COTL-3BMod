using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySummonerLightningCrossMechanic
    {
        private const string TargetName =
            "Enemy Winter Lightning Tracker";

        internal const int ArmLength = 2;

        private static readonly Vector3[] CrossDirections =
        {
            Vector3.left,
            Vector3.right,
            Vector3.up,
            Vector3.down
        };

        private static readonly List<
            EnemySummonerLightningCrossDriver> ActiveDrivers =
                new List<
                    EnemySummonerLightningCrossDriver>(8);

        [ThreadStatic]
        private static bool dispatchingSideExplosions;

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
            Plugin.DebugLog(
                "[3B79.0] Winter Lightning Tracker armed: " +
                "native center ring preserved, " +
                "horizontal=5 vertical=5 instant side hits.");
            Trace(
                "module initialized: " +
                $"armLength={ArmLength} " +
                "centerExpansion=native sideExpansion=off.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                StopAllDrivers("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            StopAllDrivers("plugin shutdown");
            ActiveDrivers.Clear();
            initialized = false;
        }

        internal static bool IsTarget(
            EnemySummonerLightning enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        internal static Vector3 GetCrossDirection(int index)
        {
            return CrossDirections[
                Mathf.Clamp(
                    index,
                    0,
                    CrossDirections.Length - 1)];
        }

        internal static void Register(
            EnemySummonerLightningCrossDriver driver)
        {
            if (driver != null && !ActiveDrivers.Contains(driver))
            {
                ActiveDrivers.Add(driver);
            }
        }

        internal static void Unregister(
            EnemySummonerLightningCrossDriver driver)
        {
            if (driver != null)
            {
                ActiveDrivers.Remove(driver);
            }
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
                        "3b79.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private static void StopAllDrivers(string reason)
        {
            var drivers = new List<
                EnemySummonerLightningCrossDriver>(
                    ActiveDrivers);
            for (var index = 0;
                 index < drivers.Count;
                 index++)
            {
                if (drivers[index] != null)
                {
                    drivers[index].StopForModeChange(reason);
                }
            }

            Trace(
                "stopAll: " +
                $"reason={reason} drivers={drivers.Count}.");
        }

        private static void OnEnemyEnabled(
            EnemySummonerLightning enemy)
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

            if (!target || shuttingDown)
            {
                return;
            }

            var driver = enemy.GetComponent<
                EnemySummonerLightningCrossDriver>();
            if (driver == null)
            {
                driver = enemy.gameObject.AddComponent<
                    EnemySummonerLightningCrossDriver>();
            }

            driver.Configure(enemy);
            Register(driver);
            Trace(
                "driver ready: " +
                $"instance={enemy.GetInstanceID()} " +
                $"enabled={IsEnabled}.");
        }

        private static void OnEnemyDisabled(
            EnemySummonerLightning enemy)
        {
            if (enemy == null || !IsTarget(enemy))
            {
                return;
            }

            var driver = enemy.GetComponent<
                EnemySummonerLightningCrossDriver>();
            if (driver != null)
            {
                driver.StopForEnemyDisabled();
                Unregister(driver);
            }
        }

        private static void DispatchSideHits(
            Vector3 position,
            Health.Team team,
            Health Origin,
            float Size,
            float Damage,
            float Team2Damage,
            bool useKnockback,
            Health.AttackFlags attackFlags,
            bool noDistort,
            bool includeOwner)
        {
            if (dispatchingSideExplosions ||
                !IsEnabled ||
                Origin == null)
            {
                return;
            }

            var enemy = Origin.GetComponent<
                EnemySummonerLightning>();
            if (enemy == null || !IsTarget(enemy))
            {
                return;
            }

            var driver = enemy.GetComponent<
                EnemySummonerLightningCrossDriver>();
            if (driver == null ||
                !driver.TryConsumeStrike(
                    position,
                    out var spacing))
            {
                Trace(
                    "strike rejected: " +
                    $"instance={enemy.GetInstanceID()} " +
                    $"driver={(driver != null)} " +
                    $"position={Format(position)}.");
                return;
            }

            dispatchingSideExplosions = true;
            try
            {
                for (var arm = 1;
                     arm <= ArmLength;
                     arm++)
                {
                    var distance = spacing * arm;
                    for (var direction = 0;
                         direction < CrossDirections.Length;
                         direction++)
                    {
                        var offset =
                            CrossDirections[direction] * distance;
                        var sidePosition = position + offset;
                        Explosion.CreateExplosion(
                            sidePosition,
                            team,
                            Origin,
                            Size,
                            Damage,
                            Team2Damage,
                            useKnockback,
                            0f,
                            attackFlags,
                            noDistort,
                            includeOwner,
                            false,
                            Array.Empty<UnitObject>());
                    }
                }
            }
            finally
            {
                dispatchingSideExplosions = false;
            }

            Trace(
                "cross strike: " +
                $"instance={enemy.GetInstanceID()} " +
                $"center={Format(position)} " +
                $"spacing={spacing:F3} " +
                $"sideHits={ArmLength * 4} " +
                $"radius={Size:F3} " +
                "centerExpansion=native sideExpansion=off.");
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

        private static string Format(Vector3 position)
        {
            return $"({position.x:F2},{position.y:F2})";
        }

        [HarmonyPatch(
            typeof(EnemySummonerLightning),
            nameof(EnemySummonerLightning.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySummonerLightning __instance)
            {
                OnEnemyEnabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySummonerLightning),
            nameof(EnemySummonerLightning.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySummonerLightning __instance)
            {
                OnEnemyDisabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(Explosion),
            nameof(Explosion.CreateExplosion))]
        private static class ExplosionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                Vector3 position,
                Health.Team team,
                Health Origin,
                float Size,
                float Damage,
                float Team2Damage,
                bool useKnockback,
                Health.AttackFlags attackFlags,
                bool noDistort,
                bool includeOwner)
            {
                DispatchSideHits(
                    position,
                    team,
                    Origin,
                    Size,
                    Damage,
                    Team2Damage,
                    useKnockback,
                    attackFlags,
                    noDistort,
                    includeOwner);
            }
        }
    }

    internal sealed class EnemySummonerLightningCrossDriver :
        MonoBehaviour
    {
        private readonly GameObject[] indicators =
            new GameObject[
                EnemySummonerLightningCrossMechanic.ArmLength * 4];

        private EnemySummonerLightning enemy;
        private float indicatorSpacing;
        private float lastAimSeenTime;
        private bool sawAimingIndicator;

        internal void Configure(
            EnemySummonerLightning target)
        {
            if (enemy != target)
            {
                HideIndicators();
            }

            enemy = target;
            sawAimingIndicator = false;
        }

        internal void StopForEnemyDisabled()
        {
            sawAimingIndicator = false;
            DestroyIndicators();
        }

        internal void StopForModeChange(string reason)
        {
            sawAimingIndicator = false;
            DestroyIndicators();
            EnemySummonerLightningCrossMechanic.Trace(
                "driver stopped: " +
                $"instance={(enemy != null ? enemy.GetInstanceID() : 0)} " +
                $"reason={reason}.");
        }

        internal bool TryConsumeStrike(
            Vector3 position,
            out float spacing)
        {
            spacing = indicatorSpacing;
            if (!sawAimingIndicator ||
                spacing <= 0.01f)
            {
                return false;
            }

            sawAimingIndicator = false;
            HideIndicators();
            return true;
        }

        private void Update()
        {
            if (enemy == null ||
                !EnemySummonerLightningCrossMechanic.IsEnabled ||
                !EnemySummonerLightningCrossMechanic.IsTarget(enemy))
            {
                HideIndicators();
                return;
            }

            var aimingIcon = enemy.aimingIcon;
            if (aimingIcon == null ||
                !aimingIcon.gameObject.activeInHierarchy)
            {
                HideIndicators();
                if (sawAimingIndicator &&
                    Time.unscaledTime - lastAimSeenTime > 0.25f)
                {
                    sawAimingIndicator = false;
                }
                return;
            }

            sawAimingIndicator = true;
            lastAimSeenTime = Time.unscaledTime;
            EnsureIndicators(aimingIcon);
            PositionIndicators(aimingIcon);
        }

        private void OnDisable()
        {
            sawAimingIndicator = false;
            DestroyIndicators();
        }

        private void OnDestroy()
        {
            sawAimingIndicator = false;
            DestroyIndicators();
            EnemySummonerLightningCrossMechanic.Unregister(this);
        }

        private void EnsureIndicators(
            SpriteRenderer aimingIcon)
        {
            var source = aimingIcon.gameObject;
            var created = 0;
            for (var index = 0;
                 index < indicators.Length;
                 index++)
            {
                if (indicators[index] == null)
                {
                    indicators[index] = Instantiate(
                        source,
                        source.transform.parent,
                        false);
                    indicators[index].name =
                        "3B79.0 Cross Indicator " + (index + 1);
                    indicators[index].SetActive(false);
                    created++;
                }
            }

            indicatorSpacing =
                Mathf.Max(aimingIcon.bounds.size.x, 1f);
            if (created > 0)
            {
                EnemySummonerLightningCrossMechanic.Trace(
                    "indicator cross created: " +
                    $"instance={enemy.GetInstanceID()} " +
                    $"created={created} " +
                    $"spacing={indicatorSpacing:F3}.");
            }
        }

        private void PositionIndicators(
            SpriteRenderer aimingIcon)
        {
            var sourceTransform = aimingIcon.transform;
            var center = sourceTransform.position;
            var parent = sourceTransform.parent;
            var rotation = sourceTransform.rotation;
            var scale = sourceTransform.localScale;
            var indicatorIndex = 0;

            for (var arm = 1;
                 arm <= EnemySummonerLightningCrossMechanic
                     .ArmLength;
                 arm++)
            {
                for (var direction = 0;
                     direction < 4;
                     direction++)
                {
                    var indicator = indicators[indicatorIndex++];
                    if (indicator == null)
                    {
                        continue;
                    }

                    var offset =
                        EnemySummonerLightningCrossMechanic
                            .GetCrossDirection(direction) *
                        (indicatorSpacing * arm);
                    var transform = indicator.transform;
                    transform.SetParent(parent, true);
                    transform.position = center + offset;
                    transform.rotation = rotation;
                    transform.localScale = scale;
                    indicator.SetActive(true);
                }
            }
        }

        private void HideIndicators()
        {
            for (var index = 0;
                 index < indicators.Length;
                 index++)
            {
                if (indicators[index] != null &&
                    indicators[index].activeSelf)
                {
                    indicators[index].SetActive(false);
                }
            }
        }

        private void DestroyIndicators()
        {
            for (var index = 0;
                 index < indicators.Length;
                 index++)
            {
                if (indicators[index] != null)
                {
                    Destroy(indicators[index]);
                    indicators[index] = null;
                }
            }

            indicatorSpacing = 0f;
        }
    }
}
