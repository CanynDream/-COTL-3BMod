using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class
        EnemyFireFleshSwarmerBreederRegenerationMechanic
    {
        private const string TargetName =
            "Enemy Fire Flesh Swarmer Breeder";
        private const float HealInterval = 0.5f;
        private const float HealFraction = 0.01f;

        private static readonly Action<
            EnemyFleshSwarmer,
            float> UpdateMonsterScale =
                (Action<EnemyFleshSwarmer, float>)Delegate
                    .CreateDelegate(
                        typeof(Action<
                            EnemyFleshSwarmer,
                            float>),
                        AccessTools.Method(
                            typeof(EnemyFleshSwarmer),
                            "UpdateMonsterScale"));

        private static readonly Dictionary<int, TrackedRegeneration>
            ActiveRegenerations =
                new Dictionary<int, TrackedRegeneration>();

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
                "sequence 32 armed: heal maximum health by 1% " +
                $"every {HealInterval:F1}s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ClearAll("blood battle disabled");
                return;
            }

            Trace("sequence 32 enabled by blood battle.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            ClearAll("plugin shutdown");
            initialized = false;
            Trace("sequence 32 disabled.");
        }

        private static TrackedRegeneration FindOrCreate(
            EnemyFleshSwarmer enemy)
        {
            var id = enemy.GetInstanceID();
            TrackedRegeneration tracked;
            if (ActiveRegenerations.TryGetValue(
                    id,
                    out tracked) &&
                ReferenceEquals(
                    tracked.Enemy.Target,
                    enemy))
            {
                return tracked;
            }

            tracked = new TrackedRegeneration(enemy);
            ActiveRegenerations[id] = tracked;
            return tracked;
        }

        private static void Remove(
            EnemyFleshSwarmer enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var id = enemy.GetInstanceID();
            TrackedRegeneration tracked;
            if (!ActiveRegenerations.TryGetValue(
                    id,
                    out tracked) ||
                !ReferenceEquals(
                    tracked.Enemy.Target,
                    enemy))
            {
                return;
            }

            ActiveRegenerations.Remove(id);
            Trace(
                "32 regeneration stopped: " +
                $"object={id}, " +
                $"timer={tracked.Timer:F3}, " +
                $"reason={reason}.");
        }

        private static void ClearAll(string reason)
        {
            var count = ActiveRegenerations.Count;
            ActiveRegenerations.Clear();
            Trace(
                "32 regeneration states cleared: " +
                $"count={count}, reason={reason}.");
        }

        private static void ApplyRegeneration(
            EnemyFleshSwarmer enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy))
            {
                return;
            }

            if (enemy.health == null ||
                enemy.health.HP <= 0f ||
                enemy.health.totalHP <= 0f)
            {
                Remove(
                    enemy,
                    enemy.health == null
                        ? "health missing"
                        : "not alive");
                return;
            }

            var tracked = FindOrCreate(enemy);
            if (enemy.health.HP >=
                enemy.health.totalHP)
            {
                tracked.Timer %= HealInterval;
                return;
            }

            var scale =
                enemy.Spine != null
                    ? enemy.Spine.timeScale
                    : 1f;
            tracked.Timer +=
                Time.deltaTime *
                scale;

            var healedTicks = 0;
            while (tracked.Timer >= HealInterval)
            {
                tracked.Timer -= HealInterval;
                var amount =
                    enemy.health.totalHP *
                    HealFraction;
                var before =
                    enemy.health.HP;
                enemy.health.Heal(amount);
                var healthIncreased =
                    enemy.health.HP > before;
                healedTicks++;
                var displayUpdated =
                    healthIncreased &&
                    RefreshHealthBar(enemy);
                var appearanceUpdated = false;
                if (healthIncreased)
                {
                    var healthPercent =
                        enemy.health.HP /
                        enemy.health.totalHP *
                        100f;
                    UpdateMonsterScale(
                        enemy,
                        healthPercent);
                    appearanceUpdated = true;
                }

                Trace(
                    "32 regeneration tick: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"hp={before:F3}->{enemy.health.HP:F3}, " +
                    $"max={enemy.health.totalHP:F3}, " +
                    $"amount={amount:F3}, " +
                    $"displayUpdated={displayUpdated}, " +
                    $"appearanceUpdated={appearanceUpdated}.");

                if (enemy.health.HP >=
                    enemy.health.totalHP)
                {
                    break;
                }
            }

            if (healedTicks > 1)
            {
                Trace(
                    "32 catch-up regeneration: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"ticks={healedTicks}.");
            }
        }

        private static bool RefreshHealthBar(
            EnemyFleshSwarmer enemy)
        {
            var display =
                enemy.GetComponent<ShowHPBar>();
            if (display == null ||
                display.hpBar == null)
            {
                return false;
            }

            display.OnHit(
                enemy.gameObject,
                enemy.transform.position,
                Health.AttackTypes.NoKnockBack,
                false);
            return true;
        }

        internal static bool IsTarget(EnemyFleshSwarmer enemy)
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
                        "3b95.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B95.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyFleshSwarmer),
            nameof(EnemyFleshSwarmer.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyFleshSwarmer __instance)
            {
                if (IsTarget(__instance))
                {
                    FindOrCreate(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyFleshSwarmer),
            nameof(EnemyFleshSwarmer.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyFleshSwarmer __instance)
            {
                Remove(__instance, "disabled");
            }
        }

        [HarmonyPatch(
            typeof(EnemyFleshSwarmer),
            nameof(EnemyFleshSwarmer.OnDie))]
        private static class OnDiePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyFleshSwarmer __instance)
            {
                Remove(__instance, "died");
            }
        }

        [HarmonyPatch(
            typeof(EnemyFleshSwarmer),
            nameof(EnemyFleshSwarmer.Update))]
        private static class UpdatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyFleshSwarmer __instance)
            {
                ApplyRegeneration(__instance);
            }
        }

        private sealed class TrackedRegeneration
        {
            internal TrackedRegeneration(
                EnemyFleshSwarmer enemy)
            {
                Enemy = new WeakReference(enemy);
            }

            internal WeakReference Enemy { get; }
            internal float Timer { get; set; }
        }
    }
}
