using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyLavaSnailPersistentTrailMechanic
    {
        private static readonly AccessTools.FieldRef<
            TrapLava,
            float> TrapLifetime =
                AccessTools.FieldRefAccess<TrapLava, float>(
                    "lifetime");

        private static readonly AccessTools.FieldRef<
            TrapLava,
            bool> TrapIsDespawning =
                AccessTools.FieldRefAccess<TrapLava, bool>(
                    "isDespawning");

        private static readonly List<
            EnemyLavaSnailLavaTrapMarker> ActiveTraps =
                new List<EnemyLavaSnailLavaTrapMarker>(128);

        private static bool shuttingDown;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            Plugin.DebugLog(
                "[3B73.1] Lava Snail fire persistence armed: " +
                "target EnemyLavaSnail and EnemyLavaSnailBig " +
                "owned TrapLava.");
            Trace(
                "initialize: " +
                $"activeMode={IsEnabled}, " +
                $"tracked={ActiveTraps.Count}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ClearAll("blood battle disabled");
            }
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            ClearAll("plugin shutdown");
            ActiveTraps.Clear();
        }

        internal static void Register(
            TrapLava trap,
            Health ownerHealth,
            Transform ownerRoot)
        {
            if (shuttingDown ||
                !IsEnabled ||
                trap == null ||
                !IsPersistentOwner(ownerHealth) ||
                ownerRoot == null)
            {
                return;
            }

            var marker = trap.GetComponent<
                EnemyLavaSnailLavaTrapMarker>();
            if (marker == null)
            {
                marker = trap.gameObject.AddComponent<
                    EnemyLavaSnailLavaTrapMarker>();
            }

            marker.Configure(trap, ownerHealth);
            if (!ActiveTraps.Contains(marker))
            {
                ActiveTraps.Add(marker);
            }

            Trace(
                "register: " +
                $"ownerId={ownerHealth.GetInstanceID()} " +
                $"trapId={trap.GetInstanceID()} " +
                $"originalLifetime={marker.OriginalLifetime:F3}s " +
                $"tracked={ActiveTraps.Count}.");
        }

        internal static void Unregister(
            EnemyLavaSnailLavaTrapMarker marker)
        {
            if (marker != null)
            {
                ActiveTraps.Remove(marker);
            }
        }

        internal static void ClearForOwner(
            EnemyLavaSnail owner,
            string reason)
        {
            if (owner == null)
            {
                return;
            }

            ClearForHealth(
                owner.health,
                owner.transform,
                reason);
        }

        internal static void ClearForOwner(
            EnemyLavaSnailBig owner,
            string reason)
        {
            if (owner == null)
            {
                return;
            }

            ClearForHealth(
                owner.health,
                owner.transform,
                reason);
        }

        private static void ClearForHealth(
            Health ownerHealth,
            Transform ownerRoot,
            string reason)
        {
            if (ownerHealth == null || ownerRoot == null)
            {
                return;
            }

            var markers = new List<
                EnemyLavaSnailLavaTrapMarker>(ActiveTraps);
            var cleared = 0;
            for (var index = 0;
                 index < markers.Count;
                 index++)
            {
                var marker = markers[index];
                if (marker == null ||
                    marker.OwnerHealth != ownerHealth)
                {
                    continue;
                }

                if (marker.RequestOwnerEndClear())
                {
                    cleared++;
                }
            }

            var trails = ownerRoot.GetComponentsInChildren<
                LavaTrail>(true);
            for (var index = 0;
                 index < trails.Length;
                 index++)
            {
                if (trails[index] != null)
                {
                    trails[index].enabled = false;
                }
            }

            Trace(
                "ownerClear: " +
                $"reason={reason} " +
                $"ownerId={ownerHealth.GetInstanceID()} " +
                $"requested={cleared} " +
                $"disabledTrailGenerators={trails.Length}.");
        }

        private static void ClearAll(string reason)
        {
            var markers = new List<
                EnemyLavaSnailLavaTrapMarker>(ActiveTraps);
            var requested = 0;
            for (var index = 0;
                 index < markers.Count;
                 index++)
            {
                var marker = markers[index];
                if (marker != null &&
                    marker.RequestCleanup())
                {
                    requested++;
                }
            }

            Trace(
                "clearAll: " +
                $"reason={reason} requested={requested}.");
        }

        internal static float GetTrapLifetime(TrapLava trap)
        {
            return trap != null ? TrapLifetime(trap) : -1f;
        }

        internal static void SetTrapLifetime(
            TrapLava trap,
            float lifetime)
        {
            if (trap != null)
            {
                TrapLifetime(trap) = lifetime;
            }
        }

        internal static bool IsTrapDespawning(TrapLava trap)
        {
            return trap != null && TrapIsDespawning(trap);
        }

        internal static bool IsPersistentOwner(Health health)
        {
            return health != null &&
                (health.GetComponent<EnemyLavaSnail>() != null ||
                 health.GetComponent<EnemyLavaSnailBig>() != null);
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
                        "3b73.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(AreaBurnTick),
            nameof(AreaBurnTick.SetOwner))]
        private static class AreaBurnTickSetOwnerPatch
        {
            private static void Postfix(
                AreaBurnTick __instance,
                Health health)
            {
                if (!IsEnabled ||
                    __instance == null ||
                    health == null)
                {
                    return;
                }

                var trap = __instance.GetComponent<TrapLava>();
                if (trap == null ||
                    !IsPersistentOwner(health))
                {
                    return;
                }

                Register(trap, health, health.transform);
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaSnail),
            nameof(EnemyLavaSnail.OnDie))]
        private static class EnemyLavaSnailOnDiePatch
        {
            private static void Postfix(
                EnemyLavaSnail __instance)
            {
                if (IsEnabled && __instance != null)
                {
                    ClearForOwner(__instance, "death");
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaSnail),
            nameof(EnemyLavaSnail.StartMerge))]
        private static class EnemyLavaSnailStartMergePatch
        {
            private static void Prefix(
                EnemyLavaSnail __instance)
            {
                if (IsEnabled && __instance != null)
                {
                    ClearForOwner(__instance, "merge");
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyLavaSnailBig),
            nameof(EnemyLavaSnailBig.OnDie))]
        private static class EnemyLavaSnailBigOnDiePatch
        {
            private static void Postfix(
                EnemyLavaSnailBig __instance)
            {
                if (IsEnabled && __instance != null)
                {
                    ClearForOwner(__instance, "death");
                }
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyLavaSnailLavaTrapMarker :
        MonoBehaviour
    {
        private TrapLava trap;
        private Health ownerHealth;
        private float originalLifetime;
        private bool cleanupRequested;
        private bool configured;

        internal Health OwnerHealth
        {
            get { return ownerHealth; }
        }

        internal float OriginalLifetime
        {
            get { return originalLifetime; }
        }

        internal void Configure(
            TrapLava target,
            Health ownerHealthInstance)
        {
            trap = target;
            ownerHealth = ownerHealthInstance;
            if (!configured)
            {
                originalLifetime =
                    EnemyLavaSnailPersistentTrailMechanic
                        .GetTrapLifetime(target);
                configured = true;
            }
            EnemyLavaSnailPersistentTrailMechanic
                .SetTrapLifetime(target, -1f);
            cleanupRequested = false;
        }

        internal bool RequestOwnerEndClear()
        {
            return RequestCleanup();
        }

        internal bool RequestCleanup()
        {
            if (cleanupRequested ||
                trap == null ||
                !trap.gameObject.activeInHierarchy ||
                EnemyLavaSnailPersistentTrailMechanic
                    .IsTrapDespawning(trap))
            {
                return false;
            }

            cleanupRequested = true;
            var colliderEvents = trap
                .GetComponentsInChildren<ColliderEvents>(true);
            for (var index = 0;
                 index < colliderEvents.Length;
                 index++)
            {
                colliderEvents[index].enabled = false;
            }
            trap.DespawnLava();
            EnemyLavaSnailPersistentTrailMechanic.Trace(
                "despawn: " +
                "ownerId=" +
                $"{(ownerHealth != null ? ownerHealth.GetInstanceID() : 0)} " +
                $"trapId={trap.GetInstanceID()} " +
                $"disabledDamageTriggers={colliderEvents.Length}.");
            return true;
        }

        private void OnDisable()
        {
            if (trap != null)
            {
                EnemyLavaSnailPersistentTrailMechanic
                    .SetTrapLifetime(
                        trap,
                        originalLifetime);
                var colliderEvents = trap
                    .GetComponentsInChildren<ColliderEvents>(true);
                for (var index = 0;
                     index < colliderEvents.Length;
                     index++)
                {
                    colliderEvents[index].enabled = true;
                }
            }
            EnemyLavaSnailPersistentTrailMechanic
                .Unregister(this);
            configured = false;
        }
    }
}
