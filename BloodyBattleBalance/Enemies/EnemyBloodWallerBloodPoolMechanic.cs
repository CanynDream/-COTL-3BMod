using BloodyBattleBalance.GameModes;
using DG.Tweening;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyBloodWallerBloodPoolMechanic
    {
        private const string TargetName = "Enemy Blood Waller";
        private const float EnemyMaxHealthDamageFraction = 0.25f;

        private static readonly FieldInfo WallBlockRadiusField =
            AccessTools.Field(
                typeof(EnemyBloodWaller),
                "wallBlockCreationRadius");

        private static readonly FieldInfo WallBlockLayerMaskField =
            AccessTools.Field(
                typeof(EnemyBloodWaller),
                "wallBlockCreationLayermask");

        private static readonly Action<
            BreakableObject,
            Health> BreakableObjectCollide =
                CreateBreakableObjectCollide();

        private static readonly Action<BreakableDoor>
            BreakableDoorBreak =
                CreateBreakableDoorBreak();

        private static bool initialized;
        private static bool shuttingDown;
        private static int initializedWallCount;
        private static int spawnedPoolCount;
        private static int destroyedObstacleCount;
        private static int damagedEnemyCount;
        private static int suppressedRingWallEnemyDamageCount;
        private static int suppressedWallCount;
        private static bool pendingWallPoint;
        private static int pendingWallPointFrame;
        private static Vector3 pendingWallPosition;

        private static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            initializedWallCount = 0;
            spawnedPoolCount = 0;
            destroyedObstacleCount = 0;
            damagedEnemyCount = 0;
            suppressedRingWallEnemyDamageCount = 0;
            suppressedWallCount = 0;
            pendingWallPoint = false;
            EnemyBoomerangBloodTrailMechanic
                .EnsureSharedBloodPoolAssets();
            Trace(
                "module initialized: " +
                "wall entry=EnemyBloodWaller.InitWall, " +
                "pool=TrapPoison+GoopBlood, " +
                "lifetime=4.0s, scale=1.10.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                pendingWallPoint = false;
            }
            Trace(
                "difficulty state changed: " +
                $"enabled={enabled}, " +
                $"walls={initializedWallCount}, " +
                $"pools={spawnedPoolCount}, " +
                $"destroyedObstacles={destroyedObstacleCount}, " +
                $"damagedEnemies={damagedEnemyCount}, " +
                $"ringWallEnemyDamageSuppressed=" +
                $"{suppressedRingWallEnemyDamageCount}, " +
                $"suppressedOutside={suppressedWallCount}.");
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            initialized = false;
            Trace(
                "module shut down: " +
                $"walls={initializedWallCount}, " +
                $"pools={spawnedPoolCount}, " +
                $"destroyedObstacles={destroyedObstacleCount}, " +
                $"damagedEnemies={damagedEnemyCount}, " +
                $"ringWallEnemyDamageSuppressed=" +
                $"{suppressedRingWallEnemyDamageCount}, " +
                $"suppressedOutside={suppressedWallCount}.");
        }

        private static void OnWallInitialized(
            EnemyBloodWaller owner,
            GameObject wall)
        {
            if (!IsEnabled ||
                owner == null ||
                !IsTarget(owner))
            {
                return;
            }

            if (wall == null)
            {
                Trace(
                    "wall blood pool skipped: wall missing, " +
                    $"owner={owner.name}.");
                return;
            }

            var position = wall.transform.position;
            var parent = wall.transform.parent != null
                ? wall.transform.parent
                : owner.transform.parent;
            Vector3 closestPoint;
            if (!IsWithinWalkableArea(
                    position,
                    out closestPoint))
            {
                suppressedWallCount++;
                SuppressWallOutsideWalkableArea(
                    wall,
                    position,
                    closestPoint);
                Trace(
                    "wall suppressed outside player walkable area: " +
                    $"owner={owner.name}, wall={wall.name}, " +
                    $"wallId={wall.GetInstanceID()}, " +
                    $"position={position}, " +
                    $"closest={closestPoint}, " +
                    $"suppressed={suppressedWallCount}.");
                return;
            }

            DestroyBlockingObstacles(
                owner,
                wall,
                position);
            EnemyBloodWallerRingCycleMechanic
                .RegisterRingWall(
                    owner,
                    wall);
            EnemyBloodWallerRingBulletMechanic
                .RegisterWallColliders(
                    wall);
            EnemyBloodWallerRingBulletMechanic
                .TryFireForWall(
                    owner,
                    wall,
                    position);
            initializedWallCount++;
            var spawned = false;
            try
            {
                spawned =
                    EnemyBoomerangBloodTrailMechanic
                        .SpawnSharedBloodPool(
                            position,
                            parent,
                            "blood-waller",
                            false);
            }
            catch (Exception exception)
            {
                Trace(
                    "wall blood pool threw: " +
                    $"owner={owner.name}, wall={wall.name}, " +
                    $"position={position}, error={exception}");
            }

            if (spawned)
            {
                spawnedPoolCount++;
            }

            Trace(
                "wall initialized: " +
                $"owner={owner.name}, ownerId={owner.GetInstanceID()}, " +
                $"wall={wall.name}, wallId={wall.GetInstanceID()}, " +
                $"position={position}, " +
                $"parent={(parent != null ? parent.name : "<null>")}, " +
                $"poolSpawned={spawned}, " +
                $"wallCount={initializedWallCount}, " +
                $"poolCount={spawnedPoolCount}, " +
                $"destroyedObstacles={destroyedObstacleCount}, " +
                $"damagedEnemies={damagedEnemyCount}, " +
                $"suppressedOutside={suppressedWallCount}.");
        }

        private static bool IsWithinWalkableArea(
            Vector3 position,
            out Vector3 closestPoint)
        {
            closestPoint = position;
            return BiomeGenerator.Instance != null &&
                BiomeGenerator.Instance.CurrentRoom != null &&
                BiomeGenerator.PointWithinIsland(
                    position,
                    out closestPoint,
                    false);
        }

        private static void SuppressWallOutsideWalkableArea(
            GameObject wall,
            Vector3 position,
            Vector3 closestPoint)
        {
            if (wall == null)
            {
                return;
            }

            wall.transform.DOKill();
            wall.transform.localScale = Vector3.zero;
            var colliders =
                wall.GetComponentsInChildren<Collider2D>(true);
            for (var index = 0;
                 index < colliders.Length;
                 index++)
            {
                if (colliders[index] != null)
                {
                    colliders[index].enabled = false;
                }
            }

            Trace(
                "outside wall made nonfunctional: " +
                $"wall={wall.name}, " +
                $"wallId={wall.GetInstanceID()}, " +
                $"position={position}, closest={closestPoint}.");
        }

        private static void DestroyBlockingObstacles(
            EnemyBloodWaller owner,
            GameObject wall,
            Vector3 position)
        {
            var radius = WallBlockRadiusField != null
                ? Convert.ToSingle(
                    WallBlockRadiusField.GetValue(owner))
                : 0.5f;
            var mask = WallBlockLayerMaskField != null
                ? ((LayerMask)WallBlockLayerMaskField
                    .GetValue(owner)).value
                : 512;
            var colliders = Physics2D.OverlapCircleAll(
                position,
                radius,
                mask);
            var handled = new HashSet<int>();
            for (var index = 0;
                 index < colliders.Length;
                 index++)
            {
                var collider = colliders[index];
                if (collider == null)
                {
                    continue;
                }

                if (wall != null &&
                    (collider.transform == wall.transform ||
                     collider.transform.IsChildOf(
                         wall.transform)))
                {
                    continue;
                }

                if (TryHandleObstacle(
                        owner,
                        wall,
                        collider,
                        handled))
                {
                    destroyedObstacleCount++;
                }
            }
        }

        private static bool TryHandleObstacle(
            EnemyBloodWaller owner,
            GameObject wall,
            Collider2D collider,
            HashSet<int> handled)
        {
            var health =
                collider.GetComponentInParent<Health>();
            if (health == null)
            {
                health = collider.GetComponentInChildren<Health>();
            }
            if (health != null &&
                handled.Add(health.GetInstanceID()))
            {
                if (health.isPlayer ||
                    health.isPlayerAlly ||
                    health.team == Health.Team.PlayerTeam)
                {
                    Trace(
                        "wall ignored player-team health: " +
                        $"health={health.name}, " +
                        $"healthId={health.GetInstanceID()}, " +
                        $"team={health.team}, " +
                        $"wall={wall.name}.");
                    return false;
                }

                if (IsEnemyHealth(health))
                {
                    if (IsSmallRingWall(wall))
                    {
                        suppressedRingWallEnemyDamageCount++;
                        Trace(
                            "ring wall ignored enemy health damage: " +
                            $"enemy={health.name}, " +
                            $"enemyId={health.GetInstanceID()}, " +
                            $"team={health.team}, " +
                            $"wall={wall.name}, " +
                            $"suppressed=" +
                            $"{suppressedRingWallEnemyDamageCount}.");
                        return false;
                    }

                    DamageEnemyAtWall(
                        wall,
                        health);
                    return false;
                }

                if (health.HP <= 0f ||
                    health.invincible ||
                    health.untouchable)
                {
                    Trace(
                        "wall obstacle cannot be destroyed: " +
                        $"obstacle={health.name}, " +
                        $"hp={health.HP:F2}, " +
                        $"invincible={health.invincible}, " +
                        $"untouchable={health.untouchable}.");
                    return false;
                }

                var obstacleName = health.name;
                var obstacleId = health.GetInstanceID();
                var destroyed = health.DealDamage(
                    float.MaxValue,
                    wall,
                    wall.transform.position,
                    true,
                    Health.AttackTypes.Melee,
                    true,
                    Health.AttackFlags.ForceKill);
                if (!destroyed)
                {
                    Trace(
                        "wall obstacle destruction rejected: " +
                        $"obstacle={obstacleName}, " +
                        $"obstacleId={obstacleId}, " +
                        $"hp={health.HP:F2}, " +
                        $"wall={wall.name}.");
                    return false;
                }

                Trace(
                    "blood wall destroyed destructible obstacle: " +
                    $"obstacle={obstacleName}, " +
                    $"obstacleId={obstacleId}, " +
                    $"wall={wall.name}, " +
                    $"position={wall.transform.position}.");
                return true;
            }

            var breakable = collider
                .GetComponentInParent<BreakableObject>();
            if (breakable != null &&
                handled.Add(breakable.GetInstanceID()))
            {
                if (BreakableObjectCollide != null)
                {
                    breakable.HP = 0;
                    BreakableObjectCollide(
                        breakable,
                        owner.health);
                }
                else
                {
                    UnityEngine.Object.Destroy(
                        breakable.gameObject);
                }

                Trace(
                    "blood wall destroyed breakable object: " +
                    $"obstacle={breakable.name}, " +
                    $"obstacleId={breakable.GetInstanceID()}, " +
                    $"wall={wall.name}, " +
                    $"position={wall.transform.position}.");
                return true;
            }

            var door =
                collider.GetComponentInParent<BreakableDoor>();
            if (door != null &&
                handled.Add(door.GetInstanceID()))
            {
                if (BreakableDoorBreak != null)
                {
                    BreakableDoorBreak(door);
                }
                else
                {
                    UnityEngine.Object.Destroy(
                        door.gameObject);
                }

                Trace(
                    "blood wall destroyed breakable door: " +
                    $"obstacle={door.name}, " +
                    $"obstacleId={door.GetInstanceID()}, " +
                    $"wall={wall.name}, " +
                    $"position={wall.transform.position}.");
                return true;
            }

            if (handled.Add(collider.gameObject.GetInstanceID()))
            {
                Trace(
                    "wall obstacle has no destructible component: " +
                    $"obstacle={collider.name}, " +
                    $"obstacleId={collider.gameObject.GetInstanceID()}, " +
                    $"layer={collider.gameObject.layer}, " +
                    $"wall={wall.name}, " +
                    $"position={wall.transform.position}.");
            }
            return false;
        }

        private static bool IsEnemyHealth(
            Health health)
        {
            return health != null &&
                !health.isPlayer &&
                !health.isPlayerAlly &&
                (health.team == Health.Team.Team2 ||
                 health.team == Health.Team.DangerousAnimals ||
                 health.team == Health.Team.KillAll ||
                 health.GetComponent<UnitObject>() != null);
        }

        private static bool IsSmallRingWall(
            GameObject wall)
        {
            return wall != null &&
                wall.name.StartsWith(
                    "Blood Wall",
                    StringComparison.Ordinal);
        }

        private static void DamageEnemyAtWall(
            GameObject wall,
            Health enemy)
        {
            var obstacleName = enemy.name;
            var obstacleId = enemy.GetInstanceID();
            var damage =
                enemy.totalHP *
                EnemyMaxHealthDamageFraction;
            if (damage <= 0f)
            {
                Trace(
                    "wall enemy damage skipped: " +
                    $"enemy={obstacleName}, " +
                    $"enemyId={obstacleId}, " +
                    $"totalHP={enemy.totalHP:F2}.");
                return;
            }

            var hpBefore = enemy.HP;
            var dealt = enemy.DealDamage(
                damage,
                wall,
                wall.transform.position,
                true,
                Health.AttackTypes.Melee,
                true,
                Health.AttackFlags.DoesntChargeRelics);
            if (!dealt)
            {
                Trace(
                    "wall enemy damage rejected: " +
                    $"enemy={obstacleName}, " +
                    $"enemyId={obstacleId}, " +
                    $"team={enemy.team}, " +
                    $"hp={hpBefore:F2}, " +
                    $"damage={damage:F2}, " +
                    $"invincible={enemy.invincible}, " +
                    $"untouchable={enemy.untouchable}.");
                return;
            }

            damagedEnemyCount++;
            Trace(
                "blood wall damaged enemy for 25% max health: " +
                $"enemy={obstacleName}, " +
                $"enemyId={obstacleId}, " +
                $"team={enemy.team}, " +
                $"maxHP={enemy.totalHP:F2}, " +
                $"damage={damage:F2}, " +
                $"hpBefore={hpBefore:F2}, " +
                $"hpAfter={enemy.HP:F2}, " +
                $"wall={wall.name}, " +
                $"damagedEnemies={damagedEnemyCount}.");
        }

        private static Action<BreakableObject, Health>
            CreateBreakableObjectCollide()
        {
            try
            {
                var method = AccessTools.Method(
                    typeof(BreakableObject),
                    "Collide",
                    new[]
                    {
                        typeof(Health)
                    });
                return method == null
                    ? null
                    : (Action<BreakableObject, Health>)
                        Delegate.CreateDelegate(
                            typeof(Action<BreakableObject, Health>),
                            method);
            }
            catch
            {
                return null;
            }
        }

        private static Action<BreakableDoor>
            CreateBreakableDoorBreak()
        {
            try
            {
                var method = AccessTools.Method(
                    typeof(BreakableDoor),
                    "BreakDoor");
                return method == null
                    ? null
                    : (Action<BreakableDoor>)
                        Delegate.CreateDelegate(
                            typeof(Action<BreakableDoor>),
                            method);
            }
            catch
            {
                return null;
            }
        }

        private static bool IsTarget(
            EnemyBloodWaller owner)
        {
            return owner != null &&
                owner.gameObject != null &&
                string.Equals(
                    NormalizeTargetName(owner.gameObject.name),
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
                        "3b85.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyBloodWaller),
            "CheckWallObstacles")]
        private static class CheckWallObstaclesPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyBloodWaller __instance,
                Vector3 point,
                ref bool __result)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    return true;
                }

                pendingWallPoint = true;
                pendingWallPointFrame = Time.frameCount;
                pendingWallPosition = point;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(BiomeGenerator),
            nameof(BiomeGenerator.PointWithinIsland))]
        private static class PointWithinIslandPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                Vector3 point,
                out Vector3 closestPoint,
                ref bool __result)
            {
                if (!IsEnabled ||
                    !pendingWallPoint ||
                    pendingWallPointFrame != Time.frameCount)
                {
                    pendingWallPoint = false;
                    closestPoint = point;
                    return true;
                }

                if ((point - pendingWallPosition)
                        .sqrMagnitude >
                    0.000001f)
                {
                    closestPoint = point;
                    return true;
                }

                pendingWallPoint = false;
                var mask = LayerMask.GetMask(
                    "Island",
                    "Obstacles Player Ignore");
                var hit = Physics2D.Raycast(
                    Vector3.zero,
                    point.normalized,
                    point.magnitude,
                    mask);
                closestPoint = hit.collider != null
                    ? hit.point
                    : point;
                __result = hit.collider == null;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyBloodWaller),
            "InitWall")]
        private static class InitWallPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyBloodWaller __instance,
                GameObject wall)
            {
                OnWallInitialized(__instance, wall);
            }
        }
    }
}
