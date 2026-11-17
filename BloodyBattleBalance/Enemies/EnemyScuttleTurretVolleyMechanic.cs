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
    internal static class EnemyScuttleTurretVolleyMechanic
    {
        private const string TargetName =
            "Enemy Forest Scuttle Turret";
        private const int EnhancedShotsToFire = 21;
        private const float EnhancedAngleArc = 60f;
        private const float ArcStartOffset = -26.25f;
        private const float ArcEndOffset = 26.25f;
        private const float AngleCurvatureWeight = 0.375f;
        private const float ShootDelayMultiplier = 0.8f;
        private const float BaseProjectileSpeed = 6f;
        private const float CenterProjectileSpeed = 8f;

        private sealed class VolleyState
        {
            internal bool ValuesCaptured;
            internal bool Active;
            internal int OriginalShotsToFire;
            internal float OriginalAngleArc;
            internal float OriginalShootDelayTime;
            internal float OriginalShootDelayValue;
            internal int VolleyCount;
            internal bool Cancelled;
        }

        private static readonly ConditionalWeakTable<
            EnemyScuttleTurret,
            VolleyState> States =
                new ConditionalWeakTable<
                    EnemyScuttleTurret,
                    VolleyState>();

        private static readonly List<EnemyScuttleTurret> ActiveTurrets =
            new List<EnemyScuttleTurret>(4);

        private static readonly AccessTools.FieldRef<
            EnemyScuttleTurret,
            float> ShootDelay =
                AccessTools.FieldRefAccess<
                    EnemyScuttleTurret,
                    float>(
                        "ShootDelay");

        private static readonly AccessTools.FieldRef<
            EnemyScuttleTurret,
            GameObject> TargetObject =
                AccessTools.FieldRefAccess<
                    EnemyScuttleTurret,
                    GameObject>(
                        "TargetObject");

        private static readonly AccessTools.FieldRef<
            EnemyScuttleTurret,
            bool> Shooting =
                AccessTools.FieldRefAccess<
                    EnemyScuttleTurret,
                    bool>(
                        "Shooting");

        private static readonly AccessTools.FieldRef<
            EnemyScuttleTurret,
            float> IdleWait =
                AccessTools.FieldRefAccess<
                    EnemyScuttleTurret,
                    float>(
                        "IdleWait");

        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B58.2] Sequence 96 armed: " +
                $"shots=8->{EnhancedShotsToFire}, " +
                $"arc={ArcStartOffset:F1}..{ArcEndOffset:F1}, " +
                $"speed={BaseProjectileSpeed:F1}.." +
                $"{CenterProjectileSpeed:F1} inverse proportional, " +
                "shootDelay=0.80x.");
            Trace(
                "module initialized: sequence=96, " +
                $"shots=8->{EnhancedShotsToFire}, " +
                $"arc={ArcStartOffset:F1}..{ArcEndOffset:F1}, " +
                $"speed={BaseProjectileSpeed:F1}.." +
                $"{CenterProjectileSpeed:F1} inverse proportional, " +
                "shootDelay=0.80x.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("difficulty disabled");
                return;
            }

            foreach (var turret in ActiveTurrets)
            {
                if (turret != null)
                {
                    Apply(turret);
                }
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            RestoreAll("plugin shutdown");
            ActiveTurrets.Clear();
        }

        private static VolleyState GetState(
            EnemyScuttleTurret turret)
        {
            return States.GetOrCreateValue(turret);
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
                        "3b58.2-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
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
            EnemyScuttleTurret turret)
        {
            return turret != null &&
                turret.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        turret.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void Apply(
            EnemyScuttleTurret turret)
        {
            if (!IsTarget(turret))
            {
                return;
            }

            var state = GetState(turret);
            if (!state.ValuesCaptured)
            {
                state.OriginalShotsToFire =
                    turret.ShotsToFire;
                state.OriginalAngleArc =
                    turret.AngleArc;
                state.OriginalShootDelayTime =
                    turret.ShootDelayTime;
                state.OriginalShootDelayValue =
                    ShootDelay(turret);
                state.ValuesCaptured = true;
            }

            turret.ShotsToFire = EnhancedShotsToFire;
            turret.AngleArc = EnhancedAngleArc;
            turret.ShootDelayTime =
                state.OriginalShootDelayTime *
                ShootDelayMultiplier;
            state.Active = true;
            state.Cancelled = false;

            if (!ActiveTurrets.Contains(turret))
            {
                ActiveTurrets.Add(turret);
            }

            Plugin.DebugLog(
                "[3B58.2] Sequence 96 armed instance: " +
                $"enemy={turret.name}, " +
                $"shots=" +
                "8->" +
                $"{turret.ShotsToFire}, " +
                $"arc={ArcStartOffset:F1}..{ArcEndOffset:F1}, " +
                $"shootDelay=" +
                $"{state.OriginalShootDelayTime:F2}->" +
                $"{turret.ShootDelayTime:F2}.");
            Trace(
                "target enabled: " +
                $"enemy={turret.name}, " +
                $"shots={turret.ShotsToFire}, " +
                $"arc={ArcStartOffset:F1}..{ArcEndOffset:F1}, " +
                $"shootDelay={turret.ShootDelayTime:F2}.");
        }

        private static IEnumerator ShootEnhancedVolleyIE(
            EnemyScuttleTurret turret)
        {
            var state = GetState(turret);
            var cycle = ++state.VolleyCount;
            var spawned = 0;
            var target = TargetObject(turret);
            var aimingAngle = turret.state.LookAngle;
            if (target != null)
            {
                aimingAngle = Utils.GetAngle(
                    turret.transform.position,
                    target.transform.position);
            }

            if (turret.LimitTo45Degrees)
            {
                aimingAngle =
                    Mathf.Round(aimingAngle / 45f) * 45f;
            }

            var knockbackAngleDegrees = target != null
                ? Utils.GetAngle(
                    target.transform.position,
                    turret.transform.position)
                : Mathf.Repeat(
                    aimingAngle + 180f,
                    360f);
            var knockbackAngle =
                knockbackAngleDegrees * Mathf.Deg2Rad;
            var center =
                (EnhancedShotsToFire - 1) * 0.5f;

            if (turret.isMiniBoss)
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/enemy/vocals/jellyfish_large/attack",
                    turret.gameObject);
            }
            else
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/enemy/vocals/jellyfish/attack",
                    turret.gameObject);
            }

            turret.state.CURRENT_STATE =
                StateMachine.State.Idle;
            IdleWait(turret) = 1f;
            turret.secondaryAttackCounter = 0;
            Shooting(turret) = true;
            Trace(
                "volley started: " +
                $"enemy={turret.name}, cycle={cycle}, " +
                $"shots={EnhancedShotsToFire}, " +
                $"angles={aimingAngle + ArcStartOffset:F3}.." +
                $"{aimingAngle + ArcEndOffset:F3}, " +
                $"angleCurvature=" +
                $"{AngleCurvatureWeight:F1}, " +
                $"speed={BaseProjectileSpeed:F1}.." +
                $"{CenterProjectileSpeed:F1} inverse proportional.");

            for (var index = 0;
                 index < EnhancedShotsToFire;
                 index++)
            {
                if (!initialized ||
                    !IsEnabled ||
                    state.Cancelled ||
                    !IsTarget(turret))
                {
                    break;
                }

                var signedDistance =
                    (index - center) / center;
                var normalizedDistance =
                    Mathf.Abs(signedDistance);
                var shapedDistance =
                    normalizedDistance *
                    (1f - AngleCurvatureWeight) +
                    normalizedDistance *
                    normalizedDistance *
                    AngleCurvatureWeight;
                var angleOffset =
                    signedDistance < 0f
                        ? ArcStartOffset * shapedDistance
                        : ArcEndOffset * shapedDistance;
                var shotAngle =
                    aimingAngle +
                    angleOffset;
                var projectileSpeed =
                    BaseProjectileSpeed +
                    (CenterProjectileSpeed -
                     BaseProjectileSpeed) *
                    (2f /
                     (1f + normalizedDistance) -
                     1f);
                var progress = 0f;
                var timeScale = Mathf.Max(
                    0.01f,
                    turret.spine != null
                        ? turret.spine.timeScale
                        : 1f);
                while ((progress += Time.deltaTime) <
                    turret.TimeBetweenShooting / timeScale)
                {
                    if (!initialized ||
                        !IsEnabled ||
                        state.Cancelled ||
                        !IsTarget(turret))
                    {
                        break;
                    }

                    turret.SimpleSpineFlash.FlashWhite(
                        Mathf.Clamp01(
                            progress /
                            turret.TimeBetweenShooting) *
                        0.75f);
                    turret.Aiming.transform.eulerAngles =
                        new Vector3(0f, 0f, shotAngle);
                    if (Time.frameCount % 5 == 0)
                    {
                        turret.Aiming.color =
                            turret.Aiming.color == Color.red
                                ? Color.white
                                : Color.red;
                    }
                    yield return null;
                }

                if (!initialized ||
                    !IsEnabled ||
                    state.Cancelled ||
                    !IsTarget(turret))
                {
                    break;
                }

                turret.Aiming.gameObject.SetActive(false);
                turret.SimpleSpineFlash.FlashWhite(
                    false,
                    0.5f);
                CameraManager.shakeCamera(
                    0.2f,
                    shotAngle,
                    true);
                if (SpawnEnhancedProjectile(
                        turret,
                        shotAngle,
                        projectileSpeed))
                {
                    spawned++;
                }

                AudioManager.Instance.PlayOneShot(
                    "event:/enemy/shoot_magicenergy",
                    turret.transform.position);
                turret.spine.AnimationState.SetAnimation(
                    0,
                    "attack-shoot",
                    false);
                turret.spine.AnimationState.AddAnimation(
                    0,
                    "animation",
                    true,
                    0f);
            }

            TargetObject(turret) = null;
            Shooting(turret) = false;
            ShootDelay(turret) = turret.ShootDelayTime;
            turret.DoKnockBack(
                knockbackAngle,
                turret.KnockbackForce,
                turret.KnockbackDuration,
                true);

            var complete =
                spawned == EnhancedShotsToFire;
            Plugin.DebugLog(
                "[3B58.2] Sequence 96 volley complete: " +
                $"enemy={turret.name}, cycle={cycle}, " +
                $"spawned={spawned}/" +
                $"{EnhancedShotsToFire}, " +
                $"complete={complete}.");
            Trace(
                "volley complete: " +
                $"enemy={turret.name}, cycle={cycle}, " +
                $"spawned={spawned}, complete={complete}.");
        }

        private static bool SpawnEnhancedProjectile(
            EnemyScuttleTurret turret,
            float angle,
            float speed)
        {
            GameObject projectileObject = null;
            try
            {
                projectileObject = ObjectPool.Spawn(
                    turret.Arrow,
                    turret.transform.parent);
                if (projectileObject == null)
                {
                    return false;
                }

                var projectile =
                    projectileObject.GetComponent<Projectile>();
                if (projectile == null)
                {
                    Debug.LogError(
                        "[3B58.2] Sequence 96 Arrow has no " +
                        "Projectile component.");
                    projectileObject.Recycle();
                    return false;
                }

                projectile.transform.position =
                    turret.transform.position;
                projectile.Angle = angle;
                projectile.team = turret.health.team;
                projectile.Speed = speed;
                projectile.Owner = turret.health;
                return true;
            }
            catch (Exception exception)
            {
                if (projectileObject != null)
                {
                    projectileObject.Recycle();
                }

                Debug.LogError(
                    "[3B58.2] Sequence 96 projectile spawn " +
                    $"failed: {exception}");
                return false;
            }
        }

        private static void Restore(
            EnemyScuttleTurret turret,
            string reason)
        {
            if (turret == null)
            {
                return;
            }

            var state = GetState(turret);
            if (!state.Active)
            {
                return;
            }

            turret.ShotsToFire =
                state.OriginalShotsToFire;
            turret.AngleArc =
                state.OriginalAngleArc;
            turret.ShootDelayTime =
                state.OriginalShootDelayTime;
            ShootDelay(turret) =
                state.OriginalShootDelayValue;
            state.Active = false;

            Plugin.DebugLog(
                "[3B58.2] Sequence 96 restored: " +
                $"enemy={turret.name}, reason={reason}, " +
                $"shots={turret.ShotsToFire}, " +
                $"arc={turret.AngleArc:F1}, " +
                $"shootDelay={turret.ShootDelayTime:F2}.");
            Trace(
                "target restored: " +
                $"enemy={turret.name}, reason={reason}, " +
                $"shots={turret.ShotsToFire}, " +
                $"arc={turret.AngleArc:F1}, " +
                $"shootDelay={turret.ShootDelayTime:F2}.");
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveTurrets.Count - 1;
                 index >= 0;
                 index--)
            {
                var turret = ActiveTurrets[index];
                if (turret == null)
                {
                    ActiveTurrets.RemoveAt(index);
                    continue;
                }

                GetState(turret).Cancelled = true;
                Restore(turret, reason);
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleTurret),
            "ShootArrowRoutine")]
        private static class ShootArrowRoutinePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyScuttleTurret __instance,
                ref IEnumerator __result)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance) ||
                    __instance.numSecondaryAttacks > 0)
                {
                    return true;
                }

                GetState(__instance).Cancelled = false;
                __result =
                    ShootEnhancedVolleyIE(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleTurret),
            nameof(EnemyScuttleTurret.Awake))]
        private static class AwakePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyScuttleTurret __instance)
            {
                if (initialized &&
                    IsEnabled &&
                    IsTarget(__instance))
                {
                    Apply(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleTurret),
            nameof(EnemyScuttleTurret.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyScuttleTurret __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                if (!ActiveTurrets.Contains(__instance))
                {
                    ActiveTurrets.Add(__instance);
                }

                if (IsEnabled)
                {
                    Apply(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyScuttleTurret),
            nameof(EnemyScuttleTurret.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyScuttleTurret __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Restore(
                    __instance,
                    "turret disabled");
                ActiveTurrets.Remove(__instance);
            }
        }
    }
}
