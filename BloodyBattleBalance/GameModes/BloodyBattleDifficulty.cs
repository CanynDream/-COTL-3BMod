using HarmonyLib;
using I2.Loc;
using src.UI.InfoCards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BloodyBattleBalance.Weapons;
using BloodyBattleBalance.UI;
using MMTools;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodyBattleBalance.GameModes
{
    internal static class BloodyBattleDifficulty
    {
        internal const int SavedIndex = 4;
        internal const string LocalisationTerm =
            "UI/Settings/Game/Difficulty/BloodyBattle";
        internal const string DescriptionTerm =
            "UI/Settings/Game/Difficulty/BloodyBattleDescription";
        internal const float SoloEnemyHealthMultiplier = 2f;
        internal const float CoopEnemyHealthMultiplier = 5f;
        internal static readonly DifficultyManager.Difficulty Value =
            (DifficultyManager.Difficulty)102;

        private static readonly Dictionary<int, DifficultyData>
            BloodyBattleDifficultyData =
                new Dictionary<int, DifficultyData>();

        private static readonly FieldInfo CurrentDataField =
            AccessTools.Field(
                typeof(DifficultyManager),
                "currentDifficultyData");

        private static readonly MethodInfo GetDifficultyDataMethod =
            AccessTools.Method(
                typeof(DifficultyManager),
                "GetDifficultyData",
                new[]
                {
                    typeof(DifficultyManager.Difficulty),
                    typeof(DifficultyManager.Difficulty)
                });

        private static bool activeEnabled;
        private static bool activeModeInitialized;
        private static bool localisationReady;

        internal static bool IsEnabled =>
            activeModeInitialized && activeEnabled;

        internal static void Initialize()
        {
            EnsureLocalisation();
            SetActiveMode(
                false,
                "plugin initialization",
                true);
        }

        internal static void ApplySavedMode(string reason)
        {
            var enabled =
                DifficultyManager.PrimaryDifficulty == Value;
            SetActiveMode(
                enabled,
                reason);
        }

        internal static void DeactivateForMainMenu(string reason)
        {
            SetActiveMode(
                false,
                reason);
        }

        private static void SetActiveMode(
            bool enabled,
            string reason,
            bool force = false)
        {
            var changed =
                !activeModeInitialized ||
                activeEnabled != enabled;
            if (!force && !changed)
            {
                Plugin.DebugLog(
                    "3BMod active mode unchanged: " +
                    $"active={activeEnabled}, " +
                    $"selected={DifficultyManager.PrimaryDifficulty}, " +
                    $"reason={reason}.");
                return;
            }

            activeEnabled = enabled;
            activeModeInitialized = true;
            Plugin.Log?.LogInfo(
                $"3BMod active mode {(!enabled ? "disabled" : "enabled")}; " +
                $"selected={DifficultyManager.PrimaryDifficulty}; " +
                $"reason={reason}.");

            RunFeature(
                "BlunderbussAmmoRecovery",
                enabled,
                BlunderbussAmmoRecoveryPatch.SetDifficultyEnabled);
            RunFeature(
                "BossHealthPhaseHud",
                enabled,
                BossHealthPhaseHud.SetDifficultyEnabled);
            RunFeature(
                "BlunderbussEmptyFire",
                enabled,
                BlunderbussEmptyFireAnimationPatch.SetDifficultyEnabled);
            RunFeature(
                "BlunderbussFullChargeCue",
                enabled,
                BlunderbussFullChargeCue.SetDifficultyEnabled);
            RunFeature(
                "BlunderbussHeavyCharge",
                enabled,
                BlunderbussHeavyChargeMechanic.SetDifficultyEnabled);
            RunFeature(
                "SwordHeavy",
                enabled,
                SwordHeavyAttackMechanic.SetDifficultyEnabled);
            RunFeature(
                "ChainHeavyFinisher",
                enabled,
                ChainHeavyFinisherComboMechanic.SetDifficultyEnabled);
            RunFeature(
                "ChainHeavyHitTracker",
                enabled,
                ChainHeavyEnemyHitTracker.SetDifficultyEnabled);
            RunFeature(
                "GauntletHeavyDamageRamp",
                enabled,
                GauntletHeavyDamageRampMechanic.SetDifficultyEnabled);
            RunFeature(
                "HammerHeavyInstantKill",
                enabled,
                HammerHeavyInstantKillMechanic.SetDifficultyEnabled);
            RunFeature(
                "HammerHeavy360Damage",
                enabled,
                HammerHeavy360DamageMechanic.SetDifficultyEnabled);
            RunFeature(
                "HammerHeavyMovement",
                enabled,
                HammerHeavyMovementMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyArcherCooldownDodge",
                enabled,
                Enemies.EnemyArcherCooldownDodge.SetDifficultyEnabled);
            RunFeature(
                "EnemyArcherRoomCoordinator",
                enabled,
                Enemies.EnemyArcherRoomCoordinator.SetDifficultyEnabled);
            RunFeature(
                "EnemyBatChargeDistance",
                enabled,
                Enemies.EnemyBatChargeDistanceMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyBoomerangBloodTrail",
                enabled,
                Enemies.EnemyBoomerangBloodTrailMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyBloodWallerBloodPool",
                enabled,
                Enemies.EnemyBloodWallerBloodPoolMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyBloodWallerRingBullet",
                enabled,
                Enemies.EnemyBloodWallerRingBulletMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyBloodWallerRingCycle",
                enabled,
                Enemies.EnemyBloodWallerRingCycleMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyBulbLambBombBarrage",
                enabled,
                Enemies.EnemyBulbLambBombBarrageMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyLavaSnailPersistentTrail",
                enabled,
                Enemies.EnemyLavaSnailPersistentTrailMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyLavaSnailBigEnhancement",
                enabled,
                Enemies.EnemyLavaSnailBigEnhancementMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWolfTurretMirroredVolley",
                enabled,
                Enemies.EnemyWolfTurretMirroredVolleyMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWinterPackDog",
                enabled,
                Enemies.EnemyWinterPackDogMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWinterDogDeathHowl",
                enabled,
                Enemies.EnemyWinterDogDeathHowlMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWinterExplodingDogBomb",
                enabled,
                Enemies.EnemyWinterExplodingDogBombMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWinterScoutRoll",
                enabled,
                Enemies.EnemyWinterScoutRollMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWoodmanBigExtraSplit",
                enabled,
                Enemies.EnemyWoodmanBigExtraSplitMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWoodmanResurrectionHealthDecay",
                enabled,
                Enemies.EnemyWoodmanResurrectionHealthDecayMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWoodmanResurrectionAttackPressure",
                enabled,
                Enemies.EnemyWoodmanResurrectionAttackPressureMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySummonerLightningCross",
                enabled,
                Enemies.EnemySummonerLightningCrossMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyQuadLightningSequentialRunes",
                enabled,
                Enemies.EnemyQuadLightningSequentialRunesMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyExploderDeathVolley",
                enabled,
                Enemies.EnemyExploderDeathVolleyMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyFireFleshSwarmerBreederRegeneration",
                enabled,
                Enemies.EnemyFireFleshSwarmerBreederRegenerationMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyForestJellyfishExploderBigVariantSplit",
                enabled,
                Enemies.EnemyForestJellyfishExploderBigVariantSplitMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyForestTurretShotContinuity",
                enabled,
                Enemies.EnemyForestTurretShotContinuityMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyForestMedicSpiritLink",
                enabled,
                Enemies.EnemyForestMedicSpiritLinkMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyForestSummonerVolley",
                enabled,
                Enemies.EnemyForestSummonerVolleyMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyHopperBigJumpShot",
                enabled,
                Enemies.EnemyHopperBigJumpShotMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyHopperBigTargetPursuit",
                enabled,
                Enemies.EnemyHopperBigTargetPursuitMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyHopperBurpVolley",
                enabled,
                Enemies.EnemyHopperBurpVolleyMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyHopperJump",
                enabled,
                Enemies.EnemyHopperJumpMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyHopperMortar",
                enabled,
                Enemies.EnemyHopperMortarMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyHorizontalVerticalTurret",
                enabled,
                Enemies.EnemyHorizontalVerticalTurretBidirectionalMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyHoleLowHealthBurrow",
                enabled,
                Enemies.EnemyHoleLowHealthBurrowMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyJailerAttackWindupSwitching",
                enabled,
                Enemies.EnemyJailerAttackWindupSwitchingMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyOoglerTeleportAttack",
                enabled,
                Enemies.EnemyOoglerTeleportAttackMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyOoglerShadowSwap",
                enabled,
                Enemies.EnemyOoglerShadowSwapMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyJellyChargerExplosionRadius",
                enabled,
                Enemies.EnemyJellyChargerExplosionRadiusMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyJellyChargerExplodingSpeed",
                enabled,
                Enemies.EnemyJellyChargerExplodingSpeedMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyJellyChargerHitResponse",
                enabled,
                Enemies.EnemyJellyChargerHitResponseMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyJellyChargerHoming",
                enabled,
                Enemies.EnemyJellyChargerHomingMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyJellySpawnerExplosive",
                enabled,
                Enemies.EnemyJellySpawnerExplosiveMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyJellySpawnerStrengthening",
                enabled,
                Enemies.EnemyJellySpawnerStrengtheningMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyLambFleshKebabPair",
                enabled,
                Enemies.EnemyLambFleshKebabPairMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyDogMageLineLightningCount",
                enabled,
                Enemies.EnemyDogMageLineLightningCountMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyNecromancerChargeSummon",
                enabled,
                Enemies.EnemyNecromancerChargeSummonMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyLavaIgnitorEnhancement",
                enabled,
                Enemies.EnemyLavaIgnitorEnhancementMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyKebabFleshEggSummon",
                enabled,
                Enemies.EnemyKebabFleshEggSummonMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyMillipedeBodySegments",
                enabled,
                Enemies.EnemyMillipedeBodySegmentsMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyMillipedeTracking",
                enabled,
                Enemies.EnemyMillipedeTrackingMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyPatrolWormHitJump",
                enabled,
                Enemies.EnemyPatrolWormHitJumpMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyPatrolWormLandingSlow",
                enabled,
                Enemies.EnemyPatrolWormLandingSlowMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyPatrolWormVariant",
                enabled,
                Enemies.EnemyPatrolWormVariantMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemyScuttleRingshot",
                enabled,
                Enemies.EnemyScuttleRingshotVolleyMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyScuttleScoutStrengthening",
                enabled,
                Enemies.EnemyScuttleScoutStrengtheningMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyScuttleTurret",
                enabled,
                Enemies.EnemyScuttleTurretVolleyMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySegmentedWormHeadSuccession",
                enabled,
                Enemies.EnemySegmentedWormHeadSuccessionMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySegmentedWormSegmentSpeed",
                enabled,
                Enemies.EnemySegmentedWormSegmentSpeedMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySimpleGuardian",
                enabled,
                Enemies.EnemySimpleGuardianCombatMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderBigDashBullet",
                enabled,
                Enemies.EnemySpiderBigDashBulletMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderDash",
                enabled,
                Enemies.EnemySpiderDashMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderEggDeathChain",
                enabled,
                Enemies.EnemySpiderEggDeathChainMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderJumpBombRing",
                enabled,
                Enemies.EnemySpiderJumpBombRingMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderJumpLandingShot",
                enabled,
                Enemies.EnemySpiderJumpLandingShotMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderPoisonMortar",
                enabled,
                Enemies.EnemySpiderPoisonMortarMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderShooterDistance",
                enabled,
                Enemies.EnemySpiderShooterDistanceMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemySpiderJumpTiming",
                enabled,
                Enemies.EnemySpiderJumpTimingMechanic.SetDifficultyEnabled);
            RunFeature(
                "EnemySwordsmanRoomCoordinator",
                enabled,
                Enemies.EnemySwordsmanRoomCoordinator.SetDifficultyEnabled);
            RunFeature(
                "EnemySwordsmanWolfArmor",
                enabled,
                Enemies.EnemySwordsmanWolfArmorMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWormTurretSpikeCircle",
                enabled,
                Enemies.EnemyWormTurretSpikeCircleMechanic
                    .SetDifficultyEnabled);
            RunFeature(
                "EnemyWormTurretVariants",
                enabled,
                Enemies.EnemyWormTurretVariantMechanic
                    .SetDifficultyEnabled);
        }

        private static void RunFeature(
            string feature,
            bool enabled,
            Action<bool> setter)
        {
            try
            {
                setter(enabled);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    $"3BMod failed to {(enabled ? "enable" : "disable")} " +
                    $"{feature}: {exception}");
            }
        }

        internal static void EnsureLocalisation()
        {
            if (localisationReady)
            {
                return;
            }

            var sources = LocalizationManager.Sources;
            if (sources == null || sources.Count == 0)
            {
                return;
            }

            foreach (var source in sources)
            {
                if (source == null || source.mLanguages == null)
                {
                    continue;
                }

                var nameTerm = source.AddTerm(LocalisationTerm);
                var descriptionTerm = source.AddTerm(DescriptionTerm);
                for (var index = 0; index < source.mLanguages.Count; index++)
                {
                    var language = source.mLanguages[index];
                    var isChinese =
                        !string.IsNullOrEmpty(language.Code) &&
                        language.Code.StartsWith(
                            "zh",
                            StringComparison.OrdinalIgnoreCase);
                    nameTerm.SetTranslation(
                        index,
                        isChinese ? "血战" : "Bloody Battle",
                        null);
                    descriptionTerm.SetTranslation(
                        index,
                        isChinese
                            ? "血战会启用 Bloody Battle Balance 的全部玩法改动。"
                            : "Bloody Battle enables all Bloody Battle Balance gameplay changes.",
                        null);
                }
            }

            localisationReady = true;
        }

        internal static string GetDisplayName()
        {
            EnsureLocalisation();
            return GetDisplayText(LocalisationTerm, "Bloody Battle");
        }

        internal static string GetDescription()
        {
            EnsureLocalisation();
            return GetDisplayText(
                DescriptionTerm,
                "Bloody Battle enables all Bloody Battle Balance gameplay changes.");
        }

        private static string GetDisplayText(string term, string fallback)
        {
            var translated = LocalizationManager.GetTranslation(
                term,
                true,
                0,
                true,
                false,
                null,
                null,
                true);
            return string.IsNullOrEmpty(translated) ? fallback : translated;
        }

        private static DifficultyData ResolveCompatibleData()
        {
            if (GetDifficultyDataMethod == null)
            {
                return null;
            }

            try
            {
                return GetDifficultyDataMethod.Invoke(
                    null,
                    new object[]
                    {
                        DifficultyManager.Difficulty.ExtraHard,
                        DifficultyManager.SecondaryDifficulty
                    }) as DifficultyData;
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "3BMod could not reuse Extra Hard difficulty data: " +
                    exception);
                return null;
            }
        }

        private static DifficultyData CreateBloodyBattleData(
            DifficultyData source)
        {
            if (source == null)
            {
                return null;
            }

            var sourceId = source.GetInstanceID();
            DifficultyData data;
            if (BloodyBattleDifficultyData.TryGetValue(
                    sourceId,
                    out data))
            {
                return data;
            }

            data = UnityEngine.Object.Instantiate(source);
            data.name = source.name + " (Bloody Battle)";
            data.hideFlags = HideFlags.DontSave;
            data.EnemyHealthMultiplier = source.IsCOOP
                ? CoopEnemyHealthMultiplier
                : SoloEnemyHealthMultiplier;
            BloodyBattleDifficultyData.Add(sourceId, data);

            Plugin.DebugLog(
                "3BMod created Bloody Battle difficulty data: " +
                $"coop={source.IsCOOP}, " +
                $"enemyHealthMultiplier={data.EnemyHealthMultiplier:F2}.");
            return data;
        }

        [HarmonyPatch(
            typeof(DifficultyManager),
            nameof(DifficultyManager.AllAvailableDifficulties))]
        private static class AddDifficultyOptionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                ref DifficultyManager.Difficulty[] __result)
            {
                if (__result == null)
                {
                    __result = new[]
                    {
                        DifficultyManager.Difficulty.Easy,
                        DifficultyManager.Difficulty.Medium,
                        DifficultyManager.Difficulty.Hard,
                        DifficultyManager.Difficulty.ExtraHard,
                        Value
                    };
                    return;
                }

                if (!__result.Contains(Value))
                {
                    __result = __result.Concat(new[] { Value }).ToArray();
                }
            }
        }

        [HarmonyPatch]
        private static class AddDifficultyLocalisationPatch
        {
            private static MethodBase TargetMethod()
            {
                return AccessTools.Method(
                    typeof(DifficultyManager),
                    nameof(DifficultyManager.GetDifficultyLocalisation),
                    Type.EmptyTypes);
            }

            [HarmonyPostfix]
            private static void Postfix(ref string[] __result)
            {
                EnsureLocalisation();
                var difficulties =
                    DifficultyManager.AllAvailableDifficulties();
                var bloodyBattleIndex =
                    Array.IndexOf(difficulties, Value);
                if (bloodyBattleIndex < 0)
                {
                    return;
                }

                if (__result == null ||
                    __result.Length != difficulties.Length)
                {
                    var corrected = new string[difficulties.Length];
                    for (var index = 0; index < corrected.Length; index++)
                    {
                        corrected[index] =
                            index == bloodyBattleIndex
                                ? LocalisationTerm
                                : GetNativeDifficultyTerm(
                                    difficulties[index]);
                    }
                    __result = corrected;
                    return;
                }

                __result[bloodyBattleIndex] =
                    LocalisationTerm;
            }

            private static string GetNativeDifficultyTerm(
                DifficultyManager.Difficulty difficulty)
            {
                return string.Format(
                    "UI/Settings/Game/Difficulty/{0}",
                    difficulty);
            }
        }

        [HarmonyPatch(
            typeof(DifficultyManager),
            nameof(DifficultyManager.LoadCurrentDifficulty))]
        private static class ReuseExtraHardDataPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                if (DifficultyManager.PrimaryDifficulty != Value)
                {
                    return;
                }

                var data = CreateBloodyBattleData(
                    ResolveCompatibleData());
                if (data != null)
                {
                    if (CurrentDataField == null)
                    {
                        Plugin.Log?.LogError(
                            "3BMod could not find " +
                            "DifficultyManager.currentDifficultyData.");
                    }
                    else
                    {
                        CurrentDataField.SetValue(null, data);
                    }
                }

            }
        }

        [HarmonyPatch(
            typeof(DifficultyManager),
            "ForceDifficulty",
            new[] { typeof(DifficultyManager.Difficulty) })]
        private static class DeferAfterForceDifficultyPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                if (BloodyBattleBalance.TestRoom.TestRoomController
                    .IsInTestRoom)
                {
                    ApplySavedMode("test-room difficulty forced");
                    return;
                }

                Plugin.DebugLog(
                    "3BMod difficulty selection changed, but active mode is " +
                    "deferred until the next save load; " +
                    $"selected={DifficultyManager.PrimaryDifficulty}, " +
                    $"active={IsEnabled}.");
            }
        }

        [HarmonyPatch(typeof(SaveAndLoad), nameof(SaveAndLoad.Load))]
        private static class ApplySavedModeAfterLoadPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                if (!SaveAndLoad.Loaded)
                {
                    return;
                }

                ApplySavedMode("save loaded");
            }
        }

        [HarmonyPatch(
            typeof(MMTransition),
            "LoadScene",
            new Type[0])]
        private static class ApplySavedModeBeforeGameSceneLoadPatch
        {
            [HarmonyPrefix]
            private static void Prefix()
            {
                if (SceneManager.GetActiveScene().name != "Main Menu")
                {
                    return;
                }

                ApplySavedMode("new game or continue from main menu");
            }
        }

        [HarmonyPatch(typeof(SaveInfoCard), nameof(SaveInfoCard.Configure))]
        private static class ReuseExtraHardSaveIconPatch
        {
            private static readonly AccessTools.FieldRef<SaveInfoCard, UnityEngine.UI.Image>
                DifficultyIcon =
                    AccessTools.FieldRefAccess<SaveInfoCard, UnityEngine.UI.Image>(
                        "_difficultyIcon");

            private static readonly AccessTools.FieldRef<SaveInfoCard, UnityEngine.Sprite>
                ExtraHardSprite =
                    AccessTools.FieldRefAccess<SaveInfoCard, UnityEngine.Sprite>(
                        "_extraHardSprite");

            [HarmonyPostfix]
            private static void Postfix(
                SaveInfoCard __instance,
                MetaData metaData)
            {
                if (__instance != null && metaData.Difficulty == SavedIndex)
                {
                    DifficultyIcon(__instance).sprite =
                        ExtraHardSprite(__instance);
                }
            }
        }
    }
}
