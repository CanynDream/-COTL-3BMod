using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodyBattleBalance
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "local.cultofthelamb.bloodybattlebalance";
        public const string PluginName = "Bloody Battle Balance (3BMod)";
        public const string PluginVersion = "0.2.0";

        internal static ManualLogSource Log;
        private static Harmony runtimeHarmony;
        private static bool isInitialized;

        private void Awake()
        {
            Log = Logger;
            Debug.Log($"3BMod plugin Awake ({PluginVersion}).");

            try
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                EnsureRuntimeInitialized();
                TestRoom.TestRoomController.Initialize();

                Logger.LogInfo(
                    $"{PluginName} {PluginVersion} loaded for Unity {Application.unityVersion}.");
            }
            catch (Exception exception)
            {
                Logger.LogError($"Could not initialize {PluginName}: {exception}");
                Debug.LogException(exception);
            }
        }

        internal static void EnsureRuntimeInitialized()
        {
            if (isInitialized)
            {
                return;
            }

            isInitialized = true;
            runtimeHarmony = new Harmony(PluginGuid);

            try
            {
                runtimeHarmony.PatchAll(typeof(Plugin).Assembly);
                TestRoom.TestRoomBlunderAmmoPatch.Apply(runtimeHarmony);
                TestRoom.TestRoomThrownAxePatch.Apply(runtimeHarmony);
                TestRoom.TestRoomThrownDaggerPatch.Apply(runtimeHarmony);
                GameModes.BloodyBattleDifficulty.Initialize();
                Enemies.EnemyArcherCooldownDodge.Initialize();
                Enemies.EnemyArcherRoomCoordinator.Initialize();
                Enemies.EnemyBatChargeDistanceMechanic.Initialize();
                Enemies.EnemyForestMedicSpiritLinkMechanic.Initialize();
                Enemies.EnemyForestSummonerVolleyMechanic.Initialize();
                Enemies.EnemyHopperBigJumpShotMechanic.Initialize();
                Enemies.EnemyHopperBigTargetPursuitMechanic.Initialize();
                Enemies.EnemyHopperBurpVolleyMechanic.Initialize();
                Enemies.EnemyHopperJumpMechanic.Initialize();
                Enemies.EnemyHopperMortarMechanic.Initialize();
                Enemies.EnemyJellyChargerExplosionRadiusMechanic.Initialize();
                Enemies.EnemyJellyChargerExplodingSpeedMechanic.Initialize();
                Enemies.EnemyJellyChargerHitResponseMechanic.Initialize();
                Enemies.EnemyJellyChargerHomingMechanic.Initialize();
                Enemies.EnemyJellyChargerWarmupProtectionMechanic.Initialize();
                Enemies.EnemyScuttleSwiperDashMechanic.Initialize();
                Enemies.EnemySimpleGuardianCombatMechanic.Initialize();
                Enemies.EnemySpiderBigDashBulletMechanic.Initialize();
                Enemies.EnemySpiderDashMechanic.Initialize();
                Enemies.EnemySpiderEggDeathChainMechanic.Initialize();
                Enemies.EnemySpiderJumpBombRingMechanic.Initialize();
                Enemies.EnemySpiderJumpLandingShotMechanic.Initialize();
                Enemies.EnemySpiderJumpTimingMechanic.Initialize();
                Enemies.EnemySpiderPoisonMortarMechanic.Initialize();
                Enemies.EnemySpiderShooterDistanceMechanic.Initialize();
                Enemies.EnemySpiderShooterSafeParentMechanic.Initialize();
                Enemies.EnemySwordsmanRoomCoordinator.Initialize();
                Enemies.EnemyWormTurretSpikeCircleMechanic.Initialize();
                Weapons.BlunderbussHeavyChargeMechanic
                    .LogCurveCheckpoints();
                Weapons.HammerHeavy360DamageMechanic.Initialize();
            }
            catch (Exception exception)
            {
                runtimeHarmony?.UnpatchSelf();
                runtimeHarmony = null;
                isInitialized = false;
                Log?.LogError($"Could not install runtime patches: {exception}");
                Debug.LogException(exception);
                return;
            }

            var patchedMethods = runtimeHarmony.GetPatchedMethods().ToArray();
            Log?.LogInfo($"Harmony patched {patchedMethods.Length} methods.");
            Debug.Log(
                "3BMod Harmony methods: " +
                string.Join(
                    ", ",
                    patchedMethods.Select(
                        method => $"{method.DeclaringType?.Name}.{method.Name}")));

            var harmonyReady = HarmonySmokeTest.Run();
            if (!harmonyReady)
            {
                Log?.LogError("Harmony preflight failed; detours may not work.");
                Debug.LogError("3BMod Harmony preflight failed; detours may not work.");
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameModes.BloodyBattleDifficulty.RefreshState(
                $"scene loaded: {scene.name}");
            if (scene.name == "Main Menu")
            {
                TestRoom.TestRoomController.Initialize();
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Weapons.HammerHeavy360DamageMechanic.SetDifficultyEnabled(false);
            Enemies.EnemySwordsmanRoomCoordinator.Shutdown();
            Enemies.EnemySpiderShooterDistanceMechanic.Shutdown();
            Enemies.EnemySpiderJumpLandingShotMechanic.Shutdown();
            Enemies.EnemySpiderJumpBombRingMechanic.Shutdown();
            Enemies.EnemySpiderJumpTimingMechanic.Shutdown();
            Enemies.EnemySpiderPoisonMortarMechanic.Shutdown();
            Enemies.EnemySpiderEggDeathChainMechanic.Shutdown();
            Enemies.EnemySpiderDashMechanic.Shutdown();
            Enemies.EnemySpiderBigDashBulletMechanic.Shutdown();
            Enemies.EnemyWormTurretSpikeCircleMechanic.Shutdown();
            Enemies.EnemySimpleGuardianCombatMechanic.Shutdown();
            Enemies.EnemyForestMedicSpiritLinkMechanic.Shutdown();
            Enemies.EnemyForestSummonerVolleyMechanic.Shutdown();
            Enemies.EnemyHopperBigJumpShotMechanic.Shutdown();
            Enemies.EnemyHopperBigTargetPursuitMechanic.Shutdown();
            Enemies.EnemyHopperBurpVolleyMechanic.Shutdown();
            Enemies.EnemyHopperJumpMechanic.Shutdown();
            Enemies.EnemyHopperMortarMechanic.Shutdown();
            Enemies.EnemyJellyChargerExplosionRadiusMechanic.Shutdown();
            Enemies.EnemyJellyChargerExplodingSpeedMechanic.Shutdown();
            Enemies.EnemyJellyChargerHitResponseMechanic.Shutdown();
            Enemies.EnemyJellyChargerHomingMechanic.Shutdown();
            Enemies.EnemyJellyChargerWarmupProtectionMechanic.Shutdown();
            Enemies.EnemyArcherRoomCoordinator.Shutdown();
            Enemies.EnemyArcherCooldownDodge.Shutdown();
            runtimeHarmony?.UnpatchSelf();
            runtimeHarmony = null;
            isInitialized = false;
        }
    }
}
