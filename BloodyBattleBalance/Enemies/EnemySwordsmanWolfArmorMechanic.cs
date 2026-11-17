using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySwordsmanWolfArmorMechanic
    {
        private const string TargetName = "Enemy Swordsman Wolf";
        private const string ArmoredSkin = "Wolf_Swordsman";
        private const float BodyEffectDuration = 0.7f;

        private static readonly ConditionalWeakTable<
            EnemySwordsmanWolf,
            ArmorState> States =
                new ConditionalWeakTable<
                    EnemySwordsmanWolf,
                    ArmorState>();

        private static readonly List<EnemySwordsmanWolf>
            ActiveEnemies =
                new List<EnemySwordsmanWolf>(4);

        private static readonly FieldInfo RageActiveField =
            AccessTools.Field(
                typeof(EnemySwordsmanWolf),
                "rageActive");

        private static readonly FieldInfo EnragingField =
            AccessTools.Field(
                typeof(EnemySwordsmanWolf),
                "enraging");

        private static readonly FieldInfo CanEnrageField =
            AccessTools.Field(
                typeof(EnemySwordsmanWolf),
                "canEnrage");

        private static readonly FieldInfo HelmetField =
            AccessTools.Field(
                typeof(EnemySwordsmanWolf),
                "helmet");

        private static readonly FieldInfo RageParticleField =
            AccessTools.Field(
                typeof(EnemySwordsmanWolf),
                "rageParticle");

        private static bool initialized;

        private sealed class ArmorState
        {
            internal EnemySwordsmanWolfArmorDriver Driver;
            internal GameObject ArmorTemplate;
            internal Coroutine BodyEffectCoroutine;
            internal bool ValuesCaptured;
            internal bool ArmorBroken;
            internal bool BodyEffectRunning;
            internal float OriginalMaxSpeed;
            internal float OriginalSpeedMultiplier;
            internal Vector3 OriginalSpineLocalScale;
        }

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B76.0] Wolf Swordsman armor recovery armed: " +
                "body flash only.");
            Trace(
                "module initialized: body flash only.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                StopAll("difficulty disabled");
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

                EnsurePrepared(enemy);
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            StopAll("plugin shutdown");
            ActiveEnemies.Clear();
        }

        private static ArmorState GetState(
            EnemySwordsmanWolf enemy)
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

        private static bool IsTarget(
            EnemySwordsmanWolf enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static bool GetBool(
            FieldInfo field,
            EnemySwordsmanWolf enemy)
        {
            return field != null &&
                field.GetValue(enemy) is bool value &&
                value;
        }

        private static void EnsurePrepared(
            EnemySwordsmanWolf enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            CaptureOriginalValues(enemy, state);
            EnsureDriver(enemy, state);
            EnsureArmorTemplate(enemy, state);
        }

        private static void CaptureOriginalValues(
            EnemySwordsmanWolf enemy,
            ArmorState state)
        {
            if (state.ValuesCaptured)
            {
                return;
            }

            state.OriginalMaxSpeed = enemy.maxSpeed;
            state.OriginalSpeedMultiplier =
                enemy.SpeedMultiplier;
            state.OriginalSpineLocalScale =
                enemy.Spine != null
                    ? enemy.Spine.transform.localScale
                    : Vector3.one;
            state.ValuesCaptured = true;
        }

        private static void EnsureDriver(
            EnemySwordsmanWolf enemy,
            ArmorState state)
        {
            if (state.Driver == null)
            {
                state.Driver =
                    enemy.GetComponent<EnemySwordsmanWolfArmorDriver>();
            }

            if (state.Driver == null)
            {
                state.Driver =
                    enemy.gameObject
                        .AddComponent<EnemySwordsmanWolfArmorDriver>();
            }

            if (state.Driver != null)
            {
                state.Driver.Enemy = enemy;
                state.Driver.enabled = initialized && IsEnabled;
            }
        }

        private static void EnsureArmorTemplate(
            EnemySwordsmanWolf enemy,
            ArmorState state)
        {
            if (state.ArmorTemplate != null)
            {
                return;
            }

            var helmet =
                HelmetField?.GetValue(enemy) as GameObject;
            if (helmet == null)
            {
                return;
            }

            state.ArmorTemplate = UnityEngine.Object.Instantiate(
                helmet,
                enemy.transform);
            state.ArmorTemplate.name =
                "3B76.0 Armor Template";
            state.ArmorTemplate.SetActive(false);
        }

        private static void PrepareNativeHelmet(
            EnemySwordsmanWolf enemy,
            ArmorState state)
        {
            EnsureArmorTemplate(enemy, state);
            if (state.ArmorTemplate == null)
            {
                Trace(
                    "armor break visual unavailable: " +
                    $"enemy={enemy.name}.");
                return;
            }

            var breakHelmet =
                UnityEngine.Object.Instantiate(
                    state.ArmorTemplate,
                    enemy.transform) as GameObject;
            if (breakHelmet == null)
            {
                return;
            }

            breakHelmet.name = "3B76.0 Broken Helmet";
            breakHelmet.transform.localPosition =
                state.ArmorTemplate.transform.localPosition;
            breakHelmet.transform.localRotation =
                state.ArmorTemplate.transform.localRotation;
            breakHelmet.transform.localScale =
                state.ArmorTemplate.transform.localScale;
            breakHelmet.SetActive(false);
            HelmetField.SetValue(enemy, breakHelmet);
        }

        private static bool ShouldPrepareArmorBreak(
            EnemySwordsmanWolf enemy,
            Health.AttackFlags attackFlags)
        {
            return enemy != null &&
                enemy.health != null &&
                enemy.health.HP <= 0f &&
                !GetBool(RageActiveField, enemy) &&
                !GetBool(EnragingField, enemy) &&
                GetBool(CanEnrageField, enemy) &&
                !attackFlags.HasFlag(
                    Health.AttackFlags.ForceKill);
        }

        private static void BeginArmorBroken(
            EnemySwordsmanWolf enemy,
            ArmorState state)
        {
            state.ArmorBroken = true;
            Plugin.DebugLog(
                "[3B76.0] Wolf Swordsman armor broken: " +
                $"enemy={enemy.name}, hp={enemy.health.HP:F2}.");
            Trace(
                "armor broken: " +
                $"enemy={enemy.name}, hp={enemy.health.HP:F2}.");
        }

        private static bool TryBeginRearmor(
            EnemySwordsmanWolf enemy,
            Health target)
        {
            if (!initialized ||
                !IsEnabled ||
                !IsTarget(enemy) ||
                target == null ||
                target.team != Health.Team.PlayerTeam ||
                !target.isPlayer)
            {
                return false;
            }

            var state = GetState(enemy);
            if (!state.ArmorBroken ||
                !GetBool(RageActiveField, enemy))
            {
                return false;
            }

            EnsurePrepared(enemy);
            if (state.ArmorTemplate == null ||
                enemy.Spine == null ||
                state.Driver == null)
            {
                Trace(
                    "armor recovery rejected: " +
                    $"enemy={enemy.name}, " +
                    $"template={state.ArmorTemplate != null}, " +
                    $"spine={enemy.Spine != null}, " +
                    $"driver={state.Driver != null}.");
                return false;
            }

            state.ArmorBroken = false;
            enemy.health.HP = enemy.health.totalHP;
            var hpBar = enemy.GetComponent<ShowHPBar>();
            if (hpBar != null)
            {
                hpBar.ForceUpdate();
            }

            ApplyArmoredState(enemy, state);
            Plugin.DebugLog(
                "[3B76.0] Wolf Swordsman bite consumed armor cycle: " +
                $"enemy={enemy.name}, " +
                $"hp={enemy.health.HP:F2}/{enemy.health.totalHP:F2}, " +
                "bodyFlash=true.");
            Trace(
                "actual player HP loss consumed armor cycle; " +
                "full heal and armor restored: " +
                $"enemy={enemy.name}, " +
                $"hp={enemy.health.HP:F2}/{enemy.health.totalHP:F2}, " +
                "bodyFlash=true.");
            return true;
        }

        private static void ApplyArmoredState(
            EnemySwordsmanWolf enemy,
            ArmorState state)
        {
            var rageParticle =
                RageParticleField?.GetValue(enemy) as GameObject;
            if (enemy.Spine != null)
            {
                enemy.Spine.transform.localScale =
                    state.OriginalSpineLocalScale;
                enemy.Spine.Skeleton.SetSkin(ArmoredSkin);
                enemy.Spine.Skeleton.SetSlotsToSetupPose();
                if (enemy.state != null &&
                    enemy.state.CURRENT_STATE ==
                        StateMachine.State.Idle)
                {
                    enemy.Spine.AnimationState.SetAnimation(
                        0,
                        "idle",
                        true);
                }
            }
            enemy.maxSpeed = state.OriginalMaxSpeed;
            enemy.SpeedMultiplier =
                state.OriginalSpeedMultiplier;
            enemy.health.invincible = false;
            enemy.health.IsDeflecting = false;
            RageActiveField?.SetValue(enemy, false);
            EnragingField?.SetValue(enemy, false);
            if (enemy.SimpleSpineFlash != null)
            {
                enemy.SimpleSpineFlash.FlashFillRed(1f);
            }
            StartBodyArmorEffect(
                enemy,
                state,
                rageParticle);
        }

        private static void StartBodyArmorEffect(
            EnemySwordsmanWolf enemy,
            ArmorState state,
            GameObject rageParticle)
        {
            if (rageParticle == null ||
                state.Driver == null)
            {
                Trace(
                    "body armor effect unavailable: " +
                    $"enemy={enemy.name}, " +
                    $"particle={rageParticle != null}, " +
                    $"driver={state.Driver != null}.");
                return;
            }

            var particles =
                rageParticle.GetComponentsInChildren<ParticleSystem>(
                    true);
            for (var index = 0;
                 index < particles.Length;
                 index++)
            {
                particles[index].Stop(
                    true,
                    ParticleSystemStopBehavior
                        .StopEmittingAndClear);
                particles[index].Play(true);
            }
            rageParticle.SetActive(true);
            state.BodyEffectRunning = true;
            state.BodyEffectCoroutine =
                state.Driver.StartCoroutine(
                    BodyArmorEffectRoutine(
                        enemy,
                        state,
                        rageParticle));
            Trace(
                "body armor particle burst started: " +
                $"enemy={enemy.name}, " +
                $"particleSystems={particles.Length}, " +
                $"duration={BodyEffectDuration:F2}s.");
        }

        private static IEnumerator BodyArmorEffectRoutine(
            EnemySwordsmanWolf enemy,
            ArmorState state,
            GameObject rageParticle)
        {
            yield return new WaitForSeconds(BodyEffectDuration);
            state.BodyEffectCoroutine = null;
            state.BodyEffectRunning = false;
            if (rageParticle != null)
            {
                rageParticle.SetActive(false);
            }
            if (enemy != null &&
                enemy.SimpleSpineFlash != null)
            {
                enemy.SimpleSpineFlash.FlashWhite(false, 0.5f);
            }
            Trace(
                "body armor particle burst completed: " +
                $"enemy={(enemy != null ? enemy.name : "<null>")}.");
        }

        private static void StopArmorCycle(
            EnemySwordsmanWolf enemy,
            ArmorState state,
            string reason)
        {
            if (enemy == null || state == null)
            {
                return;
            }

            var hadActiveCycle =
                state.ArmorBroken;
            var hadBodyEffect =
                state.BodyEffectRunning;
            if (state.BodyEffectCoroutine != null &&
                state.Driver != null)
            {
                state.Driver.StopCoroutine(
                    state.BodyEffectCoroutine);
            }
            state.BodyEffectCoroutine = null;
            state.BodyEffectRunning = false;
            state.ArmorBroken = false;

            if (state.ValuesCaptured)
            {
                enemy.maxSpeed = state.OriginalMaxSpeed;
                enemy.SpeedMultiplier =
                    state.OriginalSpeedMultiplier;
                if (hadActiveCycle &&
                    enemy.Spine != null)
                {
                    enemy.Spine.transform.localScale =
                        state.OriginalSpineLocalScale;
                    enemy.Spine.Skeleton.SetSkin(ArmoredSkin);
                    enemy.Spine.Skeleton.SetSlotsToSetupPose();
                }
            }
            if (hadActiveCycle || hadBodyEffect)
            {
                var rageParticle =
                    RageParticleField?.GetValue(enemy)
                        as GameObject;
                if (rageParticle != null)
                {
                    rageParticle.SetActive(false);
                }
            }
            RageActiveField?.SetValue(enemy, false);
            EnragingField?.SetValue(enemy, false);
            if (enemy.health != null)
            {
                enemy.health.invincible = false;
                enemy.health.IsDeflecting = false;
            }
            Trace(
                "armor cycle stopped: " +
                $"enemy={enemy.name}, reason={reason}.");
        }

        private static void StopAll(string reason)
        {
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

                var state = GetState(enemy);
                StopArmorCycle(
                    enemy,
                    state,
                    reason);
                if (state.Driver != null)
                {
                    state.Driver.enabled = false;
                }
            }
        }

        private static void ObserveEnable(
            EnemySwordsmanWolf enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            if (!ActiveEnemies.Contains(enemy))
            {
                ActiveEnemies.Add(enemy);
            }

            var state = GetState(enemy);
            EnsurePrepared(enemy);
            var preserveBrokenState =
                state.ArmorBroken &&
                GetBool(RageActiveField, enemy) &&
                enemy.health != null &&
                enemy.health.HP > 0f;
            if (preserveBrokenState)
            {
                Plugin.DebugLog(
                    "[3B76.0] Wolf Swordsman armor cycle preserved " +
                    $"through disable: enemy={enemy.name}.");
                Trace(
                    "armor cycle preserved through disable: " +
                    $"enemy={enemy.name}.");
                return;
            }

            state.ArmorBroken = false;
            if (enemy.Spine != null)
            {
                enemy.Spine.Skeleton.SetSkin(ArmoredSkin);
                enemy.Spine.Skeleton.SetSlotsToSetupPose();
            }
            Plugin.DebugLog(
                "[3B76.0] Wolf Swordsman instance enabled: " +
                $"enemy={enemy.name}, active={IsEnabled}.");
            Trace(
                $"instance enabled: enemy={enemy.name}, " +
                $"active={IsEnabled}.");
        }

        private static void ObserveDisable(
            EnemySwordsmanWolf enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            var preserveBrokenState =
                state.ArmorBroken &&
                GetBool(RageActiveField, enemy) &&
                enemy.health != null &&
                enemy.health.HP > 0f;
            if (preserveBrokenState)
            {
                Trace(
                    "armor cycle preserved on enemy disable: " +
                    $"enemy={enemy.name}.");
            }
            else
            {
                StopArmorCycle(
                    enemy,
                    state,
                    "enemy disabled");
            }
            ActiveEnemies.Remove(enemy);
        }

        private static bool TryGetPlayerHealth(
            Collider2D collider,
            out Health health)
        {
            health = collider != null
                ? collider.GetComponent<Health>()
                : null;
            return health != null &&
                health.team == Health.Team.PlayerTeam &&
                health.isPlayer;
        }

        private static void Trace(string message)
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
                        "3b76.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemySwordsmanWolf),
            nameof(EnemySwordsmanWolf.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySwordsmanWolf __instance)
            {
                ObserveEnable(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySwordsmanWolf),
            nameof(EnemySwordsmanWolf.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySwordsmanWolf __instance)
            {
                ObserveDisable(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemySwordsmanWolf),
            nameof(EnemySwordsmanWolf.OnDieEarly))]
        private static class ArmorBreakPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemySwordsmanWolf __instance,
                GameObject Attacker,
                Health.AttackFlags AttackFlags,
                out bool __state)
            {
                __state = false;
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance) ||
                    !ShouldPrepareArmorBreak(
                        __instance,
                        AttackFlags))
                {
                    return;
                }

                var state = GetState(__instance);
                EnsurePrepared(__instance);
                PrepareNativeHelmet(__instance, state);
                __state = true;
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemySwordsmanWolf __instance,
                bool __state)
            {
                if (!__state ||
                    __instance == null ||
                    !GetBool(RageActiveField, __instance))
                {
                    return;
                }

                BeginArmorBroken(
                    __instance,
                    GetState(__instance));
            }
        }

        [HarmonyPatch(
            typeof(EnemySwordsmanWolf),
            "OnDamageTriggerEnter")]
        private static class BiteContactPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemySwordsmanWolf __instance,
                Collider2D collider)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance) ||
                    !TryGetPlayerHealth(
                        collider,
                        out var targetHealth))
                {
                    return;
                }

                var state = GetState(__instance);
                if (!state.ArmorBroken ||
                    !GetBool(RageActiveField, __instance))
                {
                    return;
                }

                Trace(
                    "bite damage queued; waiting for actual HP loss: " +
                    $"enemy={__instance.name}, " +
                    $"player={targetHealth.name}, " +
                    $"hp={targetHealth.HP:F2}.");
            }
        }

        [HarmonyPatch(
            typeof(Health),
            nameof(Health.DealDamage))]
        private static class ActualPlayerDamagePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                Health __instance,
                bool dealDamageImmediately,
                out float __state)
            {
                __state =
                    __instance != null &&
                    dealDamageImmediately &&
                    __instance.team == Health.Team.PlayerTeam &&
                    __instance.isPlayer
                        ? __instance.HP
                        : float.NaN;
            }

            [HarmonyPostfix]
            private static void Postfix(
                Health __instance,
                GameObject Attacker,
                bool dealDamageImmediately,
                float __state)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !dealDamageImmediately ||
                    __instance == null ||
                    __instance.team != Health.Team.PlayerTeam ||
                    !__instance.isPlayer ||
                    Attacker == null ||
                    float.IsNaN(__state))
                {
                    return;
                }

                var afterHP = __instance.HP;
                if (afterHP >= __state)
                {
                    return;
                }

                var enemy =
                    Attacker.GetComponent<EnemySwordsmanWolf>();
                if (!IsTarget(enemy))
                {
                    return;
                }

                var state = GetState(enemy);
                if (!state.ArmorBroken ||
                    !GetBool(RageActiveField, enemy))
                {
                    return;
                }

                Trace(
                    "actual player HP loss observed: " +
                    $"enemy={enemy.name}, " +
                    $"player={__instance.name}, " +
                    $"hp={__state:F2}->{afterHP:F2}.");
                TryBeginRearmor(enemy, __instance);
            }
        }
    }

    internal sealed class EnemySwordsmanWolfArmorDriver :
        MonoBehaviour
    {
        internal EnemySwordsmanWolf Enemy;
    }
}
