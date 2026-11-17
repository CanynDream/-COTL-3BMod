using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyScuttleRingshotVolleyMechanic
    {
        private const string TargetName =
            "Enemy Forest Scuttle Ringshot Turret";
        private const int BurstShots = 3;
        private const float BurstInterval = 1.0f;
        private const float ProjectileSpeed = 6f;
        private const int SplitProjectileCount = 4;

        private sealed class TurretState
        {
            internal bool ValuesCaptured;
            internal bool Active;
            internal bool Cancelled;
            internal int OriginalShotsToFire;
        }

        private sealed class SplitMarker
        {
            internal SplitMarker(float startAngle, string pattern)
            {
                StartAngle = startAngle;
                Pattern = pattern;
            }

            internal float StartAngle { get; }
            internal string Pattern { get; }
        }

        private static readonly ConditionalWeakTable<
            EnemyScuttleTurret,
            TurretState> TurretStates =
                new ConditionalWeakTable<
                    EnemyScuttleTurret,
                    TurretState>();

        private static readonly ConditionalWeakTable<
            ProjectileSplit,
            SplitMarker> SplitMarkers =
                new ConditionalWeakTable<
                    ProjectileSplit,
                    SplitMarker>();

        private static readonly List<EnemyScuttleTurret> ActiveTurrets =
            new List<EnemyScuttleTurret>(4);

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
            float> ShootDelay =
                AccessTools.FieldRefAccess<
                    EnemyScuttleTurret,
                    float>(
                        "ShootDelay");

        private static readonly AccessTools.FieldRef<
            EnemyScuttleTurret,
            float> IdleWait =
                AccessTools.FieldRefAccess<
                    EnemyScuttleTurret,
                    float>(
                        "IdleWait");

        private static readonly AccessTools.FieldRef<
            ProjectileSplit,
            List<GameObject>> SplitChildren =
                AccessTools.FieldRefAccess<
                    ProjectileSplit,
                    List<GameObject>>(
                        "children");

        private static readonly MethodInfo EmitParticleMethod =
            AccessTools.Method(
                typeof(Projectile),
                "EmitParticle");

        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            if (EmitParticleMethod == null)
            {
                Debug.LogWarning(
                    "[3B59.0] Projectile.EmitParticle was not found; " +
                    "split hit particles will be skipped.");
            }

            Plugin.DebugLog(
                "[3B59.0] Sequence 95 armed: " +
                $"burst={BurstShots}, interval={BurstInterval:F2}s, " +
                "split=horizontalVertical,diagonal.");
            Trace(
                "module initialized: " +
                $"burst={BurstShots}, interval={BurstInterval:F2}s, " +
                "split=cardinal,diagonal,cardinal.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                foreach (var turret in ActiveTurrets.ToArray())
                {
                    if (turret != null)
                    {
                        Apply(turret);
                    }
                }
                return;
            }

            var snapshot = ActiveTurrets.ToArray();
            foreach (var turret in snapshot)
            {
                if (turret != null)
                {
                    GetState(turret).Cancelled = true;
                    Restore(turret, "difficulty disabled");
                }
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            var snapshot = ActiveTurrets.ToArray();
            foreach (var turret in snapshot)
            {
                if (turret != null)
                {
                    GetState(turret).Cancelled = true;
                    Restore(turret, "plugin shutdown");
                }
            }
            ActiveTurrets.Clear();
        }

        private static TurretState GetState(
            EnemyScuttleTurret turret)
        {
            return TurretStates.GetOrCreateValue(turret);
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
                        "3b59.0-runtime.log"),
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

        private static void Apply(EnemyScuttleTurret turret)
        {
            if (!IsTarget(turret))
            {
                return;
            }

            var state = GetState(turret);
            if (!state.ValuesCaptured)
            {
                state.OriginalShotsToFire = turret.ShotsToFire;
                state.ValuesCaptured = true;
            }

            turret.ShotsToFire = BurstShots;
            state.Active = true;
            state.Cancelled = false;
            if (!ActiveTurrets.Contains(turret))
            {
                ActiveTurrets.Add(turret);
            }
        }

        private static void Restore(
            EnemyScuttleTurret turret,
            string reason)
        {
            var state = GetState(turret);
            if (!state.Active)
            {
                return;
            }

            turret.ShotsToFire = state.OriginalShotsToFire;
            state.Active = false;
            Trace(
                "target restored: " +
                $"enemy={turret.name}, reason={reason}, " +
                $"shots={turret.ShotsToFire}.");
        }

        private static IEnumerator ShootBurstIE(
            EnemyScuttleTurret turret,
            TurretState state)
        {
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
                : Mathf.Repeat(aimingAngle + 180f, 360f);
            var knockbackAngle =
                knockbackAngleDegrees * Mathf.Deg2Rad;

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
            var created = 0;

            for (var shot = 0; shot < BurstShots; shot++)
            {
                if (!initialized ||
                    !IsEnabled ||
                    state.Cancelled ||
                    !IsTarget(turret))
                {
                    break;
                }

                turret.Aiming.gameObject.SetActive(true);
                turret.Aiming.transform.eulerAngles =
                    new Vector3(0f, 0f, aimingAngle);
                var progress = 0f;
                while ((progress +=
                        Time.deltaTime * turret.spine.timeScale) <
                    BurstInterval)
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
                            progress / BurstInterval) *
                        0.75f);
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
                    aimingAngle,
                    true);

                var startAngle = shot % 2 == 0 ? 45f : 0f;
                var pattern = shot % 2 == 0
                    ? "diagonal"
                    : "cardinal";
                if (SpawnSplitProjectile(
                        turret,
                        aimingAngle,
                        startAngle,
                        pattern))
                {
                    created++;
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
            Trace(
                "burst complete: " +
                $"enemy={turret.name}, created={created}/3.");
        }

        private static bool SpawnSplitProjectile(
            EnemyScuttleTurret turret,
            float angle,
            float splitStartAngle,
            string pattern)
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
                        "[3B59.0] Sequence 95 Arrow Split has " +
                        "no Projectile component.");
                    projectileObject.Recycle();
                    return false;
                }

                projectile.transform.position =
                    turret.transform.position;
                projectile.Angle = angle;
                projectile.team = turret.health.team;
                projectile.Speed = ProjectileSpeed;
                projectile.Owner = turret.health;

                var split = projectile as ProjectileSplit;
                if (split == null)
                {
                    Debug.LogError(
                        "[3B59.0] Sequence 95 projectile is not " +
                        "a ProjectileSplit.");
                    projectileObject.Recycle();
                    return false;
                }
                SplitMarkers.Remove(split);
                SplitMarkers.Add(
                    split,
                    new SplitMarker(
                        splitStartAngle,
                        pattern));
                Trace(
                    "split projectile spawned: " +
                    $"enemy={turret.name}, pattern={pattern}, " +
                    $"startAngle={splitStartAngle:F1}, " +
                    $"shotAngle={angle:F1}.");
                return true;
            }
            catch (Exception exception)
            {
                if (projectileObject != null)
                {
                    projectileObject.Recycle();
                }

                Debug.LogError(
                    "[3B59.0] Sequence 95 projectile spawn " +
                    $"failed: {exception}");
                return false;
            }
        }

        private static bool SpawnAlternatingSplit(
            ProjectileSplit split,
            SplitMarker marker)
        {
            try
            {
                AudioManager.Instance.PlayOneShot(
                    "event:/player/Curses/arrow_hit",
                    split.transform.position);
                AudioManager.Instance.PlayOneShot(
                    "event:/player/Curses/arrow_hitwall",
                    split.transform.position);
                if (split.ArrowImage != null &&
                    EmitParticleMethod != null)
                {
                    EmitParticleMethod.Invoke(
                        split,
                        new object[] { 0.5f });
                }
                split.DestroyProjectile(false);

                for (var index = 0;
                     index < SplitProjectileCount;
                     index++)
                {
                    var projectileObject = ObjectPool.Spawn(
                        split.Arrow,
                        split.transform.parent);
                    if (projectileObject == null)
                    {
                        continue;
                    }

                    var projectile =
                        projectileObject.GetComponent<Projectile>();
                    if (projectile == null)
                    {
                        if (projectileObject != null)
                        {
                            projectileObject.Recycle();
                        }
                        continue;
                    }

                    projectile.transform.position =
                        split.transform.position;
                    projectile.Angle =
                        marker.StartAngle +
                        index * (360f /
                            SplitProjectileCount);
                    projectile.team = split.team;
                    projectile.Speed = split.ChildSpeed;
                    projectile.Owner = split.Owner;
                }

                var children = SplitChildren(split);
                if (children != null)
                {
                    foreach (var child in children)
                    {
                        if (child != null)
                        {
                            child.SetActive(false);
                        }
                    }
                }

                Trace(
                    "split fired: " +
                    $"projectile={split.name}, " +
                    $"pattern={marker.Pattern}, " +
                    $"startAngle={marker.StartAngle:F1}.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[3B59.0] Sequence 95 split failed: " +
                    $"{exception}");
                return false;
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

                var state = GetState(__instance);
                state.Cancelled = false;
                __result = ShootBurstIE(__instance, state);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(ProjectileSplit),
            nameof(ProjectileSplit.EndOfLife))]
        private static class SplitEndOfLifePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                ProjectileSplit __instance)
            {
                SplitMarker marker;
                if (!SplitMarkers.TryGetValue(
                        __instance,
                        out marker))
                {
                    return true;
                }

                SplitMarkers.Remove(__instance);
                if (!initialized ||
                    !IsEnabled)
                {
                    return true;
                }

                SpawnAlternatingSplit(
                    __instance,
                    marker);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnDisable")]
        private static class SplitDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                Projectile __instance)
            {
                var split =
                    __instance as ProjectileSplit;
                if (split != null)
                {
                    SplitMarkers.Remove(split);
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

                GetState(__instance).Cancelled = false;
                if (IsEnabled)
                {
                    Apply(__instance);
                }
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

                GetState(__instance).Cancelled = true;
                Restore(__instance, "enemy disabled");
            }
        }
    }
}
