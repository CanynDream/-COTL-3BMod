using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Weapons
{
    [HarmonyPatch(typeof(ThrownAxe), nameof(ThrownAxe.BeginThrow))]
    internal static class ThrownAxeEnemyBulletDestroyerPatch
    {
        private static void Postfix(ThrownAxe __instance)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                __instance == null)
            {
                return;
            }

            var destroyer =
                __instance.GetComponent<ThrownAxeEnemyBulletDestroyer>();
            if (destroyer == null)
            {
                destroyer =
                    __instance.gameObject.AddComponent<ThrownAxeEnemyBulletDestroyer>();
            }

            destroyer.Initialize(__instance);
        }
    }

    internal sealed class ThrownAxeEnemyBulletDestroyer : MonoBehaviour
    {
        private const int InitialOverlapCapacity = 32;
        private const float MinimumSweepRadius = 0.1f;
        private const float ProjectileRadiusPadding = 0.1f;
        private const float DirectionEpsilon = 0.000001f;
        private const float WallHitParticleScale = 0.2f;
        private const float WallHitStreakWindow = 0.45f;
        private const float WallHitScaleStep = 0.2f;
        private const float MaxWallHitScaleMultiplier = 2.6f;
        private const string WallHitSoundPath =
            "event:/player/Curses/arrow_hitwall";

        private static readonly AccessTools.FieldRef<GrenadeBullet, Health.Team>
            GrenadeTeam = AccessTools.FieldRefAccess<GrenadeBullet, Health.Team>(
                "Team");
        private static readonly MethodInfo EmitParticleMethod =
            AccessTools.Method(typeof(Projectile), "EmitParticle");
        private static readonly MethodInfo SpawnChunksMethod =
            AccessTools.Method(typeof(Projectile), "SpawnChunks");
        private static readonly AccessTools.FieldRef<Projectile, GameObject>
            HitPrefab = AccessTools.FieldRefAccess<Projectile, GameObject>(
                "hitPrefab");
        private static readonly AccessTools.FieldRef<Projectile, GameObject>
            HitParticleObject =
                AccessTools.FieldRefAccess<Projectile, GameObject>(
                    "hitParticleObj");

        private readonly HashSet<int> processedThisFrame = new HashSet<int>();
        private Dictionary<int, Vector3> previousProjectilePositions =
            new Dictionary<int, Vector3>();
        private Dictionary<int, Vector3> currentProjectilePositions =
            new Dictionary<int, Vector3>();
        private Collider2D[] overlaps =
            new Collider2D[InitialOverlapCapacity];
        private ThrownAxe axe;
        private Vector3 previousPosition;
        private float sweepRadius;
        private float lastWallHitTime = float.NegativeInfinity;
        private int wallHitStreak;
        private static bool feedbackFailureLogged;

        internal void Initialize(ThrownAxe owner)
        {
            axe = owner;
            previousPosition = owner.transform.position;
            sweepRadius = CalculateSweepRadius(owner);
            processedThisFrame.Clear();
            previousProjectilePositions.Clear();
            currentProjectilePositions.Clear();
            ResetWallHitStreak();

            Plugin.DebugLog(
                $"3BMod thrown-axe enemy-bullet destruction active: " +
                $"axe={owner.name}, sweepRadius={sweepRadius:F2}.");

            if (EmitParticleMethod == null || SpawnChunksMethod == null)
            {
                Plugin.DebugLog(
                    "3BMod thrown-axe wall-hit feedback members missing: " +
                    $"emitParticle={EmitParticleMethod != null}, " +
                    $"spawnChunks={SpawnChunksMethod != null}.");
            }
        }

        private void LateUpdate()
        {
            if (axe == null || !axe.isActiveAndEnabled)
            {
                return;
            }

            var currentPosition = axe.transform.position;
            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                previousPosition = currentPosition;
                previousProjectilePositions.Clear();
                currentProjectilePositions.Clear();
                ResetWallHitStreak();
                return;
            }

            processedThisFrame.Clear();

            SweepRegisteredProjectiles(previousPosition, currentPosition);
            SweepPhysics(previousPosition, currentPosition);

            var oldProjectilePositions = previousProjectilePositions;
            previousProjectilePositions = currentProjectilePositions;
            currentProjectilePositions = oldProjectilePositions;
            previousPosition = currentPosition;
        }

        private void SweepRegisteredProjectiles(Vector3 from, Vector3 to)
        {
            var projectiles = Projectile.Projectiles;
            if (projectiles == null)
            {
                return;
            }

            currentProjectilePositions.Clear();

            for (var index = projectiles.Count - 1; index >= 0; index--)
            {
                var projectile = projectiles[index];
                if (projectile == null ||
                    !projectile.isActiveAndEnabled)
                {
                    continue;
                }

                var position = projectile.transform.position;
                var instanceId = projectile.GetInstanceID();
                if (!previousProjectilePositions.TryGetValue(
                        instanceId,
                        out var previousProjectilePosition))
                {
                    previousProjectilePosition = position;
                }

                if (!IsEnemyTeam(projectile.team))
                {
                    currentProjectilePositions[instanceId] = position;
                    continue;
                }

                var combinedRadius =
                    sweepRadius + GetColliderRadius(projectile.gameObject);
                if (!IsSegmentWithinSweep(
                        previousProjectilePosition,
                        position,
                        from,
                        to,
                        combinedRadius))
                {
                    currentProjectilePositions[instanceId] = position;
                    continue;
                }

                if (!processedThisFrame.Add(instanceId))
                {
                    continue;
                }

                var team = projectile.team;
                DestroyProjectileWithWallHitFeedback(
                    projectile,
                    axe.transform.position);
                LogDestroyed("Projectile", team, position);
            }
        }

        private void SweepPhysics(Vector3 from, Vector3 to)
        {
            var start = new Vector2(from.x, from.y);
            var end = new Vector2(to.x, to.y);
            var distance = Vector2.Distance(start, end);
            var sampleSpacing = Mathf.Max(0.05f, sweepRadius * 0.5f);
            var sampleCount = Mathf.Max(
                1,
                Mathf.CeilToInt(distance / sampleSpacing));

            for (var sample = 0; sample < sampleCount; sample++)
            {
                var progress = sampleCount == 1
                    ? 0f
                    : sample / (float)(sampleCount - 1);
                var center = Vector2.Lerp(start, end, progress);
                var count = Physics2D.OverlapCircleNonAlloc(
                    center,
                    sweepRadius,
                    overlaps,
                    ~0);
                if (count == overlaps.Length)
                {
                    // A collision-free sample normally returns only a few
                    // colliders. Use an exact query when the buffer saturates.
                    var all = Physics2D.OverlapCircleAll(
                        center,
                        sweepRadius,
                        ~0);
                    foreach (var overlap in all)
                    {
                        ProcessCollider(overlap);
                    }

                    continue;
                }

                for (var index = 0; index < count; index++)
                {
                    ProcessCollider(overlaps[index]);
                }
            }
        }

        private void ProcessCollider(Collider2D overlap)
        {
            if (overlap == null || overlap.gameObject == axe.gameObject)
            {
                return;
            }

            var projectile = overlap.GetComponentInParent<Projectile>();
            if (projectile != null)
            {
                if (IsEnemyTeam(projectile.team) &&
                    processedThisFrame.Add(projectile.GetInstanceID()))
                {
                    var team = projectile.team;
                    var position = projectile.transform.position;
                    DestroyProjectileWithWallHitFeedback(
                        projectile,
                        axe.transform.position);
                    LogDestroyed("Projectile", team, position);
                }

                return;
            }

            var grenade = overlap.GetComponentInParent<GrenadeBullet>();
            if (grenade != null)
            {
                var team = GrenadeTeam(grenade);
                if (IsEnemyTeam(team) &&
                    processedThisFrame.Add(grenade.GetInstanceID()))
                {
                    var position = grenade.transform.position;
                    Destroy(grenade.gameObject);
                    LogDestroyed("GrenadeBullet", team, position);
                }

                return;
            }

            var legacyBullet = overlap.GetComponentInParent<Bullet>();
            if (legacyBullet != null &&
                IsEnemyLegacyBullet(legacyBullet) &&
                processedThisFrame.Add(legacyBullet.GetInstanceID()))
            {
                var position = legacyBullet.transform.position;
                Destroy(legacyBullet.gameObject);
                LogDestroyed("Bullet", Health.Team.PlayerTeam, position);
            }
        }

        private static bool IsEnemyLegacyBullet(Bullet bullet)
        {
            return bullet.target != null &&
                bullet.target.team == Health.Team.PlayerTeam;
        }

        private static bool IsEnemyTeam(Health.Team team)
        {
            return team != Health.Team.Neutral &&
                team != Health.Team.PlayerTeam;
        }

        private void DestroyProjectileWithWallHitFeedback(
            Projectile projectile,
            Vector3 impactPosition)
        {
            try
            {
                PlayNativeWallHitFeedback(projectile, impactPosition);
            }
            catch (System.Exception exception)
            {
                if (!feedbackFailureLogged)
                {
                    feedbackFailureLogged = true;
                    Debug.LogWarning(
                        "[3B96.0] Native wall-hit feedback failed; " +
                        $"projectile will still be removed: {exception}");
                }
            }

            projectile.DestroyProjectile(true);
        }

        private void PlayNativeWallHitFeedback(
            Projectile projectile,
            Vector3 impactPosition)
        {
            var settings = SettingsManager.Settings;
            var performanceMode =
                settings != null &&
                settings.Game != null &&
                settings.Game.PerformanceMode;
            if (!projectile.CollideOnlyTargets ||
                !performanceMode)
            {
                var wallHitScaleMultiplier =
                    NextWallHitScaleMultiplier();
                if (EmitParticleMethod != null)
                {
                    EmitParticleMethod.Invoke(
                        projectile,
                        new object[]
                        {
                            WallHitParticleScale *
                            wallHitScaleMultiplier
                        });
                }

                var arrowImage = projectile.ArrowImage;
                if (arrowImage != null)
                {
                    var hitPrefab = HitPrefab(projectile);
                    if (hitPrefab != null)
                    {
                        var hitParticle = ObjectPool.Spawn(
                            hitPrefab,
                            arrowImage.position,
                            Quaternion.identity);
                        if (hitParticle != null)
                        {
                            hitParticle.transform.localScale =
                                hitPrefab.transform.localScale *
                                wallHitScaleMultiplier;
                        }

                        HitParticleObject(projectile) = hitParticle;
                    }
                }

                if (SpawnChunksMethod != null)
                {
                    SpawnChunksMethod.Invoke(
                        projectile,
                        new object[] { impactPosition });
                }
            }

            CameraManager.shakeCamera(
                0.2f * projectile.ScreenShakeMultiplier,
                Utils.GetAngle(
                    projectile.transform.position,
                    impactPosition));
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayOneShot(
                    WallHitSoundPath,
                    projectile.transform.position);
            }
        }

        private float NextWallHitScaleMultiplier()
        {
            var now = Time.unscaledTime;
            if (now - lastWallHitTime >
                WallHitStreakWindow)
            {
                wallHitStreak = 1;
            }
            else
            {
                wallHitStreak++;
            }

            lastWallHitTime = now;
            return Mathf.Min(
                MaxWallHitScaleMultiplier,
                1f + (wallHitStreak - 1f) * WallHitScaleStep);
        }

        private void ResetWallHitStreak()
        {
            lastWallHitTime = float.NegativeInfinity;
            wallHitStreak = 0;
        }

        private static bool IsSegmentWithinSweep(
            Vector3 projectileFrom,
            Vector3 projectileTo,
            Vector3 axeFrom,
            Vector3 axeTo,
            float radius)
        {
            if (SegmentsIntersect(
                    projectileFrom,
                    projectileTo,
                    axeFrom,
                    axeTo))
            {
                return true;
            }

            var radiusSquared = radius * radius;
            return SqrDistancePointToSegment(projectileFrom, axeFrom, axeTo) <=
                    radiusSquared ||
                SqrDistancePointToSegment(projectileTo, axeFrom, axeTo) <=
                    radiusSquared ||
                SqrDistancePointToSegment(axeFrom, projectileFrom, projectileTo) <=
                    radiusSquared ||
                SqrDistancePointToSegment(axeTo, projectileFrom, projectileTo) <=
                    radiusSquared;
        }

        private static float SqrDistancePointToSegment(
            Vector3 point,
            Vector3 segmentStart,
            Vector3 segmentEnd)
        {
            var target = new Vector2(point.x, point.y);
            var start = new Vector2(segmentStart.x, segmentStart.y);
            var end = new Vector2(segmentEnd.x, segmentEnd.y);
            var segment = end - start;
            var lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.000001f)
            {
                return Vector2.SqrMagnitude(target - start);
            }

            var progress = Mathf.Clamp01(
                Vector2.Dot(target - start, segment) / lengthSquared);
            var closest = start + segment * progress;
            return Vector2.SqrMagnitude(target - closest);
        }

        private static bool SegmentsIntersect(
            Vector3 firstStart,
            Vector3 firstEnd,
            Vector3 secondStart,
            Vector3 secondEnd)
        {
            var a = new Vector2(firstStart.x, firstStart.y);
            var b = new Vector2(firstEnd.x, firstEnd.y);
            var c = new Vector2(secondStart.x, secondStart.y);
            var d = new Vector2(secondEnd.x, secondEnd.y);

            var firstCross = Cross(b - a, c - a);
            var secondCross = Cross(b - a, d - a);
            var thirdCross = Cross(d - c, a - c);
            var fourthCross = Cross(d - c, b - c);

            if (firstCross * secondCross < 0f &&
                thirdCross * fourthCross < 0f)
            {
                return true;
            }

            return Mathf.Abs(firstCross) <= DirectionEpsilon &&
                    IsPointOnSegment(c, a, b) ||
                Mathf.Abs(secondCross) <= DirectionEpsilon &&
                    IsPointOnSegment(d, a, b) ||
                Mathf.Abs(thirdCross) <= DirectionEpsilon &&
                    IsPointOnSegment(a, c, d) ||
                Mathf.Abs(fourthCross) <= DirectionEpsilon &&
                    IsPointOnSegment(b, c, d);
        }

        private static bool IsPointOnSegment(
            Vector2 point,
            Vector2 segmentStart,
            Vector2 segmentEnd)
        {
            return point.x >= Mathf.Min(segmentStart.x, segmentEnd.x) &&
                point.x <= Mathf.Max(segmentStart.x, segmentEnd.x) &&
                point.y >= Mathf.Min(segmentStart.y, segmentEnd.y) &&
                point.y <= Mathf.Max(segmentStart.y, segmentEnd.y);
        }

        private static float Cross(Vector2 first, Vector2 second)
        {
            return first.x * second.y - first.y * second.x;
        }

        private static float CalculateSweepRadius(ThrownAxe owner)
        {
            var radius = MinimumSweepRadius;
            var colliders = owner.GetComponentsInChildren<Collider2D>(true);
            foreach (var collider in colliders)
            {
                if (collider == null)
                {
                    continue;
                }

                var extents = collider.bounds.extents;
                radius = Mathf.Max(radius, extents.x, extents.y);
            }

            return radius;
        }

        private static float GetColliderRadius(GameObject target)
        {
            var radius = 0f;
            var colliders = target.GetComponentsInChildren<Collider2D>(true);
            foreach (var collider in colliders)
            {
                if (collider == null)
                {
                    continue;
                }

                var extents = collider.bounds.extents;
                radius = Mathf.Max(radius, extents.x, extents.y);
            }

            return radius + ProjectileRadiusPadding;
        }

        private static void LogDestroyed(
            string projectileType,
            Health.Team team,
            Vector3 position)
        {
            Plugin.DebugLog(
                $"3BMod thrown axe destroyed enemy bullet: " +
                $"type={projectileType}, team={team}, position={position}.");
        }
    }
}
