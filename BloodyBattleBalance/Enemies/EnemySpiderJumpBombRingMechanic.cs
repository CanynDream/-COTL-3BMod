using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderJumpBombRingMechanic
    {
        private const string TargetName =
            "Enemy Jump Spider Big";
        private const string BombAddress =
            "Assets/Prefabs/Enemies/Weapons/Bomb.prefab";
        private const string ProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        private const int ProjectileCount = 12;
        private const float ProjectileSpeed = 4f;
        private const float ProjectileSpawnRadius = 0.4f;

        private sealed class AttackState
        {
            internal bool Started;
            internal bool BombDropped;
            internal bool RingFired;
            internal bool LastInvincible;
            internal bool LastDamageActive;
        }

        private static readonly ConditionalWeakTable<
            EnemySpiderJump,
            AttackState> States =
                new ConditionalWeakTable<
                    EnemySpiderJump,
                    AttackState>();

        private static readonly HashSet<EnemySpiderJump>
            ActiveAttacks =
                new HashSet<EnemySpiderJump>();

        private static readonly HashSet<Bomb> ActiveBombs =
            new HashSet<Bomb>();

        private static readonly HashSet<Projectile>
            ActiveProjectiles =
                new HashSet<Projectile>();

        private static AsyncOperationHandle<GameObject>
            bombPrefabHandle;

        private static AsyncOperationHandle<GameObject>
            projectilePrefabHandle;

        private static GameObject bombPrefab;
        private static GameObject projectilePrefab;
        private static bool initialized;

        private static readonly AccessTools.FieldRef<
            Bomb,
            Health> BombHealth =
                AccessTools.FieldRefAccess<Bomb, Health>(
                    "health");

        private static readonly AccessTools.FieldRef<
            Bomb,
            float> BombDamageMultiplier =
                AccessTools.FieldRefAccess<Bomb, float>(
                    "damageMultiplier");

        private static readonly AccessTools.FieldRef<
            Bomb,
            float> BombSpeed =
                AccessTools.FieldRefAccess<Bomb, float>(
                    "speed");

        private static readonly AccessTools.FieldRef<
            Bomb,
            float> BombVelocityX =
                AccessTools.FieldRefAccess<Bomb, float>(
                    "vx");

        private static readonly AccessTools.FieldRef<
            Bomb,
            float> BombVelocityY =
                AccessTools.FieldRefAccess<Bomb, float>(
                    "vy");

        private static readonly AccessTools.FieldRef<
            Bomb,
            Rigidbody2D> BombRigidbody =
                AccessTools.FieldRefAccess<Bomb, Rigidbody2D>(
                    "rigidbody");

        private static readonly AccessTools.FieldRef<
            Bomb,
            float> BombExplodeDelay =
                AccessTools.FieldRefAccess<Bomb, float>(
                    "explodeDelay");

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            LoadPrefabs();
            Debug.Log(
                "[3B43.1] Jump Spider Big bomb/ring armed: " +
                $"target={TargetName}, " +
                $"ring={ProjectileCount}x{360f / ProjectileCount:F1}deg, " +
                $"speed={ProjectileSpeed:F1}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                LoadPrefabs();
                return;
            }

            ClearRuntimeObjects("difficulty disabled");
        }

        internal static void Shutdown()
        {
            initialized = false;
            ClearRuntimeObjects("plugin shutdown");
            ReleasePrefab(
                ref bombPrefabHandle,
                ref bombPrefab);
            ReleasePrefab(
                ref projectilePrefabHandle,
                ref projectilePrefab);
        }

        internal static void BeginAttack(
            EnemySpiderJump enemy)
        {
            if (!ShouldApply(enemy))
            {
                return;
            }

            var state = States.GetOrCreateValue(enemy);
            state.Started = true;
            state.BombDropped = false;
            state.RingFired = false;
            state.LastInvincible = enemy.health.invincible;
            state.LastDamageActive =
                IsDamageWindowActive(enemy);
            ActiveAttacks.Add(enemy);
        }

        internal static void Observe(
            EnemySpiderJump enemy)
        {
            if (!ShouldApply(enemy) ||
                !States.TryGetValue(enemy, out var state) ||
                !state.Started)
            {
                return;
            }

            var invincible = enemy.health.invincible;
            if (invincible &&
                !state.LastInvincible &&
                !state.BombDropped)
            {
                state.BombDropped = SpawnBomb(enemy);
            }
            state.LastInvincible = invincible;

            var damageActive = IsDamageWindowActive(enemy);
            if (damageActive &&
                !state.LastDamageActive &&
                !state.RingFired)
            {
                state.RingFired = FireRing(enemy);
            }
            state.LastDamageActive = damageActive;
        }

        internal static void EndAttack(
            EnemySpiderJump enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            if (States.TryGetValue(enemy, out var state))
            {
                state.Started = false;
                state.BombDropped = false;
                state.RingFired = false;
                state.LastInvincible = false;
                state.LastDamageActive = false;
            }
            ActiveAttacks.Remove(enemy);
        }

        private static bool ShouldApply(
            EnemySpiderJump enemy)
        {
            return IsEnabled &&
                GameManager.RoomActive &&
                enemy != null &&
                enemy.health != null &&
                enemy.health.CurrentHP > 0f &&
                IsTarget(enemy) &&
                enemy.TargetEnemy != null &&
                enemy.TargetEnemy.team == Health.Team.PlayerTeam;
        }

        private static bool IsTarget(
            EnemySpiderJump enemy)
        {
            return enemy != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static bool IsDamageWindowActive(
            EnemySpiderJump enemy)
        {
            return enemy.damageColliderEvents != null &&
                enemy.damageColliderEvents.gameObject.activeSelf;
        }

        private static bool SpawnBomb(
            EnemySpiderJump enemy)
        {
            if (bombPrefab == null)
            {
                LoadPrefabs();
                Debug.LogWarning(
                    "[3B43.1] Bomb prefab was not ready when 101 " +
                    "left the ground.");
                return false;
            }

            var bombObject = ObjectPool.Spawn(
                bombPrefab,
                enemy.transform.parent);
            var bomb = bombObject != null
                ? bombObject.GetComponent<Bomb>()
                : null;
            if (bomb == null)
            {
                if (bombObject != null)
                {
                    UnityEngine.Object.Destroy(bombObject);
                }
                return false;
            }

            var position = enemy.transform.position;
            bomb.transform.position = position;
            BombHealth(bomb) = enemy.health;
            BombDamageMultiplier(bomb) = 1f;
            BombSpeed(bomb) = 0f;
            BombVelocityX(bomb) = 0f;
            BombVelocityY(bomb) = 0f;
            var bombRigidbody = BombRigidbody(bomb);
            if (bombRigidbody != null)
            {
                bombRigidbody.velocity = Vector2.zero;
            }

            ActiveBombs.Add(bomb);
            AudioManager.Instance?.PlayOneShot(
                "event:/explosion/bomb_fuse",
                bomb.gameObject);
            Debug.Log(
                "[3B43.1] Bomb dropped on takeoff: " +
                $"enemy={enemy.name}, " +
                $"position=({position.x:F2},{position.y:F2}), " +
                $"fuse={BombExplodeDelay(bomb):F2}s.");
            return true;
        }

        private static bool FireRing(
            EnemySpiderJump enemy)
        {
            if (projectilePrefab == null)
            {
                LoadPrefabs();
                Debug.LogWarning(
                    "[3B43.1] Projectile prefab was not ready at " +
                    "the 101 landing damage frame.");
                return false;
            }

            var center = enemy.transform.position;
            var fired = 0;
            for (var index = 0;
                 index < ProjectileCount;
                 index++)
            {
                var angle =
                    index * (360f / ProjectileCount);
                var direction = new Vector3(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad),
                    0f);
                var projectileObject = ObjectPool.Spawn(
                    projectilePrefab,
                    enemy.transform.parent);
                var projectile = projectileObject != null
                    ? projectileObject.GetComponent<Projectile>()
                    : null;
                if (projectile == null)
                {
                    if (projectileObject != null)
                    {
                        UnityEngine.Object.Destroy(
                            projectileObject);
                    }
                    continue;
                }

                projectile.transform.position =
                    center +
                    direction * ProjectileSpawnRadius;
                projectile.transform.rotation =
                    Quaternion.identity;
                projectile.Angle = angle;
                projectile.AngleIncrement = 0f;
                projectile.angleNoiseAmplitude = 0f;
                projectile.angleNoiseFrequency = 0f;
                projectile.followDirection = false;
                projectile.turningSpeedMultiplier = 0f;
                projectile.team = enemy.health.team;
                projectile.Speed = ProjectileSpeed;
                projectile.SpeedMultiplier = 1f;
                projectile.homeInOnTarget = false;
                projectile.temporaryHomeInOnTarget = false;
                projectile.Explosive = false;
                projectile.Owner = enemy.health;
                projectile.SetOwner(enemy.gameObject);
                if (enemy.TargetEnemy != null)
                {
                    projectile.SetTarget(enemy.TargetEnemy);
                }
                ConfigureProjectileVisuals(projectile);
                ActiveProjectiles.Add(projectile);
                fired++;
            }

            Debug.Log(
                "[3B43.1] Landing ring fired: " +
                $"enemy={enemy.name}, " +
                $"center=({center.x:F2},{center.y:F2}), " +
                $"count={fired}/{ProjectileCount}, " +
                $"speed={ProjectileSpeed:F1}.");
            return fired > 0;
        }

        private static void ConfigureProjectileVisuals(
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
                projectile.GetComponentsInChildren<Transform>(
                    true))
            {
                if (child != null &&
                    child.name ==
                        "StencilLighting_Volumetric")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private static void ClearRuntimeObjects(
            string reason)
        {
            var bombs = new Bomb[ActiveBombs.Count];
            ActiveBombs.CopyTo(bombs);
            foreach (var bomb in bombs)
            {
                if (bomb != null)
                {
                    UnityEngine.Object.Destroy(
                        bomb.gameObject);
                }
            }
            ActiveBombs.Clear();

            var projectiles =
                new Projectile[ActiveProjectiles.Count];
            ActiveProjectiles.CopyTo(projectiles);
            foreach (var projectile in projectiles)
            {
                if (projectile != null)
                {
                    UnityEngine.Object.Destroy(
                        projectile.gameObject);
                }
            }
            ActiveProjectiles.Clear();

            var attacks =
                new EnemySpiderJump[ActiveAttacks.Count];
            ActiveAttacks.CopyTo(attacks);
            foreach (var enemy in attacks)
            {
                if (enemy != null &&
                    States.TryGetValue(enemy, out var state))
                {
                    state.Started = false;
                    state.BombDropped = false;
                    state.RingFired = false;
                    state.LastInvincible = false;
                    state.LastDamageActive = false;
                }
            }
            ActiveAttacks.Clear();

            Debug.Log(
                "[3B43.1] Runtime objects cleared: " +
                $"reason={reason}, bombs={bombs.Length}, " +
                $"projectiles={projectiles.Length}, " +
                $"attacks={attacks.Length}.");
        }

        private static void LoadPrefabs()
        {
            if (!initialized)
            {
                return;
            }

            LoadPrefab(
                BombAddress,
                ref bombPrefabHandle,
                "[3B43.1] Bomb prefab loaded");
            LoadPrefab(
                ProjectileAddress,
                ref projectilePrefabHandle,
                "[3B43.1] Projectile prefab loaded");
        }

        private static void LoadPrefab(
            string address,
            ref AsyncOperationHandle<GameObject> handle,
            string successLog)
        {
            var alreadyLoaded =
                string.Equals(
                    address,
                    BombAddress,
                    StringComparison.Ordinal)
                    ? bombPrefab != null
                    : projectilePrefab != null;
            if (alreadyLoaded || handle.IsValid())
            {
                return;
            }

            handle =
                Addressables.LoadAssetAsync<GameObject>(address);
            handle.Completed += operation =>
            {
                if (!initialized)
                {
                    if (operation.IsValid())
                    {
                        Addressables.Release(operation);
                    }
                    return;
                }

                if (operation.Status !=
                        AsyncOperationStatus.Succeeded ||
                    operation.Result == null)
                {
                    Debug.LogError(
                        $"[3B43.1] Could not load prefab: {address}.");
                    if (operation.IsValid())
                    {
                        Addressables.Release(operation);
                    }
                    return;
                }

                if (string.Equals(
                        address,
                        BombAddress,
                        StringComparison.Ordinal))
                {
                    bombPrefab = operation.Result;
                }
                else
                {
                    projectilePrefab = operation.Result;
                }
                Debug.Log($"{successLog}: {address}.");
            };
        }

        private static void ReleasePrefab(
            ref AsyncOperationHandle<GameObject> handle,
            ref GameObject prefab)
        {
            prefab = null;
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
            handle = default(AsyncOperationHandle<GameObject>);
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
                    name = name.Substring(closingBracket + 2);
                }
            }
            if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace >= 0)
                {
                    name = name.Substring(firstSpace + 1).TrimStart();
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

        [HarmonyPatch(
            typeof(Bomb),
            "OnDisable")]
        private static class BombDisablePatch
        {
            private static void Postfix(Bomb __instance)
            {
                ActiveBombs.Remove(__instance);
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnDisable")]
        private static class ProjectileDisablePatch
        {
            private static void Postfix(Projectile __instance)
            {
                ActiveProjectiles.Remove(__instance);
            }
        }
    }
}
