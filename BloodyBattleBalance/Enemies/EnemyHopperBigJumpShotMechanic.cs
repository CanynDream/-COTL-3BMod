using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHopperBigJumpShotMechanic
    {
        private const string TargetName = "Enemy Forest Hopper Big";
        private const string StandardProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        private const float StandardProjectileSpeed = 4f;

        private static readonly AccessTools.FieldRef<EnemyHopper, GameObject>
            TargetObject =
                AccessTools.FieldRefAccess<EnemyHopper, GameObject>(
                    "targetObject");

        private static readonly AccessTools.FieldRef<EnemyHopper, bool>
            IsFleeing =
                AccessTools.FieldRefAccess<EnemyHopper, bool>(
                    "isFleeing");

        private static readonly System.Reflection.MethodInfo
            TargetIsVisibleMethod =
                AccessTools.Method(
                    typeof(EnemyHopper),
                    "TargetIsVisible");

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
                "[3B41.2] Big Hopper jump shot armed: " +
                "one straight projectile toward the pursued " +
                "player's current position.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                return;
            }

            LoadProjectilePrefab();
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
                    StandardProjectileAddress);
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
                    "[3B41.2] Could not load standard enemy " +
                    $"projectile: {StandardProjectileAddress}.");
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
                "[3B41.2] Big Hopper standard projectile loaded: " +
                $"{StandardProjectileAddress}.");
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

        private static bool IsTarget(EnemyHopper enemy)
        {
            return enemy != null &&
                NormalizeTargetName(enemy.gameObject.name) == TargetName;
        }

        private static bool TryGetPursuedPlayer(
            EnemyHopper enemy,
            out Health target)
        {
            target = null;
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy.health == null ||
                enemy.health.HP <= 0f ||
                !enemy.isActiveAndEnabled ||
                IsFleeing(enemy))
            {
                return false;
            }

            var targetObject = TargetObject(enemy);
            if (targetObject == null)
            {
                return false;
            }

            var player =
                targetObject.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player =
                    PlayerFarming.GetPlayerFarmingComponent(
                        targetObject);
            }
            if (player == null || player.health == null)
            {
                return false;
            }

            if (!enemy.alwaysTargetPlayer)
            {
                if (TargetIsVisibleMethod == null)
                {
                    Debug.LogError(
                        "[3B41.2] EnemyHopper.TargetIsVisible " +
                        "was not found; jump shot skipped.");
                    return false;
                }

                try
                {
                    if (!(bool)TargetIsVisibleMethod.Invoke(
                            enemy,
                            null))
                    {
                        return false;
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogError(
                        "[3B41.2] Could not evaluate Hopper " +
                        $"sight before jump shot: {exception}");
                    return false;
                }
            }

            target = player.health;
            return true;
        }

        private static void Shoot(EnemyHopper enemy, Health target)
        {
            if (projectilePrefab == null)
            {
                LoadProjectilePrefab();
                Debug.Log(
                    "[3B41.2] Big Hopper jump shot skipped: " +
                    "standard projectile is not loaded yet.");
                return;
            }

            var projectileObject = ObjectPool.Spawn(
                projectilePrefab,
                enemy.transform.parent);
            if (projectileObject == null)
            {
                Debug.LogError(
                    "[3B41.2] Big Hopper could not spawn the " +
                    "standard projectile.");
                return;
            }

            var projectile =
                projectileObject.GetComponent<Projectile>();
            if (projectile == null)
            {
                UnityEngine.Object.Destroy(projectileObject);
                Debug.LogError(
                    "[3B41.2] Standard projectile prefab has no " +
                    "Projectile component.");
                return;
            }

            var angle = Utils.GetAngle(
                enemy.transform.position,
                target.transform.position);
            projectile.transform.position = enemy.transform.position;
            projectile.Angle = angle;
            projectile.team = enemy.health.team;
            projectile.Speed = StandardProjectileSpeed;
            projectile.homeInOnTarget = false;
            projectile.temporaryHomeInOnTarget = false;
            projectile.Explosive = false;
            projectile.Owner = enemy.health;
            projectile.SetOwner(enemy.gameObject);
            projectile.SetTarget(target);

            if (projectile.Owner.team != Health.Team.PlayerTeam &&
                DataManager.Instance != null)
            {
                projectile.Speed *=
                    DataManager.Instance.ProjectileMoveSpeedMultiplier;
            }

            Debug.Log(
                "[3B41.2] Big Hopper pursuit jump shot: " +
                $"enemy={enemy.name}, " +
                $"time={Time.time:F3}, " +
                $"target={target.name}, " +
                $"playerPosition={target.transform.position}, " +
                $"angle={angle:F2}, " +
                $"speed={projectile.Speed:F2}, " +
                $"lifetime={projectile.LifeTime:F2}, " +
                "homing=false.");
        }

        [HarmonyPatch(typeof(EnemyHopper), "OnStateChange")]
        private static class StateChangePatch
        {
            private static void Postfix(
                EnemyHopper __instance,
                StateMachine.State newState,
                StateMachine.State prevState)
            {
                if (newState != StateMachine.State.Moving ||
                    prevState != StateMachine.State.Idle)
                {
                    return;
                }

                if (TryGetPursuedPlayer(
                        __instance,
                        out var target))
                {
                    Shoot(__instance, target);
                }
            }
        }
    }
}
