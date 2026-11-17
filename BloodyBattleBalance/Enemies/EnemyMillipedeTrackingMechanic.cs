using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyMillipedeTrackingMechanic
    {
        private const string TargetName =
            "Enemy Forest Millipede";
        private const float WanderingSeconds = 5f;

        private sealed class TrackingState
        {
            internal bool Tracking;
            internal bool WanderClockStarted;
            internal float NextTrackingAt;
            internal bool UpdateEntered;
            internal bool HitPatchEntered;
            internal bool DamagePatchEntered;
            internal string LastGate;
        }

        private static readonly ConditionalWeakTable<
            EnemyMillipedeSpiker,
            TrackingState> States =
                new ConditionalWeakTable<
                    EnemyMillipedeSpiker,
                    TrackingState>();

        private static readonly HashSet<EnemyMillipedeSpiker> Tracked =
            new HashSet<EnemyMillipedeSpiker>();

        private static readonly FieldInfo BodyPartsField =
            AccessTools.Field(
                typeof(EnemyMillipede),
                "bodyParts");

        private static bool initialized;

        private static bool IsEnabled =>
            initialized &&
            Plugin.EnablePausedEnemyPrototypes &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B60.0] Sequence 100 tracking armed: " +
                $"wander={WanderingSeconds:F1}s, " +
                "native spikes untouched.");
            Trace(
                "module initialized: sequence=100, " +
                $"wander={WanderingSeconds:F1}s, " +
                "native spikes untouched.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled ||
                !Plugin.EnablePausedEnemyPrototypes)
            {
                RestoreAll(
                    !enabled
                        ? "difficulty disabled"
                        : "paused prototype disabled");
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            RestoreAll("plugin shutdown");
            Tracked.Clear();
        }

        internal static void NotifyPlayerWeaponHit(
            EnemyMillipedeSpiker enemy,
            string reason)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            TrackingState state;
            if (TryGetState(enemy, out state) &&
                state.Tracking)
            {
                ExitTracking(enemy, reason);
            }
        }

        internal static bool IsTracking(
            EnemyMillipedeSpiker enemy)
        {
            TrackingState state;
            return IsEnabled &&
                TryGetState(enemy, out state) &&
                state.Tracking;
        }

        private static TrackingState GetState(
            EnemyMillipedeSpiker enemy)
        {
            var state = States.GetOrCreateValue(enemy);
            Tracked.Add(enemy);
            return state;
        }

        private static bool TryGetState(
            EnemyMillipedeSpiker enemy,
            out TrackingState state)
        {
            if (enemy == null)
            {
                state = null;
                return false;
            }
            return States.TryGetValue(enemy, out state);
        }

        private static bool TryFindTrackingEnemy(
            out EnemyMillipedeSpiker trackedEnemy)
        {
            foreach (var candidate in Tracked)
            {
                if (candidate == null)
                {
                    continue;
                }

                TrackingState candidateState;
                if (States.TryGetValue(
                        candidate,
                        out candidateState) &&
                    candidateState.Tracking)
                {
                    trackedEnemy = candidate;
                    return true;
                }
            }

            trackedEnemy = null;
            return false;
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
            EnemyMillipedeSpiker enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static Health FindPlayerTarget(
            EnemyMillipedeSpiker enemy)
        {
            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            return target != null &&
                target.team == Health.Team.PlayerTeam
                    ? target
                    : null;
        }

        private static void Maintain(
            EnemyMillipedeSpiker enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var state = GetState(enemy);
            if (!state.UpdateEntered)
            {
                state.UpdateEntered = true;
                Trace(
                    $"update entered: object={enemy.GetInstanceID()}.");
            }

            if (!IsEnabled)
            {
                RestoreInstance(
                    enemy,
                    state,
                    "difficulty disabled");
                SetGate(
                    state,
                    "difficulty disabled");
                return;
            }

            if (!GameManager.RoomActive)
            {
                RestoreInstance(
                    enemy,
                    state,
                    "room inactive");
                SetGate(
                    state,
                    "room inactive");
                return;
            }

            if (enemy.health == null ||
                enemy.health.CurrentHP <= 0f)
            {
                RestoreInstance(
                    enemy,
                    state,
                    "enemy inactive");
                SetGate(
                    state,
                    "enemy inactive");
                return;
            }

            var target = FindPlayerTarget(enemy);
            if (state.Tracking)
            {
                ClearGate(state);
                if (target != null &&
                    enemy.state != null &&
                    target.transform != null)
                {
                    enemy.state.facingAngle =
                        Utils.GetAngle(
                            enemy.transform.position,
                            target.transform.position);
                }
                return;
            }

            if (target == null)
            {
                state.WanderClockStarted = false;
                SetGate(
                    state,
                    "player target unavailable");
                return;
            }

            ClearGate(state);
            if (!state.WanderClockStarted)
            {
                state.WanderClockStarted = true;
                state.NextTrackingAt =
                    Time.time + WanderingSeconds;
                Trace(
                    "wander clock started: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"trackingAt={state.NextTrackingAt:F3}.");
                return;
            }

            if (Time.time < state.NextTrackingAt)
            {
                return;
            }

            BeginTracking(enemy, state, target);
        }

        private static void CommitTrackingDirection(
            EnemyMillipedeSpiker enemy)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            TrackingState state;
            if (!TryGetState(enemy, out state) ||
                !state.Tracking)
            {
                return;
            }

            var target = FindPlayerTarget(enemy);
            if (target != null &&
                enemy.state != null &&
                target.transform != null)
            {
                enemy.state.facingAngle =
                    Utils.GetAngle(
                        enemy.transform.position,
                        target.transform.position);
            }
        }

        private static void BeginTracking(
            EnemyMillipedeSpiker enemy,
            TrackingState state,
            Health target)
        {
            state.Tracking = true;
            state.WanderClockStarted = false;
            Tracked.Add(enemy);

            if (enemy.state != null &&
                target != null &&
                target.transform != null)
            {
                enemy.state.facingAngle =
                    Utils.GetAngle(
                        enemy.transform.position,
                        target.transform.position);
            }

            Trace(
                "tracking start: " +
                $"object={enemy.GetInstanceID()}, " +
                $"target={(target != null ? target.name : "<none>")}, " +
                $"time={Time.time:F3}.");
        }

        private static void ExitTracking(
            EnemyMillipedeSpiker enemy,
            string reason)
        {
            TrackingState state;
            if (!TryGetState(enemy, out state) ||
                !state.Tracking)
            {
                return;
            }

            state.Tracking = false;
            state.WanderClockStarted = true;
            state.NextTrackingAt =
                Time.time + WanderingSeconds;
            Trace(
                "tracking exit: " +
                $"object={enemy.GetInstanceID()}, " +
                $"reason={reason}, " +
                $"next={state.NextTrackingAt:F3}.");
        }

        private static void RestoreInstance(
            EnemyMillipedeSpiker enemy,
            TrackingState state,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var wasTracking = state != null &&
                state.Tracking;
            if (state != null)
            {
                state.Tracking = false;
                state.WanderClockStarted = false;
            }
            Tracked.Remove(enemy);
            if (wasTracking)
            {
                Trace(
                    "tracking restored: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"reason={reason}.");
            }
        }

        private static void RestoreAll(string reason)
        {
            var snapshot = new List<EnemyMillipedeSpiker>();
            foreach (var trackedEnemy in Tracked)
            {
                snapshot.Add(trackedEnemy);
            }
            foreach (var enemy in snapshot)
            {
                if (enemy == null)
                {
                    continue;
                }

                TrackingState state;
                if (!States.TryGetValue(enemy, out state))
                {
                    state = new TrackingState();
                }
                RestoreInstance(enemy, state, reason);
                States.Remove(enemy);
            }
            Tracked.Clear();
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

            var spellOwnership =
                attacker.GetComponent<ISpellOwning>();
            var spellOwner = spellOwnership != null
                ? spellOwnership.GetOwner()
                : Health.GetSpellOwner(attacker);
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

        private static void SetGate(
            TrackingState state,
            string reason)
        {
            if (state == null ||
                string.Equals(
                    state.LastGate,
                    reason,
                    StringComparison.Ordinal))
            {
                return;
            }

            state.LastGate = reason;
            Trace($"gate: {reason}.");
        }

        private static void ClearGate(
            TrackingState state)
        {
            if (state != null)
            {
                state.LastGate = null;
            }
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
                        "3b60.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipede),
            nameof(EnemyMillipede.OnEnable))]
        private static class EnemyOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipede __instance)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsTarget(enemy))
                {
                    return;
                }

                States.Remove(enemy);
                Tracked.Remove(enemy);
                Trace(
                    "target component enabled: " +
                    $"object={enemy.GetInstanceID()}.");
            }
        }

        [HarmonyPatch(
            typeof(UnitObject),
            nameof(UnitObject.OnDisable))]
        private static class EnemyOnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                UnitObject __instance)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsTarget(enemy))
                {
                    return;
                }

                TrackingState state;
                if (TryGetState(enemy, out state))
                {
                    RestoreInstance(
                        enemy,
                        state,
                        "component disabled");
                }
                States.Remove(enemy);
                Tracked.Remove(enemy);
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipedeSpiker),
            nameof(EnemyMillipedeSpiker.Update))]
        private static class EnemyUpdatePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyMillipedeSpiker __instance)
            {
                Maintain(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipedeSpiker __instance)
            {
                CommitTrackingDirection(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipede),
            nameof(EnemyMillipede.OnHit))]
        private static class EnemyOnHitPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyMillipede __instance,
                GameObject Attacker)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsTarget(enemy))
                {
                    return;
                }

                var state = GetState(enemy);
                if (!state.HitPatchEntered)
                {
                    state.HitPatchEntered = true;
                    Trace(
                        "hit patch invoked: " +
                        $"object={enemy.GetInstanceID()}.");
                }

            }
        }

        [HarmonyPatch(
            typeof(EnemyMillipede),
            "OnDamageTriggerEnter")]
        private static class EnemyDamageTriggerPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyMillipede __instance,
                Collider2D collider)
            {
                var enemy =
                    __instance as EnemyMillipedeSpiker;
                if (!IsTarget(enemy))
                {
                    return true;
                }

                var state = GetState(enemy);
                if (!state.DamagePatchEntered)
                {
                    state.DamagePatchEntered = true;
                    Trace(
                        "damage trigger patch invoked: " +
                        $"object={enemy.GetInstanceID()}.");
                }

                if (collider == null)
                {
                    return true;
                }

                var targetHealth =
                    collider.GetComponent<Health>();
                var bodyParts =
                    BodyPartsField != null
                        ? BodyPartsField.GetValue(
                            __instance) as Health[]
                        : null;
                var isBodyPart =
                    targetHealth != null &&
                    bodyParts != null &&
                    Array.IndexOf(
                        bodyParts,
                        targetHealth) >= 0;
                Trace(
                    "[DEBUG-3b600] native spike trigger: " +
                    $"object={enemy.GetInstanceID()}, " +
                    $"collider={collider.name}, " +
                    $"colliderParent=" +
                    $"{(collider.transform.parent != null ? collider.transform.parent.name : "<none>")}, " +
                    $"target=" +
                    $"{(targetHealth != null ? targetHealth.name : "<none>")}, " +
                    $"team=" +
                    $"{(targetHealth != null ? targetHealth.team.ToString() : "<none>")}, " +
                    $"hp=" +
                    $"{(targetHealth != null ? targetHealth.CurrentHP : -1f):F2}, " +
                    $"bodyPart={isBodyPart}, " +
                    $"tracking={state.Tracking}.");

                if (state.Tracking &&
                    targetHealth != null &&
                    targetHealth.team == Health.Team.PlayerTeam &&
                    !isBodyPart)
                {
                    ExitTracking(
                        enemy,
                        "100 hit player");
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
        private static class PlayerDamageTracePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                Health __instance,
                GameObject Attacker,
                float Damage,
                Health.AttackTypes AttackType,
                bool dealDamageImmediately,
                Health.AttackFlags AttackFlags,
                out float __state)
            {
                __state =
                    IsEnabled &&
                    __instance != null &&
                    __instance.team == Health.Team.PlayerTeam
                    ? __instance.CurrentHP
                    : 0f;

                EnemyMillipedeSpiker trackedEnemy;
                if (!IsEnabled ||
                    __instance == null ||
                    __instance.team != Health.Team.PlayerTeam ||
                    !TryFindTrackingEnemy(out trackedEnemy))
                {
                    return;
                }

                Trace(
                    "[DEBUG-3b600] player damage enter: " +
                    $"trackedObject=" +
                    $"{trackedEnemy.GetInstanceID()}, " +
                    $"target={__instance.name}, " +
                    $"attacker=" +
                    $"{(Attacker != null ? Attacker.name : "<null>")}, " +
                    $"attacker100=" +
                    $"{(ResolveEnemy(Attacker) != null)}, " +
                    $"damage={Damage:F2}, " +
                    $"type={AttackType}, " +
                    $"immediate={dealDamageImmediately}, " +
                    $"flags={AttackFlags}, " +
                    $"hp={__state:F2}, " +
                    $"enabled={__instance.enabled}, " +
                    $"invincible={__instance.invincible}, " +
                    $"untouchable={__instance.untouchable}.");
            }

            [HarmonyPostfix]
            private static void Postfix(
                Health __instance,
                GameObject Attacker,
                float Damage,
                Health.AttackTypes AttackType,
                bool dealDamageImmediately,
                float __state)
            {
                EnemyMillipedeSpiker trackedEnemy;
                if (!IsEnabled ||
                    __instance == null ||
                    __instance.team != Health.Team.PlayerTeam ||
                    !TryFindTrackingEnemy(
                        out trackedEnemy))
                {
                    return;
                }

                var enemy = ResolveEnemy(Attacker);
                Trace(
                    "[DEBUG-3b600] player damage result: " +
                    $"trackedObject=" +
                    $"{trackedEnemy.GetInstanceID()}, " +
                    $"attacker=" +
                    $"{(Attacker != null ? Attacker.name : "<null>")}, " +
                    $"resolved100=" +
                    $"{(enemy != null ? enemy.GetInstanceID().ToString() : "<none>")}, " +
                    $"damage={Damage:F2}, " +
                    $"type={AttackType}, " +
                    $"immediate={dealDamageImmediately}, " +
                    $"hp={__state:F2}->" +
                    $"{__instance.CurrentHP:F2}, " +
                    $"queueAfter=" +
                    $"{(__instance.damageEventQueue != null ? "yes" : "no")}.");

            }
        }

        private static EnemyMillipedeSpiker ResolveEnemy(
            GameObject source)
        {
            if (source == null)
            {
                return null;
            }

            var enemy =
                source.GetComponent<EnemyMillipedeSpiker>() ??
                source.GetComponentInParent<
                    EnemyMillipedeSpiker>();
            return IsTarget(enemy) ? enemy : null;
        }

        [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
        private static class PlayerDamageToEnemyPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                Health __instance,
                out float __state)
            {
                __state =
                    IsEnabled &&
                    __instance != null &&
                    __instance.team == Health.Team.Team2
                    ? __instance.CurrentHP
                    : 0f;
            }

            [HarmonyPostfix]
            private static void Postfix(
                Health __instance,
                GameObject Attacker,
                bool __result,
                float __state)
            {
                if (!IsEnabled ||
                    !__result ||
                    __instance == null ||
                    __instance.CurrentHP >= __state ||
                    __instance.team != Health.Team.Team2 ||
                    FindPlayerAttacker(Attacker) == null)
                {
                    return;
                }

                var enemy =
                    __instance.GetComponent<EnemyMillipedeSpiker>() ??
                    __instance.GetComponentInParent<
                        EnemyMillipedeSpiker>();
                if (!IsTarget(enemy))
                {
                    return;
                }

                TrackingState state;
                if (TryGetState(enemy, out state) &&
                    state.Tracking)
                {
                    ExitTracking(
                        enemy,
                        "player attack damaged 100");
                }
            }
        }
    }
}
