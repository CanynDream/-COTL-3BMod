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
        private static bool isInitializing;
        private float nextTestRoomMenuAttempt;

        internal static bool EnablePausedEnemyPrototypes { get; private set; }

        internal static bool EnableRuntimeTraces { get; private set; }

        internal static bool EnableVerboseRuntimeLogs { get; private set; }

        internal static bool EnableTestRoom { get; private set; }

        private void Awake()
        {
            Log = Logger;
            EnablePausedEnemyPrototypes = Config.Bind(
                "Experimental",
                "EnablePausedEnemyPrototypes",
                false,
                "Enables paused or unaccepted enemy prototypes 3B48, 3B49 and 3B60.").Value;
            EnableRuntimeTraces = Config.Bind(
                "Diagnostics",
                "EnableRuntimeTraces",
                false,
                "Writes detailed 3BMod runtime traces to ModDev/.test-captures.").Value;
            EnableVerboseRuntimeLogs = Config.Bind(
                "Diagnostics",
                "EnableVerboseRuntimeLogs",
                false,
                "Enables detailed gameplay Debug.Log messages. " +
                "Warnings and errors remain enabled.").Value;
            EnableTestRoom = Config.Bind(
                "Development",
                "EnableTestRoom",
                true,
                "Shows the main-menu test-room entry and allows session start. " +
                "Disable this in a public release build.").Value;
            Plugin.DebugLog($"3BMod plugin Awake ({PluginVersion}).");

            try
            {
                if (!EnsureRuntimeInitialized())
                {
                    return;
                }

                Enemies.EnemyJellySpawnerStrengtheningMechanic
                    .TraceLifecycle(
                        "[DEBUG-3B54-LIFECYCLE] runtime initialized.");
                SceneManager.sceneLoaded += OnSceneLoaded;
                TestRoom.TestRoomController.Initialize();
                BloodyBattleDebugMenuController.Initialize();

                Logger.LogInfo(
                    $"{PluginName} {PluginVersion} loaded for Unity {Application.unityVersion}.");
            }
            catch (Exception exception)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                runtimeHarmony?.UnpatchSelf();
                runtimeHarmony = null;
                isInitialized = false;
                ShutdownRuntimeFeatures();
                Logger.LogError($"Could not initialize {PluginName}: {exception}");
                Debug.LogException(exception);
            }
        }

        internal static bool EnsureRuntimeInitialized()
        {
            if (isInitialized)
            {
                return true;
            }

            if (isInitializing)
            {
                return false;
            }

            isInitializing = true;
            var harmony = new Harmony(PluginGuid);

            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                TestRoom.TestRoomBlunderAmmoPatch.Apply(harmony);
                TestRoom.TestRoomThrownAxePatch.Apply(harmony);
                TestRoom.TestRoomThrownDaggerPatch.Apply(harmony);
                GameModes.BloodyBattleDifficulty.Initialize();
                Enemies.BarrierEyeDvdFormalMechanic.Initialize();
                Enemies.EnemyArcherCooldownDodge.Initialize();
                Enemies.EnemyArcherRoomCoordinator.Initialize();
                Enemies.EnemyBatChargeDistanceMechanic.Initialize();
                Enemies.EnemyBoomerangBloodTrailMechanic.Initialize();
                Enemies.EnemyBloodWallerBloodPoolMechanic.Initialize();
                Enemies.EnemyBloodWallerRingCycleMechanic.Initialize();
                Enemies.EnemyBloodWallerRingBulletMechanic.Initialize();
                Enemies.EnemyBulbLambBombBarrageMechanic.Initialize();
                Enemies.EnemyBurrowingMoundRestoration.Initialize();
                Enemies.EnemyDogMageLineLightningCountMechanic
                    .Initialize();
                Enemies.EnemyNecromancerChargeSummonMechanic.Initialize();
                Enemies.EnemyExploderDeathVolleyMechanic.Initialize();
                Enemies.EnemyFireFleshSwarmerBreederRegenerationMechanic
                    .Initialize();
                Enemies.EnemyForestJellyfishExploderBigVariantSplitMechanic
                    .Initialize();
                Enemies.EnemyForestTurretShotContinuityMechanic
                    .Initialize();
                Enemies.EnemyForestMedicSpiritLinkMechanic.Initialize();
                Enemies.EnemyForestSummonerVolleyMechanic.Initialize();
                Enemies.EnemyHopperBigJumpShotMechanic.Initialize();
                Enemies.EnemyHopperBigTargetPursuitMechanic.Initialize();
                Enemies.EnemyHopperBurpVolleyMechanic.Initialize();
                Enemies.EnemyHopperJumpMechanic.Initialize();
                Enemies.EnemyHopperMortarMechanic.Initialize();
                Enemies.EnemyHorizontalVerticalTurretBidirectionalMechanic
                    .Initialize();
                Enemies.EnemyHoleLowHealthBurrowMechanic.Initialize();
                Enemies.EnemyJailerAttackWindupSwitchingMechanic
                    .Initialize();
                Enemies.EnemyOoglerTeleportAttackMechanic.Initialize();
                Enemies.EnemyOoglerShadowSwapMechanic.Initialize();
                Enemies.EnemyJellyChargerExplosionRadiusMechanic.Initialize();
                Enemies.EnemyJellyChargerExplodingSpeedMechanic.Initialize();
                Enemies.EnemyJellyChargerHitResponseMechanic.Initialize();
                Enemies.EnemyJellyChargerHomingMechanic.Initialize();
                Enemies.EnemyJellyChargerWarmupProtectionMechanic.Initialize();
                Enemies.EnemyJellySpawnerExplosiveMechanic.Initialize();
                Enemies.EnemyJellySpawnerStrengtheningMechanic.Initialize();
                Enemies.EnemyKebabFleshEggSummonMechanic.Initialize();
                Enemies.EnemyLambFleshKebabPairMechanic.Initialize();
                Enemies.EnemyLavaIgnitorEnhancementMechanic.Initialize();
                Enemies.EnemyLavaSnailBigEnhancementMechanic.Initialize();
                Enemies.EnemyLavaSnailPersistentTrailMechanic.Initialize();
                Enemies.EnemyMillipedeBodySegmentsMechanic.Initialize();
                Enemies.EnemyMillipedeTrackingMechanic.Initialize();
                Enemies.EnemyPatrolWormHitJumpMechanic.Initialize();
                Enemies.EnemyPatrolWormLandingSlowMechanic.Initialize();
                Enemies.EnemyPatrolWormVariantMechanic.Initialize();
                Enemies.EnemyScuttleRingshotVolleyMechanic.Initialize();
                Enemies.EnemyScuttleScoutStrengtheningMechanic.Initialize();
                Enemies.EnemyScuttleTurretVolleyMechanic.Initialize();
                Enemies.EnemyScuttleSwiperDashMechanic.Initialize();
                Enemies.EnemySegmentedWormHeadSuccessionMechanic.Initialize();
                Enemies.EnemySegmentedWormSegmentSpeedMechanic.Initialize();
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
                Enemies.EnemySwordsmanWolfArmorMechanic.Initialize();
                Enemies.EnemyWormTurretSpikeCircleMechanic.Initialize();
                Enemies.EnemyWormTurretVariantMechanic.Initialize();
                Enemies.EnemyWolfTurretMirroredVolleyMechanic.Initialize();
                Enemies.EnemyWinterExplodingDogBombMechanic.Initialize();
                Enemies.EnemyWinterDogDeathHowlMechanic.Initialize();
                Enemies.EnemyWinterPackDogMechanic.Initialize();
                Enemies.EnemyWinterScoutRollMechanic.Initialize();
                Enemies.EnemyWoodmanBigExtraSplitMechanic.Initialize();
                Enemies.EnemyWoodmanResurrectionHealthDecayMechanic
                    .Initialize();
                Enemies.EnemyWoodmanResurrectionAttackPressureMechanic
                    .Initialize();
                Enemies.EnemySummonerLightningCrossMechanic.Initialize();
                Enemies.EnemyQuadLightningSequentialRunesMechanic
                    .Initialize();
                Weapons.BlunderbussHeavyChargeMechanic
                    .LogCurveCheckpoints();
                Weapons.HammerHeavy360DamageMechanic.Initialize();

                runtimeHarmony = harmony;
                isInitialized = true;
            }
            catch (Exception exception)
            {
                harmony.UnpatchSelf();
                ShutdownRuntimeFeatures();
                Log?.LogError($"Could not install runtime patches: {exception}");
                Debug.LogException(exception);
                return false;
            }
            finally
            {
                isInitializing = false;
            }

            var patchedMethods = runtimeHarmony.GetPatchedMethods().ToArray();
            Log?.LogInfo($"Harmony patched {patchedMethods.Length} methods.");
            Plugin.DebugLog(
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
                runtimeHarmony.UnpatchSelf();
                runtimeHarmony = null;
                isInitialized = false;
                ShutdownRuntimeFeatures();
                return false;
            }

            return true;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Main Menu")
            {
                GameModes.BloodyBattleDifficulty.DeactivateForMainMenu(
                    "main menu loaded");
                TestRoom.TestRoomController.Initialize();
                TestRoom.TestRoomController.EnsureMainMenuEntry();
            }
        }

        private void Update()
        {
            Diagnostics.RoomTransitionDiagnostics.Tick();

            if (!EnableTestRoom ||
                !isInitialized ||
                TestRoom.TestRoomController.IsInTestRoom ||
                Time.unscaledTime < nextTestRoomMenuAttempt)
            {
                return;
            }

            nextTestRoomMenuAttempt = Time.unscaledTime + 0.5f;
            TestRoom.TestRoomController.EnsureMainMenuEntry();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            runtimeHarmony?.UnpatchSelf();
            runtimeHarmony = null;
            isInitialized = false;
            ShutdownRuntimeFeatures();
        }

        private static void ShutdownRuntimeFeatures()
        {
            Diagnostics.RoomTransitionDiagnostics.Reset(
                "runtime shutdown");
            RunShutdown(
                "BloodyBattleDebugMenu",
                BloodyBattleDebugMenuController.Shutdown);
            RunShutdown(
                "BossHealthPhaseHud",
                UI.BossHealthPhaseHud.Shutdown);
            TestRoom.TestRoomController.Shutdown();
            RunShutdown(
                "HammerHeavy360",
                () => Weapons.HammerHeavy360DamageMechanic
                    .SetDifficultyEnabled(false));
            RunShutdown(
                "BarrierEyeDvdFormalMechanic",
                Enemies.BarrierEyeDvdFormalMechanic.Shutdown);
            RunShutdown(
                "EnemySwordsmanRoomCoordinator",
                Enemies.EnemySwordsmanRoomCoordinator.Shutdown);
            RunShutdown(
                "EnemySwordsmanWolfArmor",
                Enemies.EnemySwordsmanWolfArmorMechanic.Shutdown);
            RunShutdown(
                "EnemyExploderDeathVolley",
                Enemies.EnemyExploderDeathVolleyMechanic.Shutdown);
            RunShutdown(
                "EnemyFireFleshSwarmerBreederRegeneration",
                Enemies.EnemyFireFleshSwarmerBreederRegenerationMechanic
                    .Shutdown);
            RunShutdown(
                "EnemyForestJellyfishExploderBigVariantSplit",
                Enemies.EnemyForestJellyfishExploderBigVariantSplitMechanic
                    .Shutdown);
            RunShutdown(
                "EnemyBurrowingMoundRestoration",
                Enemies.EnemyBurrowingMoundRestoration.Shutdown);
            RunShutdown(
                "EnemyDogMageLineLightningCount",
                Enemies.EnemyDogMageLineLightningCountMechanic.Shutdown);
            RunShutdown(
                "EnemyNecromancerChargeSummon",
                Enemies.EnemyNecromancerChargeSummonMechanic.Shutdown);
            RunShutdown(
                "EnemyBoomerangBloodTrail",
                Enemies.EnemyBoomerangBloodTrailMechanic.Shutdown);
            RunShutdown(
                "EnemyBloodWallerBloodPool",
                Enemies.EnemyBloodWallerBloodPoolMechanic.Shutdown);
            RunShutdown(
                "EnemyBloodWallerRingBullet",
                Enemies.EnemyBloodWallerRingBulletMechanic.Shutdown);
            RunShutdown(
                "EnemyBloodWallerRingCycle",
                Enemies.EnemyBloodWallerRingCycleMechanic.Shutdown);
            RunShutdown(
                "EnemyBulbLambBombBarrage",
                Enemies.EnemyBulbLambBombBarrageMechanic.Shutdown);
            RunShutdown(
                "EnemyLavaSnailPersistentTrail",
                Enemies.EnemyLavaSnailPersistentTrailMechanic.Shutdown);
            RunShutdown(
                "EnemyLavaSnailBigEnhancement",
                Enemies.EnemyLavaSnailBigEnhancementMechanic.Shutdown);
            RunShutdown(
                "EnemyLambFleshKebabPair",
                Enemies.EnemyLambFleshKebabPairMechanic.Shutdown);
            RunShutdown(
                "EnemyKebabFleshEggSummon",
                Enemies.EnemyKebabFleshEggSummonMechanic.Shutdown);
            RunShutdown(
                "EnemyWolfTurretMirroredVolley",
                Enemies.EnemyWolfTurretMirroredVolleyMechanic.Shutdown);
            RunShutdown(
                "EnemyWinterExplodingDogBomb",
                Enemies.EnemyWinterExplodingDogBombMechanic.Shutdown);
            RunShutdown(
                "EnemyWinterDogDeathHowl",
                Enemies.EnemyWinterDogDeathHowlMechanic.Shutdown);
            RunShutdown(
                "EnemyWinterPackDog",
                Enemies.EnemyWinterPackDogMechanic.Shutdown);
            RunShutdown(
                "EnemyWinterScoutRoll",
                Enemies.EnemyWinterScoutRollMechanic.Shutdown);
            RunShutdown(
                "EnemyWoodmanBigExtraSplit",
                Enemies.EnemyWoodmanBigExtraSplitMechanic.Shutdown);
            RunShutdown(
                "EnemyWoodmanResurrectionHealthDecay",
                Enemies.EnemyWoodmanResurrectionHealthDecayMechanic
                    .Shutdown);
            RunShutdown(
                "EnemyWoodmanResurrectionAttackPressure",
                Enemies.EnemyWoodmanResurrectionAttackPressureMechanic
                    .Shutdown);
            RunShutdown(
                "EnemySummonerLightningCross",
                Enemies.EnemySummonerLightningCrossMechanic.Shutdown);
            RunShutdown(
                "EnemyQuadLightningSequentialRunes",
                Enemies.EnemyQuadLightningSequentialRunesMechanic
                    .Shutdown);
            RunShutdown(
                "EnemyForestTurretShotContinuity",
                Enemies.EnemyForestTurretShotContinuityMechanic
                    .Shutdown);
            RunShutdown(
                "EnemySpiderShooterDistance",
                Enemies.EnemySpiderShooterDistanceMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderJumpLandingShot",
                Enemies.EnemySpiderJumpLandingShotMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderJumpBombRing",
                Enemies.EnemySpiderJumpBombRingMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderJumpTiming",
                Enemies.EnemySpiderJumpTimingMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderPoisonMortar",
                Enemies.EnemySpiderPoisonMortarMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderEggDeathChain",
                Enemies.EnemySpiderEggDeathChainMechanic.Shutdown);
            RunShutdown(
                "EnemyMillipedeBodySegments",
                Enemies.EnemyMillipedeBodySegmentsMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderDash",
                Enemies.EnemySpiderDashMechanic.Shutdown);
            RunShutdown(
                "EnemySpiderBigDashBullet",
                Enemies.EnemySpiderBigDashBulletMechanic.Shutdown);
            RunShutdown(
                "EnemyWormTurretSpikeCircle",
                Enemies.EnemyWormTurretSpikeCircleMechanic.Shutdown);
            RunShutdown(
                "EnemyWormTurretVariants",
                Enemies.EnemyWormTurretVariantMechanic.Shutdown);
            RunShutdown(
                "EnemySimpleGuardian",
                Enemies.EnemySimpleGuardianCombatMechanic.Shutdown);
            RunShutdown(
                "EnemyForestMedicSpiritLink",
                Enemies.EnemyForestMedicSpiritLinkMechanic.Shutdown);
            RunShutdown(
                "EnemyForestSummonerVolley",
                Enemies.EnemyForestSummonerVolleyMechanic.Shutdown);
            RunShutdown(
                "EnemyHopperBigJumpShot",
                Enemies.EnemyHopperBigJumpShotMechanic.Shutdown);
            RunShutdown(
                "EnemyHopperBigTargetPursuit",
                Enemies.EnemyHopperBigTargetPursuitMechanic.Shutdown);
            RunShutdown(
                "EnemyHopperBurpVolley",
                Enemies.EnemyHopperBurpVolleyMechanic.Shutdown);
            RunShutdown(
                "EnemyHopperJump",
                Enemies.EnemyHopperJumpMechanic.Shutdown);
            RunShutdown(
                "EnemyHopperMortar",
                Enemies.EnemyHopperMortarMechanic.Shutdown);
            RunShutdown(
                "EnemyHorizontalVerticalTurret",
                Enemies.EnemyHorizontalVerticalTurretBidirectionalMechanic
                    .Shutdown);
            RunShutdown(
                "EnemyHoleLowHealthBurrow",
                Enemies.EnemyHoleLowHealthBurrowMechanic.Shutdown);
            RunShutdown(
                "EnemyJailerAttackWindupSwitching",
                Enemies.EnemyJailerAttackWindupSwitchingMechanic.Shutdown);
            RunShutdown(
                "EnemyOoglerTeleportAttack",
                Enemies.EnemyOoglerTeleportAttackMechanic.Shutdown);
            RunShutdown(
                "EnemyOoglerShadowSwap",
                Enemies.EnemyOoglerShadowSwapMechanic.Shutdown);
            RunShutdown(
                "EnemyJellyChargerExplosionRadius",
                Enemies.EnemyJellyChargerExplosionRadiusMechanic.Shutdown);
            RunShutdown(
                "EnemyJellyChargerExplodingSpeed",
                Enemies.EnemyJellyChargerExplodingSpeedMechanic.Shutdown);
            RunShutdown(
                "EnemyJellyChargerHitResponse",
                Enemies.EnemyJellyChargerHitResponseMechanic.Shutdown);
            RunShutdown(
                "EnemyJellyChargerHoming",
                Enemies.EnemyJellyChargerHomingMechanic.Shutdown);
            RunShutdown(
                "EnemyJellyChargerWarmupProtection",
                Enemies.EnemyJellyChargerWarmupProtectionMechanic.Shutdown);
            RunShutdown(
                "EnemyJellySpawnerExplosive",
                Enemies.EnemyJellySpawnerExplosiveMechanic.Shutdown);
            RunShutdown(
                "EnemyJellySpawnerStrengthening",
                Enemies.EnemyJellySpawnerStrengtheningMechanic.Shutdown);
            RunShutdown(
                "EnemyLavaIgnitorEnhancement",
                Enemies.EnemyLavaIgnitorEnhancementMechanic.Shutdown);
            RunShutdown(
                "EnemyMillipedeTracking",
                Enemies.EnemyMillipedeTrackingMechanic.Shutdown);
            RunShutdown(
                "EnemyPatrolWormHitJump",
                Enemies.EnemyPatrolWormHitJumpMechanic.Shutdown);
            RunShutdown(
                "EnemyPatrolWormLandingSlow",
                Enemies.EnemyPatrolWormLandingSlowMechanic.Shutdown);
            RunShutdown(
                "EnemyPatrolWormVariant",
                Enemies.EnemyPatrolWormVariantMechanic.Shutdown);
            RunShutdown(
                "EnemyScuttleRingshot",
                Enemies.EnemyScuttleRingshotVolleyMechanic.Shutdown);
            RunShutdown(
                "EnemyScuttleScoutStrengthening",
                Enemies.EnemyScuttleScoutStrengtheningMechanic.Shutdown);
            RunShutdown(
                "EnemyScuttleTurret",
                Enemies.EnemyScuttleTurretVolleyMechanic.Shutdown);
            RunShutdown(
                "EnemySegmentedWormHeadSuccession",
                Enemies.EnemySegmentedWormHeadSuccessionMechanic.Shutdown);
            RunShutdown(
                "EnemySegmentedWormSegmentSpeed",
                Enemies.EnemySegmentedWormSegmentSpeedMechanic.Shutdown);
            RunShutdown(
                "EnemyArcherRoomCoordinator",
                Enemies.EnemyArcherRoomCoordinator.Shutdown);
            RunShutdown(
                "EnemyArcherCooldownDodge",
                Enemies.EnemyArcherCooldownDodge.Shutdown);
        }

        private static void RunShutdown(string feature, Action shutdown)
        {
            try
            {
                shutdown();
            }
            catch (Exception exception)
            {
                Log?.LogError(
                    $"3BMod failed to shut down {feature}: {exception}");
            }
        }

        internal static void DebugLog(object message)
        {
            if (EnableVerboseRuntimeLogs)
            {
                Log?.LogInfo(message);
            }
        }
    }
}
