using HarmonyLib;
using I2.Loc;
using src.UI.InfoCards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BloodyBattleBalance.Weapons;
using UnityEngine;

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

        private static bool? lastEnabled;
        private static bool localisationReady;

        internal static bool IsEnabled =>
            DifficultyManager.PrimaryDifficulty == Value;

        internal static void Initialize()
        {
            EnsureLocalisation();
            RefreshState("plugin initialization");
        }

        internal static void RefreshState(string reason)
        {
            var enabled = IsEnabled;
            if (lastEnabled.HasValue && lastEnabled.Value == enabled)
            {
                return;
            }

            lastEnabled = enabled;
            Plugin.Log?.LogInfo(
                $"3BMod gameplay features {(!enabled ? "disabled" : "enabled")} " +
                $"for difficulty {DifficultyManager.PrimaryDifficulty}; " +
                $"reason={reason}.");

            BlunderbussAmmoRecoveryPatch.SetDifficultyEnabled(enabled);
            BlunderbussEmptyFireAnimationPatch.SetDifficultyEnabled(enabled);
            BlunderbussFullChargeCue.SetDifficultyEnabled(enabled);
            BlunderbussHeavyChargeMechanic.SetDifficultyEnabled(enabled);
            SwordHeavyAttackMechanic.SetDifficultyEnabled(enabled);
            ChainHeavyFinisherComboMechanic.SetDifficultyEnabled(enabled);
            ChainHeavyEnemyHitTracker.SetDifficultyEnabled(enabled);
            GauntletHeavyDamageRampMechanic.SetDifficultyEnabled(enabled);
            HammerHeavyInstantKillMechanic.SetDifficultyEnabled(enabled);
            HammerHeavy360DamageMechanic.SetDifficultyEnabled(enabled);
            HammerHeavyMovementMechanic.SetDifficultyEnabled(enabled);
            Enemies.EnemyBatChargeDistanceMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyForestMedicSpiritLinkMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyForestSummonerVolleyMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyHopperBigJumpShotMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyHopperBigTargetPursuitMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemyHopperBurpVolleyMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyHopperJumpMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyHopperMortarMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyJellyChargerExplosionRadiusMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemyJellyChargerExplodingSpeedMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemyJellyChargerHitResponseMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyJellyChargerHomingMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyArcherRoomCoordinator.SetDifficultyEnabled(
                enabled);
            Enemies.EnemySimpleGuardianCombatMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemySpiderBigDashBulletMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemySpiderDashMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemySpiderEggDeathChainMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemySpiderJumpBombRingMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemySpiderJumpLandingShotMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemySpiderPoisonMortarMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemySpiderShooterDistanceMechanic
                .SetDifficultyEnabled(enabled);
            Enemies.EnemySpiderJumpTimingMechanic.SetDifficultyEnabled(
                enabled);
            Enemies.EnemySwordsmanRoomCoordinator.SetDifficultyEnabled(
                enabled);
            Enemies.EnemyWormTurretSpikeCircleMechanic
                .SetDifficultyEnabled(enabled);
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

            Plugin.Log?.LogInfo(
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

                RefreshState("difficulty data loaded");
            }
        }

        [HarmonyPatch(
            typeof(DifficultyManager),
            "ForceDifficulty",
            new[] { typeof(DifficultyManager.Difficulty) })]
        private static class RefreshAfterForceDifficultyPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                RefreshState("difficulty forced");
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
