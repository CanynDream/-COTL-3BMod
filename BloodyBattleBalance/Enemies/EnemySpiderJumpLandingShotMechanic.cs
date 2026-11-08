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
    internal static class EnemySpiderJumpLandingShotMechanic
    {
        private const string TargetName =
            "Enemy Jump Spider Medium";
        private const string ProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        private const float ProjectileSpeed = 4f;
        private const float ProjectileSpawnRadius = 0.4f;

        private sealed class AttackState
        {
            internal bool Started;
            internal bool ShotFired;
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

        private static readonly HashSet<Projectile>
            ActiveProjectiles =
                new HashSet<Projectile>();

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
                "[3B43.2] Jump Spider Medium landing shot armed: " +
                $"target={TargetName}, speed={ProjectileSpeed:F1}, " +
                "aim=player-current-position.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (enabled)
            {
                LoadProjectilePrefab();
                return;
            }

            ClearRuntimeObjects("difficulty disabled");
        }

        internal static void Shutdown()
        {
            initialized = false;
            ClearRuntimeObjects("plugin shutdown");
            projectilePrefab = null;
            if (projectilePrefabHandle.IsValid())
            {
                Addressables.Release(projectilePrefabHandle);
            }
            projectilePrefabHandle =
                default(AsyncOperationHandle<GameObject>);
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
            state.ShotFired = false;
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

            var damageActive = IsDamageWindowActive(enemy);
            if (damageActive &&
                !state.LastDamageActive &&
                !state.ShotFired)
            {
                state.ShotFired = FireAtCurrentPlayer(enemy);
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
                state.ShotFired = false;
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

        private static bool FireAtCurrentPlayer(
            EnemySpiderJump enemy)
        {
            if (projectilePrefab == null)
            {
                LoadProjectilePrefab();
                Debug.LogWarning(
                    "[3B43.2] Projectile prefab was not ready at " +
                    "the 102 landing damage frame.");
                return false;
            }

            var target = enemy.TargetEnemy;
            if (target == null)
            {
                return false;
            }

            var center = enemy.transform.position;
            var targetPosition = target.transform.position;
            var angle = Vector2.Distance(
                    center,
                    targetPosition) > 0.001f
                ? Utils.GetAngle(center, targetPosition)
                : enemy.state.facingAngle;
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
                return false;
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
            projectile.SetTarget(target);
            ConfigureProjectileVisuals(projectile);
            ActiveProjectiles.Add(projectile);

            Debug.Log(
                "[3B43.2] Landing shot fired: " +
                $"enemy={enemy.name}, " +
                $"from=({center.x:F2},{center.y:F2}), " +
                $"target=({targetPosition.x:F2},{targetPosition.y:F2}), " +
                $"angle={angle:F2}, speed={ProjectileSpeed:F1}.");
            return true;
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
                    state.ShotFired = false;
                    state.LastDamageActive = false;
                }
            }
            ActiveAttacks.Clear();

            Debug.Log(
                "[3B43.2] Runtime objects cleared: " +
                $"reason={reason}, projectiles={projectiles.Length}, " +
                $"attacks={attacks.Length}.");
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
            projectilePrefabHandle.Completed +=
                OnProjectileLoaded;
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

            if (handle.Status !=
                    AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                Debug.LogError(
                    "[3B43.2] Could not load projectile prefab: " +
                    ProjectileAddress);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                projectilePrefabHandle =
                    default(AsyncOperationHandle<GameObject>);
                return;
            }

            projectilePrefab = handle.Result;
            Debug.Log(
                "[3B43.2] Projectile prefab loaded: " +
                ProjectileAddress);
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
