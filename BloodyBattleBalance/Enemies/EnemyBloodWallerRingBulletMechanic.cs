using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyBloodWallerRingBulletMechanic
    {
        internal const string ProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        private const string TargetName = "Enemy Blood Waller";
        private const float DirectionOffsetDegrees = -30f;
        private const int PoolPrewarmCount = 80;

        private static readonly float[] Speeds =
        {
            2f,
            3f,
            5f,
            7f,
            10f
        };

        private static AsyncOperationHandle<GameObject>
            projectileHandle;
        private static GameObject projectilePrefab;
        private static bool initialized;
        private static bool shuttingDown;
        private static int firedWallCount;
        private static int firedBulletCount;
        private static int collisionPairCount;

        private static readonly List<
            EnemyBloodWallerRingBulletMarker> ActiveBullets =
                new List<EnemyBloodWallerRingBulletMarker>();

        private static readonly List<Collider2D> WallColliders =
            new List<Collider2D>();

        private static readonly MethodInfo OnRayEnter2DMethod =
            AccessTools.Method(
                typeof(Projectile),
                "OnRayEnter2D");

        internal static readonly int ProjectileCollisionLayer =
            LayerMask.NameToLayer("VFX");

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            shuttingDown = false;
            firedWallCount = 0;
            firedBulletCount = 0;
            collisionPairCount = 0;
            ActiveBullets.Clear();
            WallColliders.Clear();
            LoadProjectile();
            Trace(
                "module initialized: " +
                $"projectile={ProjectileAddress}, " +
                "walls=small-ring-only, shotsPerWall=5, " +
                "speeds=2/3/5/7/10, offset=-30deg, " +
                "bloodWallCollision=instance-pairs.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                LoadProjectile();
            }
            else
            {
                DisarmAllBullets();
                WallColliders.Clear();
            }

            Trace(
                "difficulty state changed: " +
                $"enabled={enabled}, " +
                $"walls={firedWallCount}, " +
                $"bullets={firedBulletCount}, " +
                $"activeBullets={ActiveBullets.Count}, " +
                $"wallColliders={WallColliders.Count}, " +
                $"ignoredCollisionPairs={collisionPairCount}.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            initialized = false;
            projectilePrefab = null;
            DisarmAllBullets();
            WallColliders.Clear();
            if (projectileHandle.IsValid())
            {
                Addressables.Release(projectileHandle);
            }
            projectileHandle =
                default(AsyncOperationHandle<GameObject>);
            Trace(
                "module shut down: " +
                $"walls={firedWallCount}, " +
                $"bullets={firedBulletCount}, " +
                $"activeBullets={ActiveBullets.Count}, " +
                $"wallColliders={WallColliders.Count}, " +
                $"ignoredCollisionPairs={collisionPairCount}.");
        }

        internal static int TryFireForWall(
            EnemyBloodWaller owner,
            GameObject wall,
            Vector3 position)
        {
            if (!IsEnabled ||
                owner == null ||
                owner.health == null ||
                owner.health.HP <= 0f ||
                wall == null ||
                !IsSmallRingWall(wall) ||
                !IsTarget(owner))
            {
                return 0;
            }

            if (projectilePrefab == null)
            {
                LoadProjectile();
                Trace(
                    "ring bullets skipped: projectile prefab not ready, " +
                    $"owner={owner.name}, wall={wall.name}, " +
                    $"position={position}.");
                return 0;
            }

            var player = PlayerFarming.FindClosestPlayer(
                position,
                false,
                true);
            if (player == null || player.health == null)
            {
                Trace(
                    "ring bullets skipped: player target missing, " +
                    $"owner={owner.name}, wall={wall.name}, " +
                    $"position={position}.");
                return 0;
            }

            Vector3 ringCenter;
            if (!EnemyBloodWallerRingCycleMechanic
                    .TryGetRingCenter(
                        owner,
                        out ringCenter))
            {
                Trace(
                    "ring bullets skipped: ring center missing, " +
                    $"owner={owner.name}, wall={wall.name}, " +
                    $"position={position}.");
                return 0;
            }

            var angle = Mathf.Repeat(
                Utils.GetAngle(
                    position,
                    ringCenter) +
                DirectionOffsetDegrees,
                360f);
            var parent = wall.transform.parent != null
                ? wall.transform.parent
                : owner.transform.parent;
            var fired = 0;
            for (var index = 0;
                 index < Speeds.Length;
                 index++)
            {
                if (SpawnProjectile(
                        owner,
                        player,
                        parent,
                        position,
                        angle,
                        Speeds[index]) != null)
                {
                    fired++;
                }
            }

            if (fired > 0)
            {
                firedWallCount++;
                firedBulletCount += fired;
            }

            Trace(
                "ring wall bullets fired: " +
                $"owner={owner.name}, " +
                $"ownerId={owner.GetInstanceID()}, " +
                $"wall={wall.name}, " +
                $"wallId={wall.GetInstanceID()}, " +
                $"position={position}, " +
                $"center={ringCenter}, " +
                $"player={player.name}, " +
                $"angle={angle:F2}, " +
                $"fired={fired}, " +
                $"walls={firedWallCount}, " +
                $"bullets={firedBulletCount}.");
            return fired;
        }

        private static Projectile SpawnProjectile(
            EnemyBloodWaller owner,
            PlayerFarming player,
            Transform parent,
            Vector3 position,
            float angle,
            float speed)
        {
            var projectileObject = ObjectPool.Spawn(
                projectilePrefab,
                parent);
            if (projectileObject == null)
            {
                return null;
            }

            var projectile =
                projectileObject.GetComponent<Projectile>();
            if (projectile == null)
            {
                UnityEngine.Object.Destroy(projectileObject);
                return null;
            }

            projectile.transform.position = position;
            projectile.transform.rotation =
                Quaternion.identity;
            projectile.Angle = angle;
            projectile.AngleIncrement = 0f;
            projectile.angleNoiseAmplitude = 0f;
            projectile.angleNoiseFrequency = 0f;
            projectile.followDirection = false;
            projectile.turningSpeedMultiplier = 0f;
            projectile.team = owner.health.team;
            projectile.Speed = speed;
            projectile.SpeedMultiplier = 1f;
            projectile.homeInOnTarget = false;
            projectile.temporaryHomeInOnTarget = false;
            projectile.Explosive = false;
            projectile.Owner = owner.health;
            projectile.SetOwner(owner.gameObject);
            projectile.SetTarget(player.health);
            AttachCollisionProbe(projectile);
            return projectile;
        }

        internal static void RegisterWallColliders(
            GameObject wall)
        {
            if (!IsEnabled ||
                wall == null ||
                !IsBloodWallerWall(wall))
            {
                return;
            }

            PruneCollisionReferences();
            var colliders =
                wall.GetComponentsInChildren<Collider2D>(true);
            var added = 0;
            for (var index = 0;
                 index < colliders.Length;
                 index++)
            {
                var collider = colliders[index];
                if (collider == null ||
                    WallColliders.Contains(collider))
                {
                    continue;
                }

                WallColliders.Add(collider);
                added++;
                for (var bulletIndex = 0;
                     bulletIndex < ActiveBullets.Count;
                     bulletIndex++)
                {
                    if (ActiveBullets[bulletIndex]
                            .IgnoreWall(collider))
                    {
                        collisionPairCount++;
                    }
                }
            }

            Trace(
                "ring bullet wall colliders registered: " +
                $"wall={wall.name}, colliders={added}, " +
                $"tracked={WallColliders.Count}, " +
                $"activeBullets={ActiveBullets.Count}, " +
                $"ignoredCollisionPairs={collisionPairCount}.");
        }

        internal static bool IsRegisteredWallCollider(
            Collider2D collider)
        {
            return collider != null &&
                WallColliders.Contains(collider);
        }

        internal static void UnregisterBullet(
            EnemyBloodWallerRingBulletMarker marker)
        {
            for (var index = ActiveBullets.Count - 1;
                 index >= 0;
                 index--)
            {
                if (ActiveBullets[index] == marker)
                {
                    ActiveBullets.RemoveAt(index);
                }
            }
        }

        internal static void InvokeProjectileCollision(
            Projectile projectile,
            Collider2D collider)
        {
            if (projectile == null ||
                collider == null ||
                IsRegisteredWallCollider(collider))
            {
                return;
            }

            try
            {
                OnRayEnter2DMethod.Invoke(
                    projectile,
                    new object[]
                    {
                        collider
                    });
            }
            catch (Exception exception)
            {
                Trace(
                    "ring bullet probe collision failed: " +
                    $"projectileId=" +
                    $"{projectile.GetInstanceID()}, " +
                    $"collider={collider.name}, " +
                    $"error={exception}");
            }
        }

        private static void AttachCollisionProbe(
            Projectile projectile)
        {
            PruneCollisionReferences();
            var marker = projectile.GetComponentInChildren<
                EnemyBloodWallerRingBulletMarker>(true);
            if (marker == null)
            {
                var probeObject = new GameObject(
                    "3B85.1 Collision Probe");
                probeObject.SetActive(false);
                probeObject.layer =
                    ProjectileCollisionLayer >= 0
                        ? ProjectileCollisionLayer
                        : projectile.gameObject.layer;
                probeObject.transform.SetParent(
                    projectile.transform,
                    false);

                var body =
                    probeObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
                body.useFullKinematicContacts = true;
                body.simulated = false;

                var collider =
                    probeObject.AddComponent<CircleCollider2D>();
                collider.radius = 0.3f;
                collider.isTrigger = true;
                collider.enabled = false;

                marker = probeObject.AddComponent<
                    EnemyBloodWallerRingBulletMarker>();
                marker.Initialize(body, collider);
            }

            marker.gameObject.SetActive(true);
            marker.Arm(projectile);
            for (var index = 0;
                 index < ActiveBullets.Count;
                 index++)
            {
                var other = ActiveBullets[index];
                if (other != null &&
                    other.ProbeCollider != null &&
                    marker.ProbeCollider != null)
                {
                    Physics2D.IgnoreCollision(
                        marker.ProbeCollider,
                        other.ProbeCollider,
                        true);
                }
            }
            ActiveBullets.Add(marker);

            for (var index = 0;
                 index < WallColliders.Count;
                 index++)
            {
                if (marker.IgnoreWall(WallColliders[index]))
                {
                    collisionPairCount++;
                }
            }
        }

        private static void DisarmAllBullets()
        {
            var markers = ActiveBullets.ToArray();
            for (var index = 0;
                 index < markers.Length;
                 index++)
            {
                if (markers[index] != null)
                {
                    markers[index].Disarm();
                }
            }
            ActiveBullets.Clear();
        }

        private static void PruneCollisionReferences()
        {
            for (var index = WallColliders.Count - 1;
                 index >= 0;
                 index--)
            {
                var collider = WallColliders[index];
                if (collider == null)
                {
                    WallColliders.RemoveAt(index);
                }
            }

            for (var index = ActiveBullets.Count - 1;
                 index >= 0;
                 index--)
            {
                if (ActiveBullets[index] == null ||
                    !ActiveBullets[index].IsArmed)
                {
                    ActiveBullets.RemoveAt(index);
                }
            }
        }

        private static bool IsBloodWallerWall(
            GameObject wall)
        {
            return wall != null &&
                (wall.name.StartsWith(
                     "Blood Wall",
                     StringComparison.Ordinal) ||
                 wall.name.StartsWith(
                     "Big Blood Wall",
                     StringComparison.Ordinal));
        }

        private static bool IsSmallRingWall(
            GameObject wall)
        {
            return wall != null &&
                wall.name.StartsWith(
                    "Blood Wall",
                    StringComparison.Ordinal);
        }

        private static bool IsTarget(
            EnemyBloodWaller owner)
        {
            return owner != null &&
                owner.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(
                        owner.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static string NormalizeTargetName(
            string rawName)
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
                    name = name.Substring(
                        closingBracket + 2);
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

        private static void LoadProjectile()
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
                projectileHandle.Completed +=
                    OnProjectileLoaded;
            }
            catch (Exception exception)
            {
                Trace(
                    "projectile load failed: " +
                    $"error={exception}");
            }
        }

        private static void OnProjectileLoaded(
            AsyncOperationHandle<GameObject> handle)
        {
            if (!initialized)
            {
                return;
            }

            if (handle.Status !=
                    AsyncOperationStatus.Succeeded ||
                handle.Result == null ||
                handle.Result.GetComponent<Projectile>() == null)
            {
                Trace(
                    "projectile prefab invalid: " +
                    $"status={handle.Status}, " +
                    $"result={handle.Result != null}, " +
                    $"path={ProjectileAddress}.");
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
                PoolPrewarmCount,
                true);
            Trace(
                "projectile prefab loaded: " +
                $"path={ProjectileAddress}, " +
                $"poolPrewarm={PoolPrewarmCount}.");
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
                        "3b85.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

    }

    internal sealed class EnemyBloodWallerRingBulletMarker :
        MonoBehaviour
    {
        private Projectile projectile;
        private Rigidbody2D body;
        private CircleCollider2D probeCollider;
        private bool originalIsProjectilesParent;
        private int lastHandledFrame;
        private readonly HashSet<int> handledThisFrame =
            new HashSet<int>();

        internal bool IsArmed { get; private set; }

        internal Collider2D ProbeCollider => probeCollider;

        internal void Initialize(
            Rigidbody2D rigidbody,
            CircleCollider2D collider)
        {
            body = rigidbody;
            probeCollider = collider;
        }

        internal void Arm(Projectile owner)
        {
            projectile = owner;
            gameObject.layer =
                EnemyBloodWallerRingBulletMechanic
                    .ProjectileCollisionLayer >= 0
                    ? EnemyBloodWallerRingBulletMechanic
                        .ProjectileCollisionLayer
                    : projectile.gameObject.layer;
            originalIsProjectilesParent =
                projectile.IsProjectilesParent;
            projectile.IsProjectilesParent = true;
            body.simulated = true;
            probeCollider.enabled = true;
            IsArmed = true;
            handledThisFrame.Clear();
            lastHandledFrame = -1;
        }

        internal bool IgnoreWall(
            Collider2D wallCollider)
        {
            if (!IsArmed ||
                wallCollider == null ||
                probeCollider == null ||
                !probeCollider.enabled ||
                !wallCollider.enabled)
            {
                return false;
            }

            var wallLayerMask =
                1 << wallCollider.gameObject.layer;
            if ((Physics2D.GetLayerCollisionMask(
                     probeCollider.gameObject.layer) &
                 wallLayerMask) == 0)
            {
                return false;
            }

            Physics2D.IgnoreCollision(
                probeCollider,
                wallCollider,
                true);
            return true;
        }

        internal void Disarm()
        {
            IsArmed = false;
            EnemyBloodWallerRingBulletMechanic
                .UnregisterBullet(this);
            if (projectile != null)
            {
                projectile.IsProjectilesParent =
                    originalIsProjectilesParent;
            }
            projectile = null;
            if (probeCollider != null)
            {
                probeCollider.enabled = false;
            }
            if (body != null)
            {
                body.simulated = false;
            }
            handledThisFrame.Clear();
        }

        private void OnTriggerEnter2D(
            Collider2D collider)
        {
            HandleCollision(collider);
        }

        private void OnTriggerStay2D(
            Collider2D collider)
        {
            HandleCollision(collider);
        }

        private void HandleCollision(
            Collider2D collider)
        {
            if (!IsArmed ||
                projectile == null ||
                collider == null ||
                collider.GetComponentInParent<
                    EnemyBloodWallerRingBulletMarker>() != null ||
                EnemyBloodWallerRingBulletMechanic
                    .IsRegisteredWallCollider(collider))
            {
                return;
            }

            if (Time.frameCount != lastHandledFrame)
            {
                handledThisFrame.Clear();
                lastHandledFrame = Time.frameCount;
            }
            if (!handledThisFrame.Add(
                    collider.GetInstanceID()))
            {
                return;
            }

            EnemyBloodWallerRingBulletMechanic
                .InvokeProjectileCollision(
                    projectile,
                    collider);
        }

        private void OnDisable()
        {
            if (IsArmed)
            {
                Disarm();
            }
        }
    }
}
