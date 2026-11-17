using BloodyBattleBalance.GameModes;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyLavaSnailBigEnhancementMechanic
    {
        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            Transform> BombOrigin =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    Transform>(
                        "bombOrigin");

        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            GameObject> TargetedArrowPrefab =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    GameObject>(
                        "targetedArrowPrefab");

        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            int> NumTargetedShots =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    int>(
                        "numTargetedShots");

        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            float> BombDistanceFromTarget =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    float>(
                        "bombDistanceFromTarget");

        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            Vector2> TargetedShotsDistanceRange =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    Vector2>(
                        "targetedShotsDistanceRange");

        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            float> TargetedProjectileStartHeight =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    float>(
                        "targetedProjectileStartHeight");

        private static readonly AccessTools.FieldRef<
            EnemyLavaSnailBig,
            float> GravSpeed =
                AccessTools.FieldRefAccess<
                    EnemyLavaSnailBig,
                    float>(
                        "gravSpeed");

        private static readonly AccessTools.FieldRef<
            LavaTrail,
            GameObject> TrailLavaPrefab =
                AccessTools.FieldRefAccess<
                    LavaTrail,
                    GameObject>(
                        "trapLavaPrefab");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B73.1] Lava Snail Big armed: " +
                "mortarImpactLava=true.");
            Trace(
                "initialize: " +
                $"activeMode={IsEnabled}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                Trace("disabled.");
            }
        }

        internal static void Shutdown()
        {
            Trace("shutdown.");
        }

        private static void LookAtAngle(
            EnemyLavaSnailBig enemy,
            float angle)
        {
            enemy.state.facingAngle = angle;
            enemy.state.LookAngle = angle;
        }

        private static IEnumerator EnhancedTargetShootRoutine(
            EnemyLavaSnailBig enemy)
        {
            enemy.Spine.AnimationState.SetAnimation(
                0,
                enemy.SignPostAttackAnimation,
                enemy.LoopSignPostAttackAnimation);
            enemy.state.CURRENT_STATE =
                StateMachine.State.SignPostAttack;
            AudioManager.Instance.PlayOneShot(
                enemy.ProjectileA_StartSFX,
                enemy.transform.position);

            var progress = 0f;
            var duration = enemy.SignPostAttackDuration;
            while ((progress += Time.deltaTime) <
                   duration / enemy.Spine.timeScale)
            {
                var flashes = enemy.SimpleSpineFlashes;
                for (var index = 0;
                     index < flashes.Length;
                     index++)
                {
                    flashes[index].FlashWhite(
                        progress / duration);
                }
                yield return null;
            }

            var endFlashes = enemy.SimpleSpineFlashes;
            for (var index = 0;
                 index < endFlashes.Length;
                 index++)
            {
                endFlashes[index].FlashWhite(false, 0.5f);
            }

            var shots = NumTargetedShots(enemy);
            var angle = enemy.state.LookAngle;
            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target != null)
            {
                angle = Utils.GetAngle(
                    enemy.transform.position,
                    target.transform.position);
                LookAtAngle(enemy, angle);
            }

            enemy.Spine.AnimationState.SetAnimation(
                0,
                enemy.AttackAnimation,
                false);
            enemy.Spine.AnimationState.AddAnimation(
                0,
                enemy.IdleAnimation,
                true,
                1f);

            for (var index = 0;
                 index < shots;
                 index++)
            {
                var currentTarget = enemy.GetClosestTarget(
                    false,
                    true,
                    true,
                    false);
                if (currentTarget == null)
                {
                    break;
                }

                CameraManager.shakeCamera(
                    0.2f,
                    angle,
                    true);
                var targetPosition =
                    currentTarget.transform.position +
                    (Vector3)(
                        UnityEngine.Random.insideUnitCircle *
                        BombDistanceFromTarget(enemy));
                Vector3 clampedPosition;
                if (!BiomeGenerator.PointWithinIsland(
                    targetPosition,
                    out clampedPosition,
                    true))
                {
                    targetPosition =
                        clampedPosition -
                        clampedPosition.normalized;
                }

                var prefab = TargetedArrowPrefab(enemy);
                if (prefab == null)
                {
                    Plugin.Log?.LogWarning(
                        "[3B73.1] EnemyLavaSnailBig targeted " +
                        "projectile prefab is missing.");
                    break;
                }

                var projectileObject = ObjectPool.Spawn(
                    prefab,
                    enemy.transform.parent,
                    BombOrigin(enemy).position,
                    Quaternion.identity,
                    true,
                    true);
                AudioManager.Instance.PlayOneShot(
                    enemy.ProjectileA_ShootSFX,
                    enemy.transform.position);
                var projectile = projectileObject
                    .GetComponent<GrenadeBullet>();
                if (projectile == null)
                {
                    continue;
                }

                projectile.SetOwner(enemy.gameObject);
                var shotAngle = Utils.GetAngle(
                    enemy.transform.position,
                    targetPosition);
                shotAngle += UnityEngine.Random.Range(
                    -10,
                    10);
                var distanceRange =
                    TargetedShotsDistanceRange(enemy);
                projectile.Play(
                    TargetedProjectileStartHeight(enemy),
                    shotAngle,
                    UnityEngine.Random.Range(
                        distanceRange.x,
                        distanceRange.y),
                    UnityEngine.Random.Range(
                        GravSpeed(enemy) - 2f,
                        GravSpeed(enemy) + 2f),
                    enemy.health.team,
                    false,
                    enemy.ProjectileLandSFX,
                    null);
            }

            var cooldown = 0f;
            while ((cooldown +=
                    Time.deltaTime *
                    enemy.Spine.timeScale) <
                   enemy.AttackCooldown)
            {
                yield return null;
            }
        }

        private static void SpawnMortarLandingLava(
            GrenadeBullet projectile)
        {
            var ownerObject = projectile.GetOwner();
            if (ownerObject == null)
            {
                return;
            }

            var owner = ownerObject
                .GetComponent<EnemyLavaSnailBig>();
            if (owner == null ||
                owner.health == null ||
                owner.health.HP <= 0f)
            {
                return;
            }

            var trail = owner.GetComponentInChildren<
                LavaTrail>(true);
            if (trail == null)
            {
                return;
            }

            var prefab = TrailLavaPrefab(trail);
            if (prefab == null)
            {
                Plugin.Log?.LogWarning(
                    "[3B73.1] EnemyLavaSnailBig trail " +
                    "lava prefab is missing.");
                return;
            }

            var position = projectile.t != null
                ? projectile.t.position
                : projectile.transform.position;
            position.z = 0f;
            TrapLava.CreateLava(
                prefab,
                position,
                projectile.transform.parent,
                owner.health);
            Trace(
                "mortarLava: " +
                $"ownerId={owner.GetInstanceID()} " +
                $"projectileId={projectile.GetInstanceID()} " +
                $"position={position}.");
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
                        "3b73.1-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaSnailBig),
            "TargetShootAttackRoutine")]
        private static class TargetedShootRoutinePatch
        {
            private static bool Prefix(
                EnemyLavaSnailBig __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || __instance == null)
                {
                    return true;
                }

                __result =
                    EnhancedTargetShootRoutine(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(GrenadeBullet),
            "DoCollision")]
        private static class GrenadeBulletLandingPatch
        {
            private static void Postfix(
                GrenadeBullet __instance)
            {
                if (IsEnabled && __instance != null)
                {
                    SpawnMortarLandingLava(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(GrenadeBullet),
            "OnEnable")]
        private static class GrenadeBulletOwnerResetPatch
        {
            private static void Prefix(
                GrenadeBullet __instance)
            {
                if (__instance != null)
                {
                    __instance.SetOwner(null);
                }
            }
        }
    }
}
