using BloodyBattleBalance.GameModes;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderBigDashBulletMechanic
    {
        private const string ProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        private const float EffectiveProjectileSpeed = 4f;
        private const float SpawnOffset = 0.4f;
        private const float FallbackColliderDiameter = 0.6f;
        private const int MaximumShotsPerFrame = 8;

        private sealed class StreamState
        {
            internal Projectile LastProjectile;
            internal float ColliderDiameter;
            internal bool LoggedFirstShot;
        }

        private static readonly ConditionalWeakTable<
            EnemySpider,
            StreamState> Streams =
                new ConditionalWeakTable<EnemySpider, StreamState>();

        private static AsyncOperationHandle<GameObject>
            projectilePrefabHandle;

        private static GameObject projectilePrefab;
        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            LoadProjectilePrefab();
            Debug.Log(
                "[3B42.1] Big Dash Spider rear dash shots armed: " +
                "native enemy projectiles spaced by tangent collider " +
                "diameter, moving opposite to the dash at the standard " +
                "native enemy projectile speed of 4.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                LoadProjectilePrefab();
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            projectilePrefab = null;
            if (projectilePrefabHandle.IsValid())
            {
                Addressables.Release(projectilePrefabHandle);
            }

            projectilePrefabHandle =
                default(AsyncOperationHandle<GameObject>);
        }

        internal static void BeginDash(EnemySpider enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var state = Streams.GetOrCreateValue(enemy);
            state.LastProjectile = null;
            state.ColliderDiameter = 0f;
            state.LoggedFirstShot = false;
        }

        internal static void EndDash(EnemySpider enemy)
        {
            if (enemy == null)
            {
                return;
            }

            StreamState state;
            if (Streams.TryGetValue(enemy, out state))
            {
                state.LastProjectile = null;
                state.ColliderDiameter = 0f;
                state.LoggedFirstShot = false;
            }
        }

        internal static int TryFire(
            EnemySpider enemy,
            float dashAngle)
        {
            if (!IsEnabled ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.CurrentHP <= 0f ||
                !enemy.isActiveAndEnabled)
            {
                return 0;
            }

            if (projectilePrefab == null)
            {
                LoadProjectilePrefab();
                return 0;
            }

            var state = Streams.GetOrCreateValue(enemy);
            var direction = new Vector3(
                Mathf.Cos(dashAngle * Mathf.Deg2Rad),
                Mathf.Sin(dashAngle * Mathf.Deg2Rad));
            var tailPosition =
                enemy.transform.position +
                direction * -SpawnOffset;
            var fired = 0;

            while (fired < MaximumShotsPerFrame)
            {
                var spawnPosition = tailPosition;
                if (state.LastProjectile != null)
                {
                    var spacing = state.ColliderDiameter > 0f
                        ? state.ColliderDiameter
                        : FallbackColliderDiameter;
                    var gap = Vector3.Dot(
                        tailPosition -
                        state.LastProjectile.transform.position,
                        direction);
                    if (gap < spacing - 0.001f)
                    {
                        break;
                    }

                    spawnPosition =
                        state.LastProjectile.transform.position +
                        direction * spacing;
                }

                var projectile = SpawnProjectile(
                    enemy,
                    dashAngle,
                    spawnPosition);
                if (projectile == null)
                {
                    break;
                }

                fired++;
                state.LastProjectile = projectile;
                if (state.ColliderDiameter <= 0f)
                {
                    state.ColliderDiameter =
                        MeasureColliderDiameter(
                            projectile,
                            direction);
                }

                if (!state.LoggedFirstShot)
                {
                    state.LoggedFirstShot = true;
                    Debug.Log(
                        "[3B42.1] Dash bullet stream started: " +
                        $"enemy={enemy.name}, " +
                        $"speed={projectile.Speed:F2}, " +
                        $"speedMultiplier={projectile.SpeedMultiplier:F2}, " +
                        $"effectiveSpeed=" +
                        $"{projectile.Speed * projectile.SpeedMultiplier:F2}, " +
                        $"dashAngle={dashAngle:F2}, " +
                        $"bulletAngle={projectile.Angle:F2}, " +
                        $"colliderDiameter=" +
                        $"{state.ColliderDiameter:F3}, " +
                        "spacing=tangent.");
                }
            }

            return fired;
        }

        internal static bool TryFireSingle(
            EnemySpider enemy,
            float dashAngle)
        {
            if (!IsEnabled ||
                enemy == null ||
                enemy.health == null ||
                enemy.health.CurrentHP <= 0f ||
                !enemy.isActiveAndEnabled)
            {
                return false;
            }

            if (projectilePrefab == null)
            {
                LoadProjectilePrefab();
                return false;
            }

            var direction = new Vector3(
                Mathf.Cos(dashAngle * Mathf.Deg2Rad),
                Mathf.Sin(dashAngle * Mathf.Deg2Rad));
            var spawnPosition =
                enemy.transform.position +
                direction * -SpawnOffset;
            return SpawnProjectile(
                enemy,
                dashAngle,
                spawnPosition) != null;
        }

        private static Projectile SpawnProjectile(
            EnemySpider enemy,
            float dashAngle,
            Vector3 spawnPosition)
        {
            var projectileObject = ObjectPool.Spawn(
                projectilePrefab,
                enemy.transform.parent);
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

            var angle = Mathf.Repeat(dashAngle + 180f, 360f);
            projectile.transform.position = spawnPosition;
            // ArrowTurrets/Image is authored with an X-axis billboard tilt.
            // Rotating the parent on Z skews that tilted sprite in projection.
            projectile.transform.rotation = Quaternion.identity;
            projectile.Angle = angle;
            projectile.AngleIncrement = 0f;
            projectile.angleNoiseAmplitude = 0f;
            projectile.angleNoiseFrequency = 0f;
            projectile.followDirection = false;
            projectile.turningSpeedMultiplier = 0f;
            projectile.team = enemy.health.team;
            projectile.Speed = EffectiveProjectileSpeed;
            projectile.SpeedMultiplier = 1f;
            projectile.homeInOnTarget = false;
            projectile.temporaryHomeInOnTarget = false;
            projectile.Explosive = false;
            projectile.Owner = enemy.health;
            projectile.SetOwner(enemy.gameObject);
            ConfigureBulletVisuals(projectile);

            var target = enemy.TargetEnemy;
            if (target != null)
            {
                projectile.SetTarget(target);
            }

            return projectile;
        }

        private static void ConfigureBulletVisuals(
            Projectile projectile)
        {
            if (projectile.Trail != null)
            {
                projectile.Trail.Clear();
                projectile.Trail.emit = true;
                projectile.Trail.enabled = true;
                projectile.Trail.minDistance = Mathf.Min(
                    projectile.Trail.minDistance,
                    0.025f);
                projectile.Trail.timeInterval = Mathf.Min(
                    projectile.Trail.timeInterval,
                    0.02f);
            }

            if (projectile.LQ_Trail != null)
            {
                projectile.LQ_Trail.Clear();
                projectile.LQ_Trail.emitting =
                    projectile.Trail == null;
                projectile.LQ_Trail.enabled =
                    projectile.Trail == null;
            }

            foreach (var child in
                projectile.GetComponentsInChildren<Transform>(true))
            {
                if (child != null &&
                    child.name == "StencilLighting_Volumetric")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private static float MeasureColliderDiameter(
            Projectile projectile,
            Vector3 direction)
        {
            var maximumLength = 0f;
            var colliders =
                projectile.GetComponentsInChildren<Collider2D>(true);
            foreach (var collider in colliders)
            {
                if (collider == null ||
                    !collider.enabled)
                {
                    continue;
                }

                var bounds = collider.bounds;
                var projectedExtent =
                    Mathf.Abs(direction.x) * bounds.extents.x +
                    Mathf.Abs(direction.y) * bounds.extents.y;
                maximumLength = Mathf.Max(
                    maximumLength,
                    projectedExtent * 2f);
            }

            return maximumLength > 0.05f
                ? maximumLength
                : FallbackColliderDiameter;
        }

        private static void LoadProjectilePrefab()
        {
            if (!initialized ||
                projectilePrefab != null ||
                projectilePrefabHandle.IsValid())
            {
                return;
            }

            projectilePrefabHandle =
                Addressables.LoadAssetAsync<GameObject>(
                    ProjectileAddress);
            projectilePrefabHandle.Completed += OnProjectileLoaded;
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
                handle.Result == null)
            {
                Debug.LogError(
                    "[3B42.1] Could not load the Big Dash Spider " +
                    $"projectile: {ProjectileAddress}.");
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                projectilePrefabHandle =
                    default(AsyncOperationHandle<GameObject>);
                return;
            }

            projectilePrefab = handle.Result;
            var prefabProjectile =
                projectilePrefab.GetComponent<Projectile>();
            if (prefabProjectile == null)
            {
                Debug.LogError(
                    "[3B42.1] ArrowTurrets prefab has no Projectile " +
                    "component; bullet speed cannot be initialized.");
                Addressables.Release(handle);
                projectilePrefab = null;
                projectilePrefabHandle =
                    default(AsyncOperationHandle<GameObject>);
                return;
            }

            Debug.Log(
                "[3B42.1] Big Dash Spider projectile loaded: " +
                $"{ProjectileAddress}, " +
                $"speed={EffectiveProjectileSpeed:F2}, " +
                "speedMultiplier=1.00, " +
                $"effectiveSpeed={EffectiveProjectileSpeed:F2}.");
        }
    }
}
