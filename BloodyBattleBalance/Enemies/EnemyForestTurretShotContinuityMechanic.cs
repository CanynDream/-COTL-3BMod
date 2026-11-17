using BloodyBattleBalance.GameModes;
using DG.Tweening;
using HarmonyLib;
using MMRoomGeneration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyForestTurretShotContinuityMechanic
    {
        private const string SeventyName =
            "Enemy Forest Turret";
        private const string SeventyOneName =
            "Enemy Forest Turret Area Attack";
        private const int SeventyShotCount = 5;
        private const float NativeShotInterval = 0.33f;
        private const float NativeProjectileSpeed = 6f;
        private const float ShotSpeedMultiplier = 1.5f;
        private const int SeventyOneShotMultiplier = 2;

        private sealed class TurretState
        {
            internal int OriginalShotCount;
            internal bool Configured;
            internal bool EnhancedShotActive;
        }

        private static readonly ConditionalWeakTable<
            EnemyTurrret,
            TurretState> SeventyStates =
                new ConditionalWeakTable<
                    EnemyTurrret,
                    TurretState>();

        private static readonly ConditionalWeakTable<
            EnemyTurretAreaAttack,
            TurretState> SeventyOneStates =
                new ConditionalWeakTable<
                    EnemyTurretAreaAttack,
                    TurretState>();

        private static readonly HashSet<EnemyTurrret> SeventyTurrets =
            new HashSet<EnemyTurrret>();

        private static readonly HashSet<EnemyTurretAreaAttack>
            SeventyOneTurrets =
                new HashSet<EnemyTurretAreaAttack>();

        private static readonly AccessTools.FieldRef<
            EnemyTurrret,
            GameObject> TargetObject =
                AccessTools.FieldRefAccess<
                    EnemyTurrret,
                    GameObject>("TargetObject");

        private static readonly AccessTools.FieldRef<
            EnemyTurrret,
            float> LookAngle =
                AccessTools.FieldRefAccess<
                    EnemyTurrret,
                    float>("LookAngle");

        private static readonly AccessTools.FieldRef<
            EnemyTurrret,
            bool> SeventyShooting =
                AccessTools.FieldRefAccess<
                    EnemyTurrret,
                    bool>("Shooting");

        private static readonly AccessTools.FieldRef<
            EnemyTurrret,
            float> SeventyShootDelay =
                AccessTools.FieldRefAccess<
                    EnemyTurrret,
                    float>("ShootDelay");

        private static readonly AccessTools.FieldRef<
            EnemyTurretAreaAttack,
            bool> SeventyOneShooting =
                AccessTools.FieldRefAccess<
                    EnemyTurretAreaAttack,
                    bool>("Shooting");

        private static readonly AccessTools.FieldRef<
            UnitObject,
            EnemyModifier> Modifier =
                AccessTools.FieldRefAccess<
                    UnitObject,
                    EnemyModifier>("modifier");

        private static bool initialized;

        private static bool IsEnabled =>
            initialized && BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Trace(
                "module initialized: 70=5 shots at 1.5x speed, " +
                "71=2x ring shots, player hits preserve active firing.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                foreach (var turret in SeventyTurrets)
                {
                    ConfigureSeventy(turret);
                }
                foreach (var turret in SeventyOneTurrets)
                {
                    ConfigureSeventyOne(turret);
                }
                return;
            }

            foreach (var turret in SeventyTurrets)
            {
                RestoreSeventy(turret);
            }
            foreach (var turret in SeventyOneTurrets)
            {
                RestoreSeventyOne(turret);
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            foreach (var turret in SeventyTurrets)
            {
                RestoreSeventy(turret);
            }
            foreach (var turret in SeventyOneTurrets)
            {
                RestoreSeventyOne(turret);
            }
            SeventyTurrets.Clear();
            SeventyOneTurrets.Clear();
        }

        private static bool IsSeventy(EnemyTurrret turret)
        {
            return turret != null &&
                NormalizeTargetName(turret.gameObject.name) ==
                    SeventyName;
        }

        private static bool IsSeventyOne(
            EnemyTurretAreaAttack turret)
        {
            return turret != null &&
                NormalizeTargetName(turret.gameObject.name) ==
                    SeventyOneName;
        }

        private static TurretState GetState(EnemyTurrret turret)
        {
            return SeventyStates.GetOrCreateValue(turret);
        }

        private static TurretState GetState(
            EnemyTurretAreaAttack turret)
        {
            return SeventyOneStates.GetOrCreateValue(turret);
        }

        private static void ConfigureSeventy(EnemyTurrret turret)
        {
            if (!IsSeventy(turret))
            {
                return;
            }

            var state = GetState(turret);
            if (!state.Configured)
            {
                state.OriginalShotCount = turret.ShotsToFire;
                state.Configured = true;
            }
            SeventyTurrets.Add(turret);
            turret.ShotsToFire = SeventyShotCount;
            Trace(
                $"70 configured instance={turret.GetInstanceID()}, " +
                $"shots={turret.ShotsToFire}, " +
                $"speed={NativeProjectileSpeed * ShotSpeedMultiplier:F1}.");
        }

        private static void ConfigureSeventyOne(
            EnemyTurretAreaAttack turret)
        {
            if (!IsSeventyOne(turret))
            {
                return;
            }

            var state = GetState(turret);
            if (!state.Configured)
            {
                state.OriginalShotCount = turret.ShotsToFire;
                state.Configured = true;
            }
            SeventyOneTurrets.Add(turret);
            turret.ShotsToFire =
                state.OriginalShotCount *
                SeventyOneShotMultiplier;
            Trace(
                $"71 configured instance={turret.GetInstanceID()}, " +
                $"shots={turret.ShotsToFire}, " +
                $"angleStep={360f / turret.ShotsToFire:F1}.");
        }

        private static void RestoreSeventy(EnemyTurrret turret)
        {
            if (turret == null ||
                !SeventyStates.TryGetValue(turret, out var state))
            {
                return;
            }

            if (state.Configured)
            {
                turret.ShotsToFire = state.OriginalShotCount;
            }
            state.Configured = false;
            state.EnhancedShotActive = false;
        }

        private static void RestoreSeventyOne(
            EnemyTurretAreaAttack turret)
        {
            if (turret == null ||
                !SeventyOneStates.TryGetValue(
                    turret,
                    out var state))
            {
                return;
            }

            if (state.Configured)
            {
                turret.ShotsToFire = state.OriginalShotCount;
            }
            state.Configured = false;
        }

        private static bool ShouldPreserveSeventyShot(
            EnemyTurrret turret,
            GameObject attacker)
        {
            return IsEnabled &&
                IsSeventy(turret) &&
                SeventyShooting(turret) &&
                FindPlayerAttacker(attacker) != null;
        }

        private static bool ShouldPreserveSeventyOneShot(
            EnemyTurretAreaAttack turret,
            GameObject attacker)
        {
            return IsEnabled &&
                IsSeventyOne(turret) &&
                SeventyOneShooting(turret) &&
                FindPlayerAttacker(attacker) != null;
        }

        private static PlayerFarming FindPlayerAttacker(
            GameObject attacker)
        {
            if (attacker == null)
            {
                return null;
            }

            var player = attacker.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player =
                    attacker.GetComponentInParent<PlayerFarming>();
            }
            if (player != null)
            {
                return player;
            }

            player =
                PlayerFarming.GetPlayerFarmingComponent(attacker);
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

            var spellOwner = Health.GetSpellOwner(attacker);
            return spellOwner != null
                ? PlayerFarming.GetPlayerFarmingComponent(
                    spellOwner)
                : null;
        }

        private static void ApplyHitEffects(
            UnitObject target,
            GameObject attacker,
            Vector3 attackLocation,
            Health.AttackTypes attackType)
        {
            if (CameraManager.instance != null)
            {
                CameraManager.instance.ShakeCameraForDuration(
                    0.6f,
                    0.8f,
                    0.3f,
                    false);
            }

            var roomZ = GenerateRoom.Instance != null
                ? GenerateRoom.Instance.transform.position.z
                : target.transform.position.z;
            var poisonPosition = new Vector3(
                target.transform.position.x,
                target.transform.position.y,
                roomZ);
            var modifier = Modifier(target);
            if (modifier != null &&
                modifier.HasModifier(
                    EnemyModifier.ModifierType.DropPoison))
            {
                TrapPoison.CreatePoison(
                    poisonPosition,
                    5,
                    0.1f,
                    target.transform.parent,
                    false);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayOneShot(
                        "event:/player/poison_damage",
                        poisonPosition);
                }
            }

            if (attackType != Health.AttackTypes.Projectile &&
                attackType != Health.AttackTypes.Poison &&
                attackType != Health.AttackTypes.Burn &&
                attackType != Health.AttackTypes.NoHitStop)
            {
                GameManager.GetInstance().HitStop(0.05f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/enemy/vocals/worm/gethit",
                    target.transform.position);
            }
            if (BiomeConstants.Instance != null)
            {
                BiomeConstants.Instance.EmitHitVFX(
                    attackLocation,
                    Quaternion.identity.z,
                    "HitFX_Weak");
            }
            if (attacker != null)
            {
                CameraManager.shakeCamera(
                    0.1f,
                    Utils.GetAngle(
                        attacker.transform.position,
                        target.transform.position),
                    true);
            }
        }

        private static IEnumerator EnhancedSeventyShotRoutine(
            EnemyTurrret turret)
        {
            var state = GetState(turret);
            state.EnhancedShotActive = true;
            SeventyShooting(turret) = true;

            var originalInterval =
                turret.TimeBetweenShooting > 0f
                    ? turret.TimeBetweenShooting
                    : NativeShotInterval;
            var shotInterval = originalInterval * 0.5f;
            var remainingShots = SeventyShotCount;
            var scale = turret.Spine != null
                ? turret.Spine.timeScale
                : 1f;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/enemy/vocals/worm/warning",
                    turret.transform.position);
            }
            if (turret.Spine != null)
            {
                turret.Spine.AnimationState.SetAnimation(
                    0,
                    "anticipation",
                    false);
                turret.Spine.AnimationState.AddAnimation(
                    0,
                    "shoot",
                    false,
                    0f);
                turret.Spine.AnimationState.AddAnimation(
                    0,
                    "idle",
                    true,
                    0f);
            }

            var time = 0f;
            while ((time += Time.deltaTime * scale) <
                Mathf.Max(0f, 0.83f - shotInterval))
            {
                yield return null;
            }

            while (remainingShots-- > 0)
            {
                if (!IsEnabled || !IsSeventy(turret))
                {
                    FinishEnhancedSeventyShot(turret);
                    yield break;
                }

                if (turret.Aiming != null)
                {
                    FadeAiming(turret, 1f);
                }

                var progress = 0f;
                while ((progress +=
                    Time.deltaTime * scale) < shotInterval)
                {
                    var target = TargetObject(turret);
                    if (target != null)
                    {
                        LookAngle(turret) = Utils.GetAngle(
                            turret.transform.position,
                            target.transform.position);
                    }
                    if (turret.Aiming != null)
                    {
                        turret.Aiming.transform.eulerAngles =
                            new Vector3(
                                0f,
                                0f,
                                LookAngle(turret));
                    }
                    yield return null;
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayOneShot(
                        "event:/enemy/shoot_magicenergy",
                        turret.transform.position);
                    AudioManager.Instance.PlayOneShot(
                        "event:/enemy/vocals/worm/attack",
                        turret.transform.position);
                }
                if (turret.Aiming != null)
                {
                    FadeAiming(turret, 0f);
                }
                CameraManager.shakeCamera(
                    0.2f,
                    LookAngle(turret),
                    true);

                var projectileObject = ObjectPool.Spawn(
                    turret.Arrow,
                    turret.transform.parent);
                var projectile =
                    projectileObject.GetComponent<Projectile>();
                projectile.transform.position =
                    turret.transform.position;
                projectile.Angle = turret.LockAngleTo90Degrees
                    ? (float)Mathf.FloorToInt(
                        LookAngle(turret) / 90f) * 90f
                    : LookAngle(turret);
                projectile.team = turret.health.team;
                projectile.Speed =
                    NativeProjectileSpeed *
                    ShotSpeedMultiplier;
                projectile.Owner = turret.health;
            }

            time = 0f;
            while ((time += Time.deltaTime * scale) < 0.1f)
            {
                if (!IsEnabled || !IsSeventy(turret))
                {
                    break;
                }
                yield return null;
            }
            FinishEnhancedSeventyShot(turret);
        }

        private static void FinishEnhancedSeventyShot(
            EnemyTurrret turret)
        {
            if (turret == null)
            {
                return;
            }

            SeventyShooting(turret) = false;
            SeventyShootDelay(turret) = turret.ShootDelayTime;
            if (SeventyStates.TryGetValue(turret, out var state))
            {
                state.EnhancedShotActive = false;
            }
            Trace(
                $"70 volley complete instance={turret.GetInstanceID()}, " +
                $"shots={SeventyShotCount}, " +
                $"speed={NativeProjectileSpeed * ShotSpeedMultiplier:F1}.");
        }

        private static void FadeAiming(
            EnemyTurrret turret,
            float alpha)
        {
            var current = turret.Aiming.color;
            var target = current;
            target.a = alpha;
            DOTween.To(
                () => turret.Aiming != null
                    ? turret.Aiming.color
                    : target,
                value =>
                {
                    if (turret.Aiming != null)
                    {
                        turret.Aiming.color = value;
                    }
                },
                target,
                0.33f);
        }

        private static string NormalizeTargetName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();
            if (name.EndsWith(
                    " (Clone)",
                    StringComparison.Ordinal))
            {
                name = name.Substring(
                    0,
                    name.Length - " (Clone)".Length);
            }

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

            return name.Trim();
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
                        "3b62.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(typeof(EnemyTurrret), nameof(EnemyTurrret.OnEnable))]
        private static class SeventyOnEnablePatch
        {
            private static void Postfix(EnemyTurrret __instance)
            {
                if (!IsSeventy(__instance))
                {
                    return;
                }

                SeventyTurrets.Add(__instance);
                if (IsEnabled)
                {
                    ConfigureSeventy(__instance);
                }
                else
                {
                    RestoreSeventy(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(EnemyTurrret), nameof(EnemyTurrret.OnDisable))]
        private static class SeventyOnDisablePatch
        {
            private static void Postfix(EnemyTurrret __instance)
            {
                RestoreSeventy(__instance);
                SeventyTurrets.Remove(__instance);
            }
        }

        [HarmonyPatch(typeof(EnemyTurrret), nameof(EnemyTurrret.OnHit))]
        private static class SeventyOnHitPatch
        {
            private static bool Prefix(
                EnemyTurrret __instance,
                GameObject Attacker,
                Vector3 AttackLocation,
                Health.AttackTypes AttackType)
            {
                if (!ShouldPreserveSeventyShot(
                        __instance,
                        Attacker))
                {
                    return true;
                }

                ApplyHitEffects(
                    __instance,
                    Attacker,
                    AttackLocation,
                    AttackType);
                if (__instance.SimpleSpineFlash != null)
                {
                    __instance.SimpleSpineFlash
                        .FlashFillRed(1f);
                }
                Trace(
                    $"70 player hit preserved volley " +
                    $"instance={__instance.GetInstanceID()}, " +
                    $"attackType={AttackType}.");
                return false;
            }
        }

        [HarmonyPatch(typeof(EnemyTurrret), "ShootArrowRoutine")]
        private static class SeventyShootRoutinePatch
        {
            private static bool Prefix(
                EnemyTurrret __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || !IsSeventy(__instance))
                {
                    return true;
                }

                __result =
                    EnhancedSeventyShotRoutine(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyTurretAreaAttack),
            nameof(EnemyTurretAreaAttack.OnEnable))]
        private static class SeventyOneOnEnablePatch
        {
            private static void Postfix(
                EnemyTurretAreaAttack __instance)
            {
                Trace(
                    $"71 OnEnable entered instance=" +
                    $"{__instance.GetInstanceID()}, " +
                    $"name={NormalizeTargetName(__instance.gameObject.name)}, " +
                    $"enabled={IsEnabled}, " +
                    $"shots={__instance.ShotsToFire}.");
                if (!IsSeventyOne(__instance))
                {
                    return;
                }

                SeventyOneTurrets.Add(__instance);
                if (IsEnabled)
                {
                    ConfigureSeventyOne(__instance);
                }
                else
                {
                    RestoreSeventyOne(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyTurretAreaAttack),
            "ShootArrowRoutine")]
        private static class SeventyOneShootRoutinePatch
        {
            private static void Prefix(
                EnemyTurretAreaAttack __instance)
            {
                Trace(
                    $"71 shoot routine entered instance=" +
                    $"{__instance.GetInstanceID()}, " +
                    $"name={NormalizeTargetName(__instance.gameObject.name)}, " +
                    $"enabled={IsEnabled}, " +
                    $"shotsBefore={__instance.ShotsToFire}.");
                if (IsEnabled && IsSeventyOne(__instance))
                {
                    ConfigureSeventyOne(__instance);
                }
                Trace(
                    $"71 shoot routine configured instance=" +
                    $"{__instance.GetInstanceID()}, " +
                    $"shotsAfter={__instance.ShotsToFire}.");
            }
        }

        [HarmonyPatch(
            typeof(UnitObject),
            nameof(UnitObject.OnDisable))]
        private static class SeventyOneBaseOnDisablePatch
        {
            private static void Postfix(
                UnitObject __instance)
            {
                if (__instance is EnemyTurretAreaAttack turret)
                {
                    RestoreSeventyOne(turret);
                    SeventyOneTurrets.Remove(turret);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyTurretAreaAttack),
            nameof(EnemyTurretAreaAttack.OnHit))]
        private static class SeventyOneOnHitPatch
        {
            private static bool Prefix(
                EnemyTurretAreaAttack __instance,
                GameObject Attacker,
                Vector3 AttackLocation,
                Health.AttackTypes AttackType)
            {
                if (!ShouldPreserveSeventyOneShot(
                        __instance,
                        Attacker))
                {
                    return true;
                }

                ApplyHitEffects(
                    __instance,
                    Attacker,
                    AttackLocation,
                    AttackType);
                if (__instance.SimpleSpineFlash != null)
                {
                    __instance.SimpleSpineFlash
                        .FlashFillRed(1f);
                }
                Trace(
                    $"71 player hit preserved volley " +
                    $"instance={__instance.GetInstanceID()}, " +
                    $"attackType={AttackType}.");
                return false;
            }
        }
    }
}
