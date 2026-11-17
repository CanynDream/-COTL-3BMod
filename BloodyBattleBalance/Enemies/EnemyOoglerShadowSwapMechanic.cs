using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine.Unity.Examples;
using System;
using System.Collections;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyOoglerShadowSwapMechanic
    {
        private const float SwapChance = 0.5f;

        private delegate IEnumerator InstanceRoutine(
            EnemyOogler enemy);

        private delegate IEnumerator CloneAttackRoutine(
            EnemyOogler enemy,
            Health target);

        private sealed class ShadowSwapState
        {
            internal bool GhostBaseColorCaptured;
            internal Color GhostBaseColor = Color.white;
            internal bool HasSwapped;
            internal float DamageGraceUntil;
            internal int SwapCount;
        }

        private sealed class ForcedMeleeState
        {
            internal bool Active;
            internal bool InterruptBlockedLogged;
        }

        private static readonly ConditionalWeakTable<
            EnemyOogler,
            ShadowSwapState> States =
                new ConditionalWeakTable<
                    EnemyOogler,
                    ShadowSwapState>();

        private static readonly ConditionalWeakTable<
            EnemyOogler,
            ForcedMeleeState> ForcedMeleeStates =
                new ConditionalWeakTable<
                    EnemyOogler,
                    ForcedMeleeState>();

        private static readonly InstanceRoutine NativeFightPlayer =
            CreateInstanceRoutine("FightPlayer");

        private static readonly CloneAttackRoutine NativeCloneAttack =
            CreateCloneAttackRoutine("CloneAttack");

        private static bool initialized;
        private static bool shuttingDown;

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            Trace(
                "module initialized: " +
                "trigger=player-hit, " +
                $"chance={SwapChance:P0}, " +
                "cooldown=4.3s.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            Trace(
                "difficulty state changed: " +
                $"enabled={enabled}.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            initialized = false;
            Trace("module shut down.");
        }

        private static ShadowSwapState GetState(
            EnemyOogler shadow)
        {
            return States.GetOrCreateValue(shadow);
        }

        private static InstanceRoutine
            CreateInstanceRoutine(string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemyOogler),
                methodName);
            return method == null
                ? null
                : (InstanceRoutine)
                    Delegate.CreateDelegate(
                        typeof(InstanceRoutine),
                        method);
        }

        private static CloneAttackRoutine
            CreateCloneAttackRoutine(string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemyOogler),
                methodName,
                new[]
                {
                    typeof(Health)
                });
            return method == null
                ? null
                : (CloneAttackRoutine)
                    Delegate.CreateDelegate(
                        typeof(CloneAttackRoutine),
                        method);
        }

        private static EnemyOogler ResolveOrigin(
            EnemyOogler shadow)
        {
            if (shadow == null ||
                shadow.cloneParentHealth == null)
            {
                return null;
            }

            var origin =
                shadow.cloneParentHealth
                    .GetComponent<EnemyOogler>();
            if (origin == null ||
                origin.IsClone ||
                !EnemyOoglerTeleportAttackMechanic
                    .IsOriginalTargetForSwap(origin) ||
                origin.health == null ||
                origin.health.HP <= 0f)
            {
                return null;
            }

            return origin;
        }

        private static PlayerFarming FindPlayerAttacker(
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (attacker == null ||
                !IsPlayerWeaponDamage(attackType))
            {
                return null;
            }

            var player =
                attacker.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player =
                    attacker.GetComponentInParent<
                        PlayerFarming>();
            }
            if (player != null)
            {
                return player;
            }

            var thrownAxe =
                attacker.GetComponentInParent<ThrownAxe>();
            if (thrownAxe != null)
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
                    return owner.GetComponent<PlayerFarming>();
                }
            }

            if (attackType == Health.AttackTypes.Bullet)
            {
                var spellOwner =
                    Health.GetSpellOwner(attacker);
                if (spellOwner != null)
                {
                    return spellOwner
                        .GetComponent<PlayerFarming>();
                }
            }

            return null;
        }

        private static bool IsPlayerWeaponDamage(
            Health.AttackTypes attackType)
        {
            switch (attackType)
            {
                case Health.AttackTypes.Melee:
                case Health.AttackTypes.Heavy:
                case Health.AttackTypes.Projectile:
                case Health.AttackTypes.Bullet:
                case Health.AttackTypes.NoKnockBack:
                    return true;
                default:
                    return false;
            }
        }

        internal static bool OnShadowDamage(
            Health victim,
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (!IsEnabled || victim == null)
            {
                return true;
            }

            var shadow =
                victim.GetComponent<EnemyOogler>();
            if (!EnemyOoglerTeleportAttackMechanic
                .IsGeneratedShadow(shadow))
            {
                return true;
            }

            var state = GetState(shadow);
            if (state.DamageGraceUntil > Time.time)
            {
                return false;
            }
            if (state.HasSwapped)
            {
                return true;
            }

            var player =
                FindPlayerAttacker(attacker, attackType);
            if (player == null)
            {
                return true;
            }

            var origin = ResolveOrigin(shadow);
            if (origin == null)
            {
                Trace(
                    "shadow hit swap skipped with unavailable origin: " +
                    $"shadow={shadow.name}.");
                return true;
            }

            var roll = UnityEngine.Random.value;
            Trace(
                "shadow hit swap roll: " +
                $"origin={origin.name}, shadow={shadow.name}, " +
                $"attackType={attackType}, roll={roll:F4}, " +
                $"threshold={SwapChance:F2}.");
            if (roll >= SwapChance)
            {
                return true;
            }

            return ExecuteShadowSwap(shadow, origin, player)
                ? false
                : true;
        }

        private static bool ExecuteShadowSwap(
            EnemyOogler shadow,
            EnemyOogler origin,
            PlayerFarming player)
        {
            if (!EnemyOoglerTeleportAttackMechanic
                .TryPrepareOriginForShadowSwap(
                    origin,
                    "shadow hit swap"))
            {
                return false;
            }

            var state = GetState(shadow);
            state.HasSwapped = true;
            state.DamageGraceUntil = Time.time + 0.2f;
            var originBefore = origin.transform.position;
            var shadowBefore = shadow.transform.position;
            var originRigidbodyBefore =
                GetRigidbodyPosition(origin, originBefore);
            var shadowRigidbodyBefore =
                GetRigidbodyPosition(shadow, shadowBefore);
            Trace(
                "shadow hit swap coordinates before: " +
                $"origin={origin.name}, shadow={shadow.name}, " +
                $"originId={origin.GetInstanceID()}, " +
                $"shadowId={shadow.GetInstanceID()}, " +
                $"originTransform={originBefore}, " +
                $"originRigidbody={originRigidbodyBefore}, " +
                $"shadowTransform={shadowBefore}, " +
                $"shadowRigidbody={shadowRigidbodyBefore}.");
            SwapPositions(origin, shadow);
            var originAfter = origin.transform.position;
            var shadowAfter = shadow.transform.position;
            Trace(
                "shadow hit swap coordinates after: " +
                $"originTransform={originAfter}, " +
                $"originRigidbody={GetRigidbodyPosition(origin, originAfter)}, " +
                $"shadowTransform={shadowAfter}, " +
                $"shadowRigidbody={GetRigidbodyPosition(shadow, shadowAfter)}, " +
                $"distanceToOriginBefore=" +
                $"{Vector3.Distance(shadowAfter, originBefore):F4}, " +
                $"distanceToShadowBefore=" +
                $"{Vector3.Distance(originAfter, shadowBefore):F4}.");
            RestartShadowAttack(
                shadow,
                player.health,
                "after swap");
            StartForcedMelee(origin, player);
            BeginSwapDiagnostics(
                shadow,
                origin,
                state.SwapCount + 1);
            state.SwapCount++;
            Trace(
                "shadow hit swap succeeded: " +
                $"origin={origin.name}, shadow={shadow.name}, " +
                $"originNewPosition={origin.transform.position}, " +
                $"shadowNewPosition={shadow.transform.position}, " +
                $"count={state.SwapCount}.");
            return true;
        }

        private static void SwapPositions(
            EnemyOogler origin,
            EnemyOogler shadow)
        {
            var originPosition = origin.transform.position;
            var shadowPosition = shadow.transform.position;

            origin.ClearPaths();
            shadow.ClearPaths();
            SetWorldPosition(origin, shadowPosition);
            SetWorldPosition(shadow, originPosition);
            Physics2D.SyncTransforms();

            origin.UsePathing = true;
            origin.SeperateObject = true;
            origin.DisableForces = false;
            if (origin.state != null)
            {
                origin.state.CURRENT_STATE =
                    StateMachine.State.Idle;
            }
        }

        private static void RestartShadowAttack(
            EnemyOogler shadow,
            Health target,
            string reason)
        {
            // Discard only the pre-swap attack progress. HasSwapped prevents
            // this same lifecycle from restarting again.
            shadow.StopAllCoroutines();
            EnemyOoglerTeleportAttackMechanic.SetMyState(
                shadow,
                0);
            ResetShadowVisualState(shadow);

            if (target == null ||
                NativeCloneAttack == null)
            {
                Trace(
                    "shadow attack reset failed: " +
                    $"shadow={shadow.name}, " +
                    $"reason={reason}, " +
                    $"target={target != null}, " +
                    $"routine={NativeCloneAttack != null}.");
                return;
            }

            shadow.StartCoroutine(
                StartShadowAttackAfterFrame(
                    shadow,
                    target,
                    reason));
            Trace(
                "shadow attack state reset: " +
                $"shadow={shadow.name}, " +
                $"shadowId={shadow.GetInstanceID()}, " +
                $"reason={reason}, " +
                $"animation=" +
                $"{(shadow.Spine != null ? shadow.Spine.AnimationName : "<null>")}, " +
                $"state={EnemyOoglerTeleportAttackMechanic.GetMyStateForDiagnostics(shadow)}.");
        }

        private static void ResetShadowVisualState(
            EnemyOogler shadow)
        {
            if (shadow.damageColliderEvents != null)
            {
                shadow.damageColliderEvents.SetActive(false);
            }
            if (shadow.ghostDeathParticles != null &&
                shadow.ghostDeathParticles.isPlaying)
            {
                shadow.ghostDeathParticles.Stop(
                    true,
                    ParticleSystemStopBehavior
                        .StopEmittingAndClear);
            }
            if (shadow.Spine != null &&
                shadow.Spine.Skeleton != null)
            {
                shadow.Spine.Skeleton.A = 1f;
                shadow.Spine.AnimationState.ClearTrack(0);
                if (!string.IsNullOrEmpty(shadow.idleAnim))
                {
                    shadow.Spine.AnimationState.SetAnimation(
                        0,
                        shadow.idleAnim,
                        true);
                }
            }

            var skeletonGhost =
                shadow.GetComponentInChildren<SkeletonGhost>(
                    true);
            if (skeletonGhost != null)
            {
                var state = GetState(shadow);
                if (!state.GhostBaseColorCaptured)
                {
                    state.GhostBaseColor =
                        skeletonGhost.color;
                    state.GhostBaseColorCaptured = true;
                }
                skeletonGhost.color =
                    state.GhostBaseColor;
            }
        }

        private static void CaptureShadowBaseColor(
            EnemyOogler shadow)
        {
            if (!EnemyOoglerTeleportAttackMechanic
                .IsGeneratedShadow(shadow))
            {
                return;
            }

            var state = GetState(shadow);
            if (state.GhostBaseColorCaptured)
            {
                return;
            }

            var skeletonGhost =
                shadow.GetComponentInChildren<SkeletonGhost>(
                    true);
            if (skeletonGhost == null)
            {
                return;
            }

            state.GhostBaseColor =
                skeletonGhost.color;
            state.GhostBaseColorCaptured = true;
        }

        private static IEnumerator
            StartShadowAttackAfterFrame(
                EnemyOogler shadow,
                Health target,
                string reason)
        {
            yield return new WaitForEndOfFrame();
            if (shadow == null ||
                target == null ||
                NativeCloneAttack == null ||
                shadow.Spine == null)
            {
                Trace(
                    "shadow attack start rejected after reset: " +
                    $"shadow={(shadow != null ? shadow.name : "<null>")}, " +
                    $"reason={reason}, " +
                    $"target={target != null}, " +
                    $"spine=" +
                    $"{(shadow != null && shadow.Spine != null)}.");
                yield break;
            }

            shadow.StartCoroutine(
                NativeCloneAttack(shadow, target));
            Trace(
                "shadow native attack started after reset: " +
                $"shadow={shadow.name}, " +
                $"shadowId={shadow.GetInstanceID()}, " +
                $"reason={reason}, " +
                $"animation={shadow.Spine.AnimationName}, " +
                $"state={EnemyOoglerTeleportAttackMechanic.GetMyStateForDiagnostics(shadow)}.");
        }

        private static void StartForcedMelee(
            EnemyOogler origin,
            PlayerFarming player)
        {
            if (player == null ||
                NativeFightPlayer == null)
            {
                Trace(
                    "forced melee rejected: " +
                    $"origin={origin.name}, " +
                    $"player={player != null}, " +
                    $"routine={NativeFightPlayer != null}.");
                return;
            }

            var runner =
                origin.GetComponent<
                    EnemyOoglerForcedMeleeRunner>();
            if (runner == null)
            {
                runner = origin.gameObject
                    .AddComponent<
                        EnemyOoglerForcedMeleeRunner>();
            }
            runner.Begin(origin, player);
            Trace(
                "forced melee started after swap: " +
                $"origin={origin.name}, player={player.name}.");
        }

        internal static IEnumerator RunForcedMelee(
            EnemyOogler origin,
            PlayerFarming player)
        {
            var state = GetForcedMeleeState(origin);
            state.InterruptBlockedLogged = false;
            state.Active = true;
            EnemyOoglerTeleportAttackMechanic.SetTarget(
                origin,
                player.gameObject);
            origin.StopAllCoroutines();
            try
            {
                yield return origin.StartCoroutine(
                    NativeFightPlayer(origin));
                origin.StopAllCoroutines();
                origin.UsePathing = true;
                origin.SeperateObject = true;
                origin.DisableForces = false;
                if (origin.state != null)
                {
                    origin.state.CURRENT_STATE =
                        StateMachine.State.Idle;
                }
                origin.StartCoroutine(
                    EnemyOoglerTeleportAttackMechanic
                        .CreateWaitForTargetRoutine(origin));
                Trace(
                    "native movement restored after forced melee: " +
                    $"origin={origin.name}.");
            }
            finally
            {
                state.Active = false;
                Trace(
                    "forced melee completed after swap: " +
                    $"origin={(origin != null ? origin.name : "<null>")}.");
            }
        }

        private static ForcedMeleeState
            GetForcedMeleeState(
                EnemyOogler origin)
        {
            return ForcedMeleeStates
                .GetOrCreateValue(origin);
        }

        internal static bool SuppressForcedMeleeInterrupt(
            EnemyOogler enemy)
        {
            if (enemy == null ||
                !ForcedMeleeStates.TryGetValue(
                    enemy,
                    out var state) ||
                !state.Active)
            {
                return false;
            }

            if (!state.InterruptBlockedLogged)
            {
                state.InterruptBlockedLogged = true;
                Trace(
                    "forced melee interruption blocked: " +
                    $"origin={enemy.name}.");
            }
            return true;
        }

        private static void SetWorldPosition(
            EnemyOogler enemy,
            Vector3 position)
        {
            enemy.transform.position = position;
            if (enemy.rb != null)
            {
                var interpolation =
                    enemy.rb.interpolation;
                enemy.rb.interpolation =
                    RigidbodyInterpolation2D.None;
                enemy.rb.position = position;
                enemy.rb.velocity = Vector3.zero;
                enemy.rb.angularVelocity = 0f;
                enemy.rb.interpolation =
                    interpolation;
            }
        }

        private static Vector3 GetRigidbodyPosition(
            EnemyOogler enemy,
            Vector3 fallback)
        {
            return enemy != null &&
                enemy.rb != null
                ? enemy.rb.position
                : fallback;
        }

        private static void BeginSwapDiagnostics(
            EnemyOogler shadow,
            EnemyOogler origin,
            int swapCount)
        {
            var diagnostics =
                shadow.GetComponent<
                    EnemyOoglerSwapDiagnostics>();
            if (diagnostics == null)
            {
                diagnostics = shadow.gameObject
                    .AddComponent<
                        EnemyOoglerSwapDiagnostics>();
            }
            diagnostics.Begin(
                shadow,
                origin,
                swapCount);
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
                        "3b84.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(Health),
            nameof(Health.DealDamage))]
        private static class ShadowDamagePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                Health __instance,
                GameObject Attacker,
                Health.AttackTypes AttackType)
            {
                return OnShadowDamage(
                    __instance,
                    Attacker,
                    AttackType);
            }
        }

        [HarmonyPatch(
            typeof(EnemyOogler),
            "OnHitEarly")]
        private static class OnHitEarlyPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyOogler __instance)
            {
                return !SuppressForcedMeleeInterrupt(
                    __instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyOogler),
            "CloneAttack")]
        private static class CloneAttackPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyOogler __instance)
            {
                CaptureShadowBaseColor(__instance);
            }
        }
    }

    internal sealed class EnemyOoglerForcedMeleeRunner :
        MonoBehaviour
    {
        private Coroutine routine;

        internal void Begin(
            EnemyOogler origin,
            PlayerFarming player)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            routine = StartCoroutine(
                EnemyOoglerShadowSwapMechanic
                    .RunForcedMelee(origin, player));
        }
    }

    internal sealed class EnemyOoglerSwapDiagnostics :
        MonoBehaviour
    {
        private Coroutine routine;

        internal void Begin(
            EnemyOogler shadow,
            EnemyOogler origin,
            int swapCount)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
            routine = StartCoroutine(
                Run(shadow, origin, swapCount));
        }

        private IEnumerator Run(
            EnemyOogler shadow,
            EnemyOogler origin,
            int swapCount)
        {
            yield return new WaitForEndOfFrame();
            TraceSample(
                shadow,
                origin,
                swapCount,
                "0-frame");

            yield return new WaitForSecondsRealtime(0.1f);
            TraceSample(
                shadow,
                origin,
                swapCount,
                "0.1s");

            yield return new WaitForSecondsRealtime(0.4f);
            TraceSample(
                shadow,
                origin,
                swapCount,
                "0.5s");

            yield return new WaitForSecondsRealtime(0.5f);
            TraceSample(
                shadow,
                origin,
                swapCount,
                "1.0s");
            routine = null;
        }

        private static void TraceSample(
            EnemyOogler shadow,
            EnemyOogler origin,
            int swapCount,
            string elapsed)
        {
            if (shadow == null)
            {
                EnemyOoglerShadowSwapMechanic.Trace(
                    "shadow swap position sample: " +
                    $"swap={swapCount}, elapsed={elapsed}, " +
                    "shadow=<destroyed>, " +
                    $"origin=" +
                    $"{(origin != null ? origin.transform.position.ToString() : "<destroyed>")}.");
                return;
            }

            EnemyOoglerShadowSwapMechanic.Trace(
                "shadow swap position sample: " +
                $"swap={swapCount}, elapsed={elapsed}, " +
                $"shadowId={shadow.GetInstanceID()}, " +
                $"shadowTransform={shadow.transform.position}, " +
                $"shadowRigidbody=" +
                $"{(shadow.rb != null ? shadow.rb.position.ToString() : "<none>")}, " +
                $"shadowAnimation=" +
                $"{(shadow.Spine != null ? shadow.Spine.AnimationName : "<null>")}, " +
                $"shadowState=" +
                $"{EnemyOoglerTeleportAttackMechanic.GetMyStateForDiagnostics(shadow)}, " +
                $"colliderActive=" +
                $"{(shadow.damageColliderEvents != null && shadow.damageColliderEvents.gameObject.activeSelf)}, " +
                $"originTransform=" +
                $"{(origin != null ? origin.transform.position.ToString() : "<destroyed>")}, " +
                $"originRigidbody=" +
                $"{(origin != null && origin.rb != null ? origin.rb.position.ToString() : "<none>")}, " +
                $"originAnimation=" +
                $"{(origin != null && origin.Spine != null ? origin.Spine.AnimationName : "<null>")}, " +
                $"originState=" +
                $"{(origin != null ? origin.state.CURRENT_STATE.ToString() : "<destroyed>")}.");
        }
    }
}
