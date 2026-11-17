using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyExploderDeathVolleyMechanic
    {
        private const string ProjectileAddress =
            "Assets/Prefabs/Enemies/Weapons/ArrowTurrets.prefab";
        private const float ProjectileDamage = 0.5f;
        private const float TipSpeed = 4f;
        private const float ValleySpeed = 2.4f;

        private sealed class VolleyState
        {
            internal bool VolleyFired;
        }

        private sealed class ExplosionContext
        {
            internal bool PreviousIsHit;
            internal Vector3 DeathPosition;
        }

        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Forest Jellyfish Exploder", true },
                { "Enemy Forest Jellyfish Exploder Baby", true },
                { "Enemy Forest Jellyfish Exploder Big", true }
            };

        private static readonly ConditionalWeakTable<
            EnemyExploder,
            VolleyState> States =
                new ConditionalWeakTable<
                    EnemyExploder,
                    VolleyState>();

        private static readonly List<Projectile> ActiveProjectiles =
            new List<Projectile>(32);

        private static readonly FieldInfo IsHitField =
            AccessTools.Field(
                typeof(EnemyExploder),
                "isHit");

        private static readonly FieldInfo ExplodedField =
            AccessTools.Field(
                typeof(EnemyExploder),
                "exploded");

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
            if (IsHitField == null ||
                ExplodedField == null)
            {
                Debug.LogError(
                    "[3B53.1] EnemyExploder private fields " +
                    "isHit/exploded were not found; death volleys " +
                    "will be skipped.");
            }
            Plugin.DebugLog(
                "[3B53.1] EnemyExploder death volleys armed: " +
                "89=diamond4, 88=fourPointStar8, " +
                $"90=eightPointStar16, damage={ProjectileDamage:F1}, " +
                $"tipSpeed={TipSpeed:F1}, " +
                $"valleySpeed={ValleySpeed:F1}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ClearProjectiles("difficulty disabled");
                return;
            }

            LoadProjectilePrefab();
        }

        internal static void Shutdown()
        {
            initialized = false;
            ClearProjectiles("plugin shutdown");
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
                    ProjectileAddress);
            projectilePrefabHandle.Completed +=
                OnProjectileLoaded;
        }

        private static void OnProjectileLoaded(
            AsyncOperationHandle<GameObject> handle)
        {
            if (!initialized)
            {
                return;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                Debug.LogError(
                    "[3B53.1] Could not load native enemy " +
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
            Plugin.DebugLog(
                "[3B53.1] Native enemy projectile loaded: " +
                $"{ProjectileAddress}.");
        }

        private static VolleyState GetState(
            EnemyExploder enemy)
        {
            return States.GetOrCreateValue(enemy);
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

        private static bool IsTarget(EnemyExploder enemy)
        {
            return enemy != null &&
                enemy.gameObject != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        private static bool HasExploded(
            EnemyExploder enemy)
        {
            return ExplodedField != null &&
                (bool)ExplodedField.GetValue(enemy);
        }

        private static void SpawnPattern(
            EnemyExploder enemy,
            Vector3 deathPosition)
        {
            if (projectilePrefab == null)
            {
                LoadProjectilePrefab();
                Debug.LogWarning(
                    "[3B53.1] Death volley skipped because " +
                    "the native projectile is not loaded.");
                return;
            }

            var name = NormalizeTargetName(
                enemy.gameObject.name);
            if (name ==
                "Enemy Forest Jellyfish Exploder Baby")
            {
                SpawnDiamond(enemy, deathPosition);
                return;
            }
            if (name == "Enemy Forest Jellyfish Exploder")
            {
                SpawnFourPointStar(enemy, deathPosition);
                return;
            }
            if (name == "Enemy Forest Jellyfish Exploder Big")
            {
                SpawnEightPointStar(enemy, deathPosition);
            }
        }

        private static void SpawnDiamond(
            EnemyExploder enemy,
            Vector3 deathPosition)
        {
            for (var index = 0; index < 4; index++)
            {
                SpawnProjectile(
                    enemy,
                    deathPosition,
                    index * 90f,
                    TipSpeed);
            }
            Plugin.DebugLog(
                "[3B53.1] Sequence 89 diamond death volley: " +
                $"enemy={enemy.name}, bullets=4, " +
                $"center={deathPosition}, speed={TipSpeed:F1}.");
        }

        private static void SpawnFourPointStar(
            EnemyExploder enemy,
            Vector3 deathPosition)
        {
            for (var index = 0; index < 4; index++)
            {
                var angle = index * 90f;
                SpawnProjectile(
                    enemy,
                    deathPosition,
                    angle,
                    TipSpeed);
                SpawnProjectile(
                    enemy,
                    deathPosition,
                    angle + 45f,
                    ValleySpeed);
            }
            Plugin.DebugLog(
                "[3B53.1] Sequence 88 four-point star " +
                $"death volley: enemy={enemy.name}, bullets=8, " +
                $"center={deathPosition}, " +
                $"tipSpeed={TipSpeed:F1}, " +
                $"valleySpeed={ValleySpeed:F1}.");
        }

        private static void SpawnEightPointStar(
            EnemyExploder enemy,
            Vector3 deathPosition)
        {
            for (var index = 0; index < 8; index++)
            {
                var angle = index * 45f;
                SpawnProjectile(
                    enemy,
                    deathPosition,
                    angle,
                    TipSpeed);
                SpawnProjectile(
                    enemy,
                    deathPosition,
                    angle + 22.5f,
                    ValleySpeed);
            }
            Plugin.DebugLog(
                "[3B53.1] Sequence 90 eight-point star " +
                $"death volley: enemy={enemy.name}, bullets=16, " +
                $"center={deathPosition}, " +
                $"tipSpeed={TipSpeed:F1}, " +
                $"valleySpeed={ValleySpeed:F1}.");
        }

        private static void SpawnProjectile(
            EnemyExploder enemy,
            Vector3 deathPosition,
            float angle,
            float speed)
        {
            var projectileObject = ObjectPool.Spawn(
                projectilePrefab,
                enemy.transform.parent);
            if (projectileObject == null)
            {
                Debug.LogError(
                    "[3B53.1] ObjectPool returned null for " +
                    "an enemy death-volley projectile.");
                return;
            }

            var projectile =
                projectileObject.GetComponent<Projectile>();
            if (projectile == null)
            {
                projectileObject.Recycle();
                Debug.LogError(
                    "[3B53.1] ArrowTurrets has no Projectile " +
                    "component.");
                return;
            }

            ActiveProjectiles.RemoveAll(
                item => item == null);
            projectile.transform.position =
                deathPosition;
            projectile.Angle = angle;
            projectile.team = enemy.health.team;
            projectile.Speed = speed;
            projectile.Damage = ProjectileDamage;
            projectile.Owner = enemy.health;
            projectile.homeInOnTarget = false;
            projectile.temporaryHomeInOnTarget = false;
            projectile.Explosive = false;
            projectile.SetOwner(enemy.gameObject);

            if (enemy.health.team !=
                    Health.Team.PlayerTeam &&
                DataManager.Instance != null)
            {
                projectile.Speed *=
                    DataManager.Instance
                        .ProjectileMoveSpeedMultiplier;
            }

            if (!ActiveProjectiles.Contains(projectile))
            {
                ActiveProjectiles.Add(projectile);
            }
        }

        private static void ClearProjectiles(
            string reason)
        {
            for (var index = ActiveProjectiles.Count - 1;
                 index >= 0;
                 index--)
            {
                var projectile = ActiveProjectiles[index];
                if (projectile != null &&
                    projectile.gameObject != null &&
                    projectile.gameObject.activeSelf)
                {
                    projectile.gameObject.Recycle();
                }
            }
            ActiveProjectiles.Clear();
            Plugin.DebugLog(
                "[3B53.1] Death-volley projectiles cleared: " +
                $"reason={reason}.");
        }

        [HarmonyPatch(typeof(EnemyExploder), "Explode")]
        private static class ExplosionPatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyExploder __instance,
                out ExplosionContext __state)
            {
                __state = new ExplosionContext
                {
                    PreviousIsHit = IsHitField != null &&
                        (bool)IsHitField.GetValue(__instance),
                    DeathPosition = __instance.transform.position
                };
                if (!IsEnabled ||
                    !IsTarget(__instance) ||
                    IsHitField == null ||
                    ExplodedField == null ||
                    HasExploded(__instance))
                {
                    return;
                }

                IsHitField.SetValue(__instance, false);
            }

            [HarmonyPostfix]
            private static void Postfix(
                EnemyExploder __instance,
                ExplosionContext __state)
            {
                if (!IsEnabled ||
                    !IsTarget(__instance))
                {
                    if (__state != null &&
                        IsHitField != null)
                    {
                        IsHitField.SetValue(
                            __instance,
                            __state.PreviousIsHit);
                    }
                    return;
                }

                if (!HasExploded(__instance))
                {
                    if (IsHitField != null)
                    {
                        IsHitField.SetValue(
                            __instance,
                            __state.PreviousIsHit);
                    }
                    return;
                }

                var state = GetState(__instance);
                if (state.VolleyFired)
                {
                    return;
                }

                state.VolleyFired = true;
                SpawnPattern(
                    __instance,
                    __state.DeathPosition);
            }
        }

        [HarmonyPatch(
            typeof(EnemyExploder),
            nameof(EnemyExploder.OnEnable))]
        private static class ResetOnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyExploder __instance)
            {
                if (IsTarget(__instance))
                {
                    GetState(__instance).VolleyFired = false;
                }
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnDisable")]
        private static class ProjectileDisablePatch
        {
            private static void Postfix(Projectile __instance)
            {
                if (__instance != null)
                {
                    ActiveProjectiles.Remove(__instance);
                }
            }
        }
    }
}
