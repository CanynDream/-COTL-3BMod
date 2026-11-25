using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyLavaIgnitorEnhancementMechanic
    {
        private const string TargetName = "Enemy Lava Ignitor";
        private const string ProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        internal const float ShotIntervalSeconds = 1f;
        internal const float ProjectileSpeed = 3f;
        internal const int FlightDurationMultiplier = 3;
        internal const float FlightShotIntervalSeconds = 0.1f;
        internal const float FlightProjectileSpeed = 2.5f;
        internal const float LargeOrbitRadius = 5f;
        internal const float OrbitCatchUpSpeed = 12f;

        private const int ProjectilePoolPrewarm = 4;

        private static readonly List<WeakReference> ActiveDrivers =
            new List<WeakReference>(4);

        private static bool initialized;
        private static bool shuttingDown;
        private static GameObject projectilePrefab;
        private static AsyncOperationHandle<GameObject> projectileHandle;

        internal static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static GameObject ProjectilePrefab =>
            projectilePrefab;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            LoadProjectilePrefab();
            Plugin.DebugLog(
                "[3B87.2] Sequence 39 armed: native contact restored, " +
                "flight=300% radius5, flight shot 0.1s/speed2.5.");
            Trace("lava ignitor enhancement armed.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                LoadProjectilePrefab();
                ArmAll("blood battle enabled");
                return;
            }

            RestoreAll("blood battle disabled");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            initialized = false;

            if (projectileHandle.IsValid())
            {
                Addressables.Release(projectileHandle);
            }
            projectileHandle = default(AsyncOperationHandle<GameObject>);
            projectilePrefab = null;
            ActiveDrivers.Clear();
            Trace("lava ignitor enhancement disabled.");
        }

        internal static void OnEnemyEnabled(EnemyLavaIgnitor enemy)
        {
            if (!IsEnabled || !IsTarget(enemy))
            {
                return;
            }

            var driver =
                enemy.GetComponent<EnemyLavaIgnitorEnhancementDriver>() ??
                enemy.gameObject.AddComponent<
                    EnemyLavaIgnitorEnhancementDriver>();
            driver.Bind(enemy);
            TrackDriver(driver);
            LoadProjectilePrefab();
            Trace(
                "target component enabled: " +
                $"object={enemy.GetInstanceID()}, " +
                $"name={enemy.name}.");
        }

        internal static void OnEnemyDisabled(EnemyLavaIgnitor enemy)
        {
            if (!IsTarget(enemy))
            {
                return;
            }

            var driver =
                enemy.GetComponent<EnemyLavaIgnitorEnhancementDriver>();
            if (driver != null)
            {
                driver.RestoreAndDisable("component disabled");
            }
        }

        internal static void PreparePounce(
            EnemyLavaIgnitor enemy,
            bool rechargeSlam)
        {
            if (!IsEnabled ||
                !IsTarget(enemy))
            {
                return;
            }

            var driver =
                enemy.GetComponent<EnemyLavaIgnitorEnhancementDriver>();
            if (driver != null)
            {
                driver.PrepareFlight(rechargeSlam);
            }
        }

        internal static bool IsGrounded(EnemyLavaIgnitor enemy)
        {
            return enemy != null &&
                enemy.circleCollider != null &&
                enemy.circleCollider.enabled;
        }

        internal static bool IsTarget(EnemyLavaIgnitor enemy)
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

        private static void TrackDriver(
            EnemyLavaIgnitorEnhancementDriver driver)
        {
            for (var index = ActiveDrivers.Count - 1;
                 index >= 0;
                 index--)
            {
                var candidate =
                    ActiveDrivers[index].Target
                        as EnemyLavaIgnitorEnhancementDriver;
                if (candidate == null)
                {
                    ActiveDrivers.RemoveAt(index);
                    continue;
                }
                if (candidate == driver)
                {
                    return;
                }
            }

            ActiveDrivers.Add(new WeakReference(driver));
        }

        private static void ArmAll(string reason)
        {
            for (var index = ActiveDrivers.Count - 1;
                 index >= 0;
                 index--)
            {
                var driver =
                    ActiveDrivers[index].Target
                        as EnemyLavaIgnitorEnhancementDriver;
                if (driver == null)
                {
                    ActiveDrivers.RemoveAt(index);
                    continue;
                }

                var owner = driver.Owner;
                if (owner == null)
                {
                    ActiveDrivers.RemoveAt(index);
                    continue;
                }

                driver.Bind(owner);
                Trace(
                    "driver re-armed: " +
                    $"object={owner.GetInstanceID()}, " +
                    $"reason={reason}.");
            }
        }

        private static void RestoreAll(string reason)
        {
            for (var index = ActiveDrivers.Count - 1;
                 index >= 0;
                 index--)
            {
                var driver =
                    ActiveDrivers[index].Target
                        as EnemyLavaIgnitorEnhancementDriver;
                if (driver == null)
                {
                    ActiveDrivers.RemoveAt(index);
                    continue;
                }

                driver.RestoreAndDisable(reason);
            }
        }

        internal static void LoadProjectilePrefab()
        {
            if (!initialized ||
                projectilePrefab != null ||
                projectileHandle.IsValid())
            {
                return;
            }

            try
            {
                projectileHandle =
                    Addressables.LoadAssetAsync<GameObject>(
                        ProjectileAddress);
                projectileHandle.Completed += OnProjectileLoaded;
            }
            catch (Exception exception)
            {
                Trace(
                    "projectile load failed: " +
                    $"error={exception.GetType().Name}.");
            }
        }

        private static void OnProjectileLoaded(
            AsyncOperationHandle<GameObject> handle)
        {
            if (!initialized)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                return;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded ||
                handle.Result == null ||
                handle.Result.GetComponent<Projectile>() == null)
            {
                Debug.LogError(
                    "[3B87.2] Could not load native ArrowTurrets " +
                    "projectile prefab.");
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                projectileHandle =
                    default(AsyncOperationHandle<GameObject>);
                return;
            }

            projectilePrefab = handle.Result;
            projectilePrefab.CreatePool(
                ProjectilePoolPrewarm,
                true);
            Trace(
                "projectile prefab loaded: " +
                $"path={ProjectileAddress}, " +
                $"poolPrewarm={ProjectilePoolPrewarm}.");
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
                        "3b87.2-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B87.2] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaIgnitor),
            nameof(EnemyLavaIgnitor.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyLavaIgnitor __instance)
            {
                OnEnemyEnabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaIgnitor),
            nameof(EnemyLavaIgnitor.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyLavaIgnitor __instance)
            {
                OnEnemyDisabled(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaIgnitor),
            "PounceOnTarget")]
        private static class PounceOnTargetPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyLavaIgnitor __instance,
                bool rechargeSlam)
            {
                PreparePounce(
                    __instance,
                    rechargeSlam);
            }
        }
    }

    internal sealed class EnemyLavaIgnitorEnhancementDriver :
        MonoBehaviour
    {
        private EnemyLavaIgnitor owner;
        private float nextShotAt;
        private bool wasOnFire;
        private bool pouncePrepared;
        private bool rechargeSlam;
        private bool flightActive;
        private bool orbitActive;
        private float flightStartedAt;
        private float orbitEndsAt;
        private float orbitAngle;
        private float orbitRadius;
        private float orbitDegreesPerSecond;
        private float nextFlightShotAt;
        private float originalSpineTimeScale;
        private float appliedSpineTimeScale;
        private Transform orbitTarget;
        private float orbitStartDistance;
        private Vector3 flightStartPosition;
        private Vector3 smoothedOrbitPosition;
        private bool orbitMovementLogged;
        private readonly List<Projectile> spawnedProjectiles =
            new List<Projectile>(8);

        internal EnemyLavaIgnitor Owner => owner;

        internal void Bind(EnemyLavaIgnitor enemy)
        {
            RestoreFlight("bind");
            owner = enemy;
            nextShotAt =
                Time.time +
                EnemyLavaIgnitorEnhancementMechanic
                    .ShotIntervalSeconds;
            wasOnFire = enemy != null && enemy.onFire;
            pouncePrepared = false;
            rechargeSlam = false;
            enabled =
                EnemyLavaIgnitorEnhancementMechanic.IsEnabled;
        }

        internal void PrepareFlight(bool recharge)
        {
            if (!EnemyLavaIgnitorEnhancementMechanic.IsEnabled ||
                flightActive)
            {
                return;
            }

            pouncePrepared = true;
            rechargeSlam = recharge;
            flightStartPosition =
                owner != null
                    ? owner.transform.position
                    : Vector3.zero;
            EnemyLavaIgnitorEnhancementMechanic.Trace(
                "pounce prepared: " +
                $"object={(owner != null ? owner.GetInstanceID() : 0)}, " +
                $"name={(owner != null ? owner.name : "none")}, " +
                $"rechargeSlam={recharge}.");
        }

        private void Update()
        {
            var enemy = owner;
            if (!EnemyLavaIgnitorEnhancementMechanic.IsEnabled ||
                !EnemyLavaIgnitorEnhancementMechanic.IsTarget(enemy) ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                enemy.isDying)
            {
                return;
            }

            PruneProjectiles();
            var grounded =
                EnemyLavaIgnitorEnhancementMechanic
                    .IsGrounded(enemy);
            if (!grounded &&
                !flightActive &&
                pouncePrepared)
            {
                BeginFlight(enemy);
            }
            else if (flightActive && grounded)
            {
                CompleteFlight(enemy, "landed");
            }

            if (flightActive &&
                orbitActive &&
                Time.time >= orbitEndsAt)
            {
                EndOrbit(enemy, "duration elapsed");
            }

            if (enemy.onFire)
            {
                wasOnFire = true;
                nextShotAt =
                    Time.time +
                    EnemyLavaIgnitorEnhancementMechanic
                        .ShotIntervalSeconds;
                return;
            }

            if (flightActive)
            {
                return;
            }

            if (wasOnFire)
            {
                wasOnFire = false;
                nextShotAt =
                    Time.time +
                    EnemyLavaIgnitorEnhancementMechanic
                        .ShotIntervalSeconds;
            }

            if (Time.time < nextShotAt)
            {
                return;
            }

            var target =
                enemy.GetClosestTarget(
                    false,
                    true,
                    true,
                    false);
            if (target == null)
            {
                nextShotAt =
                    Time.time +
                    EnemyLavaIgnitorEnhancementMechanic
                        .ShotIntervalSeconds;
                return;
            }

            if (EnemyLavaIgnitorEnhancementMechanic
                    .ProjectilePrefab == null)
            {
                EnemyLavaIgnitorEnhancementMechanic
                    .LoadProjectilePrefab();
                return;
            }

            TryFire(
                enemy,
                target,
                EnemyLavaIgnitorEnhancementMechanic
                    .ProjectileSpeed,
                "ground");
            nextShotAt =
                Time.time +
                EnemyLavaIgnitorEnhancementMechanic
                    .ShotIntervalSeconds;
        }

        private void LateUpdate()
        {
            if (!orbitActive ||
                owner == null ||
                owner.Spine == null)
            {
                return;
            }

            if (orbitTarget == null)
            {
                AcquireOrbitTarget();
            }
            if (orbitTarget == null)
            {
                return;
            }

            orbitAngle = Mathf.Repeat(
                orbitAngle +
                orbitDegreesPerSecond *
                Time.deltaTime,
                360f);
            var direction =
                Utils.DegreeToVector2(orbitAngle);
            var center = orbitTarget.position;
            var targetPosition = new Vector3(
                center.x + direction.x * orbitRadius,
                center.y + direction.y * orbitRadius,
                smoothedOrbitPosition.z);
            smoothedOrbitPosition = Vector3.MoveTowards(
                smoothedOrbitPosition,
                targetPosition,
                EnemyLavaIgnitorEnhancementMechanic
                    .OrbitCatchUpSpeed *
                Time.deltaTime);
            owner.transform.position = smoothedOrbitPosition;

            if (owner.state != null)
            {
                owner.state.facingAngle =
                    Utils.GetAngle(
                        owner.transform.position,
                        center);
                owner.state.LookAngle =
                    owner.state.facingAngle;
            }

            if (!orbitMovementLogged)
            {
                orbitMovementLogged = true;
                EnemyLavaIgnitorEnhancementMechanic.Trace(
                    "flight orbit movement: " +
                    $"object={owner.GetInstanceID()}, " +
                    $"radius={orbitRadius:F2}, " +
                    $"center={center}, " +
                    $"startDistance={orbitStartDistance:F2}, " +
                    $"degreesPerSecond={orbitDegreesPerSecond:F1}.");
            }

            if (Time.time >= nextFlightShotAt)
            {
                FireFlightShot(owner);
                nextFlightShotAt +=
                    EnemyLavaIgnitorEnhancementMechanic
                        .FlightShotIntervalSeconds;
                if (nextFlightShotAt <= Time.time)
                {
                    nextFlightShotAt =
                        Time.time +
                        EnemyLavaIgnitorEnhancementMechanic
                            .FlightShotIntervalSeconds;
                }
            }
        }

        private void BeginFlight(EnemyLavaIgnitor enemy)
        {
            pouncePrepared = false;
            flightActive = true;
            flightStartedAt = Time.time;
            orbitActive = true;
            orbitMovementLogged = false;
            smoothedOrbitPosition = flightStartPosition;
            AcquireOrbitTarget();

            orbitRadius =
                EnemyLavaIgnitorEnhancementMechanic
                    .LargeOrbitRadius;
            if (orbitTarget != null)
            {
                orbitAngle = Utils.GetAngle(
                    orbitTarget.position,
                    enemy.transform.position);
                orbitStartDistance =
                    Vector3.Distance(
                        enemy.transform.position,
                        orbitTarget.position);
            }
            else
            {
                orbitAngle = 0f;
                orbitStartDistance = 0f;
            }

            var nativeFlightSeconds =
                rechargeSlam ? 1.85f : 1.05f;
            originalSpineTimeScale =
                enemy.Spine != null
                    ? enemy.Spine.timeScale
                    : 1f;
            if (originalSpineTimeScale <= 0.001f)
            {
                originalSpineTimeScale = 1f;
            }
            appliedSpineTimeScale =
                originalSpineTimeScale /
                EnemyLavaIgnitorEnhancementMechanic
                    .FlightDurationMultiplier;
            if (enemy.Spine != null)
            {
                enemy.Spine.timeScale = appliedSpineTimeScale;
            }

            var orbitDuration =
                nativeFlightSeconds *
                EnemyLavaIgnitorEnhancementMechanic
                    .FlightDurationMultiplier /
                originalSpineTimeScale;
            orbitEndsAt = Time.time + orbitDuration;
            nextFlightShotAt =
                Time.time +
                EnemyLavaIgnitorEnhancementMechanic
                    .FlightShotIntervalSeconds;
            orbitDegreesPerSecond =
                360f / Mathf.Max(orbitDuration, 0.01f);
            EnemyLavaIgnitorEnhancementMechanic.Trace(
                "flight orbit started: " +
                $"object={enemy.GetInstanceID()}, " +
                $"rechargeSlam={rechargeSlam}, " +
                $"nativeSeconds={nativeFlightSeconds:F2}, " +
                $"targetDuration={orbitDuration:F2}, " +
                $"timeScale={originalSpineTimeScale:F2}->" +
                $"{appliedSpineTimeScale:F2}, " +
                $"radius={orbitRadius:F2}, " +
                $"center=" +
                $"{(orbitTarget != null ? orbitTarget.position.ToString() : "none")}, " +
                $"startDistance={orbitStartDistance:F2}.");
        }

        private void FireFlightShot(EnemyLavaIgnitor enemy)
        {
            var target =
                enemy.GetClosestTarget(
                    false,
                    true,
                    true,
                    false);
            if (target == null)
            {
                return;
            }

            if (EnemyLavaIgnitorEnhancementMechanic
                    .ProjectilePrefab == null)
            {
                EnemyLavaIgnitorEnhancementMechanic
                    .LoadProjectilePrefab();
                return;
            }

            TryFire(
                enemy,
                target,
                EnemyLavaIgnitorEnhancementMechanic
                    .FlightProjectileSpeed,
                "flight");
        }

        private void EndOrbit(
            EnemyLavaIgnitor enemy,
            string reason)
        {
            orbitActive = false;
            RestoreSpineTimeScale();
            EnemyLavaIgnitorEnhancementMechanic.Trace(
                "flight orbit ended: " +
                $"object={enemy.GetInstanceID()}, " +
                $"reason={reason}, " +
                $"elapsed={Time.time - flightStartedAt:F2}.");
        }

        private void CompleteFlight(
            EnemyLavaIgnitor enemy,
            string reason)
        {
            if (orbitActive)
            {
                EndOrbit(enemy, "landed before duration");
            }
            else
            {
                RestoreSpineTimeScale();
            }

            flightActive = false;
            orbitActive = false;
            pouncePrepared = false;
            EnemyLavaIgnitorEnhancementMechanic.Trace(
                "flight landed: " +
                $"object={enemy.GetInstanceID()}, " +
                $"reason={reason}, " +
                $"elapsed={Time.time - flightStartedAt:F2}.");
        }

        private void AcquireOrbitTarget()
        {
            var target =
                owner != null
                    ? owner.GetClosestTarget(
                        false,
                        true,
                        true,
                        false)
                    : null;
            orbitTarget =
                target != null
                    ? target.transform
                    : null;
        }

        private void RestoreSpineTimeScale()
        {
            if (owner == null ||
                owner.Spine == null ||
                originalSpineTimeScale <= 0f)
            {
                return;
            }

            if (Mathf.Approximately(
                    owner.Spine.timeScale,
                    appliedSpineTimeScale))
            {
                owner.Spine.timeScale =
                    originalSpineTimeScale;
            }
        }

        private void RestoreFlight(string reason)
        {
            if (flightActive)
            {
                RestoreSpineTimeScale();
                EnemyLavaIgnitorEnhancementMechanic.Trace(
                    "flight restored: " +
                    $"object={(owner != null ? owner.GetInstanceID() : 0)}, " +
                    $"reason={reason}.");
            }

            flightActive = false;
            orbitActive = false;
            pouncePrepared = false;
            orbitTarget = null;
            orbitMovementLogged = false;
        }

        private bool TryFire(
            EnemyLavaIgnitor enemy,
            Health target,
            float speed,
            string source)
        {
            var prefab =
                EnemyLavaIgnitorEnhancementMechanic
                    .ProjectilePrefab;
            var parent = enemy.transform.parent;
            var position = enemy.transform.position;
            var localPosition =
                parent != null
                    ? parent.InverseTransformPoint(position)
                    : position;
            var projectileObject = ObjectPool.Spawn(
                prefab,
                parent,
                localPosition);
            if (projectileObject == null)
            {
                return false;
            }

            var projectile =
                projectileObject.GetComponent<Projectile>();
            if (projectile == null)
            {
                projectileObject.Recycle();
                return false;
            }

            var angle = Utils.GetAngle(
                position,
                target.transform.position);
            projectile.transform.SetPositionAndRotation(
                position,
                Quaternion.identity);
            projectile.Angle = angle;
            projectile.AngleIncrement = 0f;
            projectile.angleNoiseAmplitude = 0f;
            projectile.angleNoiseFrequency = 0f;
            projectile.followDirection = false;
            projectile.turningSpeedMultiplier = 0f;
            projectile.team = enemy.health.team;
            projectile.Speed = speed;
            projectile.SpeedMultiplier = 1f;
            projectile.homeInOnTarget = false;
            projectile.temporaryHomeInOnTarget = false;
            projectile.Explosive = false;
            projectile.Owner = enemy.health;
            projectile.SetOwner(enemy.gameObject);
            projectile.SetTarget(target);
            spawnedProjectiles.Add(projectile);
            EnemyLavaIgnitorEnhancementMechanic.Trace(
                $"{source} shot fired: " +
                $"object={enemy.GetInstanceID()}, " +
                $"target={target.name}, " +
                $"position={position}, " +
                $"center={target.transform.position}, " +
                $"playerDistance=" +
                $"{Vector3.Distance(position, target.transform.position):F2}, " +
                $"spawnDelta=" +
                $"{Vector3.Distance(position, projectile.transform.position):F4}, " +
                $"angle={angle:F2}, " +
                $"speed={speed:F2}.");
            return true;
        }

        private void PruneProjectiles()
        {
            for (var index = spawnedProjectiles.Count - 1;
                 index >= 0;
                 index--)
            {
                var projectile = spawnedProjectiles[index];
                if (projectile == null ||
                    projectile.gameObject == null ||
                    !projectile.gameObject.activeSelf)
                {
                    spawnedProjectiles.RemoveAt(index);
                }
            }
        }

        internal void RestoreAndDisable(string reason)
        {
            RestoreFlight(reason);
            ClearProjectiles();
            enabled = false;
            EnemyLavaIgnitorEnhancementMechanic.Trace(
                "driver restored: " +
                $"object={(owner != null ? owner.GetInstanceID() : 0)}, " +
                $"reason={reason}.");
        }

        private void ClearProjectiles()
        {
            for (var index = spawnedProjectiles.Count - 1;
                 index >= 0;
                 index--)
            {
                var projectile = spawnedProjectiles[index];
                if (projectile != null &&
                    projectile.gameObject != null &&
                    projectile.gameObject.activeSelf)
                {
                    projectile.gameObject.Recycle();
                }
            }
            spawnedProjectiles.Clear();
        }
    }
}
