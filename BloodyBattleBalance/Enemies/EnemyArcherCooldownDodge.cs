using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine.Unity.Examples;
using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyArcherCooldownDodge
    {
        private const float DodgeCooldownDuration = 5f;
        private const float DodgeGhostDuration = 0.22f;
        private const float DodgeGhostFadeSpeed = 20f;

        private const string GhostShaderAddress =
            "Assets/Art/Shaders/AmplifyShaderEditor/Spine/" +
            "Skeleton_ASE_v1_SoftAlphaTest_Ghost.shader";

        private static readonly ConditionalWeakTable<EnemyArcher, DodgeState>
            States =
                new ConditionalWeakTable<EnemyArcher, DodgeState>();

        private static AsyncOperationHandle<Shader> ghostShaderHandle;
        private static Shader ghostShader;
        private static bool ghostShaderLoadRequested;

        private static readonly FieldInfo DodgeGhostField =
            AccessTools.Field(typeof(EnemyArcher), "dodgeGhost");

        private static readonly MethodInfo DodgeOnHitMethod =
            AccessTools.Method(
                typeof(EnemyArcher),
                "DodgeOnHitIE",
                new[] { typeof(GameObject) });

        private static readonly MethodInfo StopAllCoroutinesMethod =
            AccessTools.Method(
                typeof(EnemyArcher),
                "InternalStopAllCoroutines");

        private static readonly FieldInfo DodgeCoroutineField =
            AccessTools.Field(typeof(EnemyArcher), "dodgeCoroutine");

        private static readonly FieldInfo DodgeDurationField =
            AccessTools.Field(typeof(EnemyArcher), "dodgeDuration");

        private static readonly FieldInfo PlayerGhostField =
            AccessTools.Field(typeof(PlayerController), "_skeletonGhost");

        private static readonly FieldInfo CowerStaggeredField =
            AccessTools.Field(typeof(Cower), "Staggered");

        private static readonly FieldInfo CoweringActivatedField =
            AccessTools.Field(typeof(Cower), "CoweringActivated");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            EnsureGhostShaderLoaded();
        }

        internal static void Shutdown()
        {
            SetDifficultyEnabled(false);
            ghostShader = null;
            ghostShaderLoadRequested = false;
            if (ghostShaderHandle.IsValid())
            {
                Addressables.Release(ghostShaderHandle);
            }
            ghostShaderHandle = default(AsyncOperationHandle<Shader>);
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                return;
            }

            var archers =
                UnityEngine.Object.FindObjectsOfType<EnemyArcher>();
            for (var index = 0; index < archers.Length; index++)
            {
                var archer = archers[index];
                if (archer == null)
                {
                    continue;
                }

                DodgeState state;
                if (States.TryGetValue(archer, out state))
                {
                    RestoreDodgeInvincibility(archer, state);
                }
            }
        }

        private static void EnsureGhostShaderLoaded()
        {
            if (ghostShader != null || ghostShaderLoadRequested)
            {
                return;
            }

            ghostShaderLoadRequested = true;
            ghostShaderHandle =
                Addressables.LoadAssetAsync<Shader>(GhostShaderAddress);
            ghostShaderHandle.Completed += OnGhostShaderLoaded;
        }

        private static void OnGhostShaderLoaded(
            AsyncOperationHandle<Shader> handle)
        {
            if (handle.Status == AsyncOperationStatus.Succeeded &&
                handle.Result != null &&
                handle.Result.isSupported)
            {
                ghostShader = handle.Result;
                Plugin.DebugLog(
                    "[3B32.5] Loaded EnemyArcher ghost shader: " +
                    ghostShader.name + ".");
                return;
            }

            ghostShaderLoadRequested = false;
            Debug.LogWarning(
                "[3B32.5] EnemyArcher ghost shader unavailable; " +
                "ghost VFX will stay disabled. " +
                $"status={handle.Status}, " +
                $"error={handle.OperationException}");
        }

        private static DodgeState GetState(EnemyArcher archer)
        {
            return States.GetOrCreateValue(archer);
        }

        private static bool IsNormalPlayerAttack(
            Health.AttackTypes attackType)
        {
            switch (attackType)
            {
                case Health.AttackTypes.Melee:
                case Health.AttackTypes.Projectile:
                case Health.AttackTypes.Bullet:
                case Health.AttackTypes.NoKnockBack:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsHeavyPlayerAttack(
            PlayerFarming player,
            GameObject attacker)
        {
            var weapon = player.playerWeapon;
            if (weapon != null && weapon.DoingHeavyAttack)
            {
                return true;
            }

            return attacker.GetComponentInParent<ThrownAxe>() != null ||
                attacker.GetComponentInParent<ThrownDagger>() != null;
        }

        private static bool IsUnableToDodge(
            EnemyArcher archer,
            out string reason)
        {
            reason = null;
            if (!archer.enabled)
            {
                reason = "AI disabled";
                return true;
            }

            if (archer.health != null && archer.health.IsIced)
            {
                reason = "iced";
                return true;
            }

            var cower = archer.GetComponent<Cower>();
            if (cower != null)
            {
                if (CowerStaggeredField?.GetValue(cower) is bool staggered &&
                    staggered)
                {
                    reason = "Cower staggered";
                    return true;
                }

                if (CoweringActivatedField?.GetValue(cower) is bool cowering &&
                    cowering)
                {
                    reason = "Cower active";
                    return true;
                }
            }

            if (archer.state == null)
            {
                return false;
            }

            switch (archer.state.CURRENT_STATE)
            {
                case StateMachine.State.HitThrown:
                case StateMachine.State.KnockBack:
                case StateMachine.State.Grabbed:
                case StateMachine.State.KnockedOut:
                    reason = archer.state.CURRENT_STATE.ToString();
                    return true;
                default:
                    return false;
            }
        }

        internal static bool IsMovementRecoveryBlocked(
            EnemyArcher archer,
            out string reason)
        {
            if (archer == null)
            {
                reason = "archer missing";
                return true;
            }

            return IsUnableToDodge(archer, out reason);
        }

        private static PlayerFarming FindPlayerAttacker(
            GameObject attacker)
        {
            if (attacker == null)
            {
                return null;
            }

            var player = attacker.GetComponent<PlayerFarming>();
            if (player != null)
            {
                return player;
            }

            player = PlayerFarming.GetPlayerFarmingComponent(attacker);
            if (player != null)
            {
                return player;
            }

            var owner = Health.GetSpellOwner(attacker);
            return owner != null
                ? PlayerFarming.GetPlayerFarmingComponent(owner)
                : null;
        }

        private static void ConfigureGhostVisuals(
            SkeletonGhost ghost,
            PlayerFarming player)
        {
            var controller = player.playerController;
            var source = controller != null
                ? PlayerGhostField?.GetValue(controller) as SkeletonGhost
                : null;

            if (ghost.ghostShader == null &&
                source != null &&
                source.ghostShader != null &&
                source.ghostShader.isSupported)
            {
                ghost.ghostShader = source.ghostShader;
            }

            ghost.spawnInterval = 0.04f;
            ghost.fadeSpeed = DodgeGhostFadeSpeed;
            if (source != null && source != ghost)
            {
                ghost.color = source.color;
                ghost.additive = source.additive;
                ghost.textureFade = source.textureFade;
                ghost.sortWithDistanceOnly =
                    source.sortWithDistanceOnly;
                ghost.zOffset = source.zOffset;
            }
        }

        private static IEnumerator StopGhostAfterShortTrail(
            SkeletonGhost ghost)
        {
            yield return new WaitForSeconds(DodgeGhostDuration);
            if (ghost != null)
            {
                ghost.ghostingEnabled = false;
            }
        }

        private static bool TryStartOriginalDodge(
            EnemyArcher archer,
            PlayerFarming player)
        {
            if (archer.Spine == null ||
                DodgeGhostField == null ||
                DodgeOnHitMethod == null ||
                StopAllCoroutinesMethod == null)
            {
                return false;
            }

            try
            {
                var ghost = DodgeGhostField.GetValue(archer)
                    as SkeletonGhost;
                if (ghost == null)
                {
                    ghost = archer.Spine.GetComponent<SkeletonGhost>();
                    if (ghost == null)
                    {
                        ghost = archer.Spine.gameObject
                            .AddComponent<SkeletonGhost>();
                    }

                    ghost.ghostingEnabled = false;
                    DodgeGhostField.SetValue(archer, ghost);
                }

                ConfigureGhostVisuals(ghost, player);
                EnsureGhostShaderLoaded();
                if (ghost.ghostShader == null &&
                    ghostShader != null &&
                    ghostShader.isSupported)
                {
                    ghost.ghostShader = ghostShader;
                }

                if (ghost.ghostShader != null &&
                    ghost.ghostShader.isSupported)
                {
                    ghost.enabled = true;
                }
                else
                {
                    ghost.enabled = false;
                }

                StopAllCoroutinesMethod.Invoke(archer, null);
                var routine = DodgeOnHitMethod.Invoke(
                    archer,
                    new object[] { player.gameObject })
                    as IEnumerator;
                if (routine == null)
                {
                    return false;
                }

                var coroutine = archer.StartCoroutine(routine);
                DodgeCoroutineField?.SetValue(archer, coroutine);
                EnemyArcherMovementWatchdog.MarkDodgeStarted(archer);
                if (ghost.enabled)
                {
                    archer.StartCoroutine(
                        StopGhostAfterShortTrail(ghost));
                }
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), nameof(EnemyArcher.OnEnable))]
        private static class ResetOnEnablePatch
        {
            private static void Postfix(EnemyArcher __instance)
            {
                var state = GetState(__instance);
                state.NextDodgeTime = 0f;
                state.DodgeInvulnerableUntil = 0f;
                state.DodgeInvincibilityApplied = false;
                state.OriginalDodgeInvincibility = false;
                state.ControlSuppressionLogged = false;
                state.CooldownSkipLogged = false;
                EnemyArcherRoomCoordinator.ConfigureArcherShotPacing(
                    __instance);
                EnemyArcherMovementWatchdog.EnsureMonitoring(
                    __instance);
                EnsureGhostShaderLoaded();
            }
        }

        [HarmonyPatch(typeof(EnemyArcher), nameof(EnemyArcher.OnHitEarly))]
        private static class CooldownNormalAttackPatch
        {
            private static bool Prefix(
                EnemyArcher __instance,
                GameObject Attacker,
                Health.AttackTypes AttackType)
            {
                if (!IsEnabled ||
                    __instance.health == null ||
                    __instance.health.HP <= 0f ||
                    !IsNormalPlayerAttack(AttackType))
                {
                    return true;
                }

                var state = GetState(__instance);
                if (Time.time < state.NextDodgeTime)
                {
                    if (!state.CooldownSkipLogged)
                    {
                        state.CooldownSkipLogged = true;
                        var remaining = state.NextDodgeTime - Time.time;
                        Plugin.DebugLog(
                            "[3B32.5] Archer dodge skipped by cooldown: " +
                            $"archer={__instance.name}, " +
                            $"remaining={remaining:F2}s, " +
                            $"enabled={__instance.enabled}, " +
                            $"state={(__instance.state != null ? __instance.state.CURRENT_STATE.ToString() : "<none>")}.");
                    }
                    state.ControlSuppressionLogged = false;
                    return true;
                }

                state.CooldownSkipLogged = false;
                var player = FindPlayerAttacker(Attacker);
                if (player == null)
                {
                    return true;
                }

                if (IsHeavyPlayerAttack(player, Attacker))
                {
                    state.ControlSuppressionLogged = false;
                    return true;
                }

                if (IsUnableToDodge(__instance, out var suppressionReason))
                {
                    if (!state.ControlSuppressionLogged)
                    {
                        state.ControlSuppressionLogged = true;
                        Plugin.DebugLog(
                            "[3B32.5] Archer auto-dodge suppressed: " +
                            $"archer={__instance.name}, " +
                            $"reason={suppressionReason}.");
                    }
                    return true;
                }

                state.ControlSuppressionLogged = false;
                if (!TryStartOriginalDodge(__instance, player))
                {
                    return true;
                }

                state.NextDodgeTime = Time.time + DodgeCooldownDuration;
                state.CooldownSkipLogged = false;
                var dodgeDuration =
                    DodgeDurationField?.GetValue(__instance) is float value
                        ? value
                        : 1f;
                var spineTimeScale = __instance.Spine != null
                    ? Mathf.Max(0.01f, __instance.Spine.timeScale)
                    : 1f;
                state.DodgeInvulnerableUntil =
                    Time.time + dodgeDuration / spineTimeScale;
                state.OriginalDodgeInvincibility =
                    __instance.health.invincible;
                state.DodgeInvincibilityApplied = true;
                __instance.health.invincible = true;
                Plugin.DebugLog(
                    "[3B32.5] EnemyArcher normal attack " +
                    $"dodged: archer={__instance.name}, " +
                    $"player={player.name}, attackType={AttackType}, " +
                    $"cooldown={DodgeCooldownDuration:F0}s.");
                return false;
            }
        }

        [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
        private static class DodgeDamageGuardPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(
                Health __instance,
                GameObject Attacker,
                float Damage,
                Health.AttackTypes AttackType,
                out float __state)
            {
                __state = __instance != null ? __instance.HP : 0f;
                if (!IsEnabled ||
                    __instance == null ||
                    Damage <= 0f)
                {
                    return true;
                }

                var archer = __instance.GetComponent<EnemyArcher>();
                if (archer == null)
                {
                    return true;
                }

                var state = GetState(archer);
                if (Time.time >= state.DodgeInvulnerableUntil)
                {
                    return true;
                }

                Plugin.DebugLog(
                    "[3B32.5] Blocked damage during Archer dodge: " +
                    $"archer={archer.name}, attacker=" +
                    $"{(Attacker != null ? Attacker.name : "<none>")}, " +
                    $"type={AttackType}, damage={Damage:F2}, " +
                    $"hp={__instance.HP:F2}.");
                return false;
            }

            private static void Postfix(
                Health __instance,
                GameObject Attacker,
                float Damage,
                Health.AttackTypes AttackType,
                bool __result,
                float __state)
            {
                if (!IsEnabled ||
                    __instance == null ||
                    Damage <= 0f ||
                    !IsNormalPlayerAttack(AttackType))
                {
                    return;
                }

                var archer = __instance.GetComponent<EnemyArcher>();
                if (archer == null)
                {
                    return;
                }

                var player = FindPlayerAttacker(Attacker);
                if (player == null || IsHeavyPlayerAttack(player, Attacker))
                {
                    return;
                }

                var state = GetState(archer);
                var remaining = Mathf.Max(0f, state.NextDodgeTime - Time.time);
                Plugin.DebugLog(
                    "[3B32.5] Archer hit result: " +
                    $"archer={archer.name}, result={__result}, " +
                    $"hp={__state:F2}->{__instance.HP:F2}, " +
                    $"damage={Damage:F2}, attackType={AttackType}, " +
                    $"enabled={archer.enabled}, " +
                    $"state={(archer.state != null ? archer.state.CURRENT_STATE.ToString() : "<none>")}, " +
                    $"cooldownRemaining={remaining:F2}s.");
            }
        }

        private sealed class DodgeState
        {
            internal float NextDodgeTime;
            internal float DodgeInvulnerableUntil;
            internal bool DodgeInvincibilityApplied;
            internal bool OriginalDodgeInvincibility;
            internal bool ControlSuppressionLogged;
            internal bool CooldownSkipLogged;
        }

        private static void RestoreDodgeInvincibility(
            EnemyArcher archer,
            DodgeState state)
        {
            if (state == null ||
                !state.DodgeInvincibilityApplied ||
                archer == null ||
                archer.health == null)
            {
                return;
            }

            if (archer.health.invincible)
            {
                archer.health.invincible =
                    state.OriginalDodgeInvincibility;
            }
            state.DodgeInvincibilityApplied = false;
            state.DodgeInvulnerableUntil = 0f;
            state.OriginalDodgeInvincibility = false;
        }

        [HarmonyPatch(
            typeof(UnitObject),
            nameof(UnitObject.Update))]
        private static class RestoreDodgeInvincibilityPatch
        {
            private static void Postfix(UnitObject __instance)
            {
                var archer = __instance as EnemyArcher;
                if (archer == null)
                {
                    return;
                }

                DodgeState state;
                if (States.TryGetValue(archer, out state) &&
                    state.DodgeInvincibilityApplied &&
                    Time.time >= state.DodgeInvulnerableUntil)
                {
                    RestoreDodgeInvincibility(
                        archer,
                        state);
                }
            }
        }
    }
}
