using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BloodyBattleBalance.UI
{
    internal sealed class BossHealthPhaseProfile
    {
        internal BossHealthPhaseProfile(
            Type componentType,
            string evidence,
            IEnumerable<float> thresholds)
        {
            ComponentType = componentType;
            Evidence = evidence;
            Thresholds =
                BossHealthPhaseRules.NormalizeThresholds(
                    thresholds);
        }

        internal Type ComponentType { get; private set; }

        internal string Evidence { get; private set; }

        internal IReadOnlyList<float> Thresholds { get; private set; }
    }

    internal sealed class BossHealthPhaseBand
    {
        internal BossHealthPhaseBand(
            float lowerBound,
            float upperBound,
            int stage)
        {
            LowerBound = lowerBound;
            UpperBound = upperBound;
            Stage = stage;
        }

        internal float LowerBound { get; private set; }

        internal float UpperBound { get; private set; }

        internal int Stage { get; private set; }
    }

    internal static class BossHealthPhaseRules
    {
        private const float ThresholdEpsilon = 0.0005f;

        private static readonly float[] RedLevels =
        {
            1f,
            0.78f,
            0.58f,
            0.40f
        };

        internal static BossHealthPhaseProfile Resolve(
            Health health)
        {
            if (health == null ||
                health.gameObject == null ||
                health.totalHP <= 0f)
            {
                return null;
            }

            BossHealthPhaseProfile best = null;
            var seen = new HashSet<int>();
            foreach (var component in FindComponents(health))
            {
                if (component == null ||
                    !seen.Add(component.GetInstanceID()))
                {
                    continue;
                }

                var profile = BuildProfile(component, health);
                if (profile == null ||
                    profile.Thresholds.Count == 0)
                {
                    continue;
                }

                if (best == null ||
                    profile.Thresholds.Count >
                    best.Thresholds.Count)
                {
                    best = profile;
                }
            }

            return best;
        }

        internal static int ResolveStage(
            float normalizedHealth,
            IReadOnlyList<float> thresholds)
        {
            if (float.IsNaN(normalizedHealth) ||
                thresholds == null)
            {
                return 0;
            }

            var normalized = Mathf.Clamp01(normalizedHealth);
            var stage = 0;
            for (var index = 0;
                 index < thresholds.Count;
                 index++)
            {
                if (normalized <= thresholds[index])
                {
                    stage++;
                    continue;
                }

                break;
            }

            return stage;
        }

        internal static Color ResolveStageColor(
            int stage,
            int stageCount)
        {
            if (stageCount <= 1)
            {
                return Color.red;
            }

            var paletteIndex =
                Mathf.Clamp(
                    stage,
                    0,
                    RedLevels.Length - 1);
            var red = RedLevels[paletteIndex];
            return new Color(red, 0f, 0f, 1f);
        }

        internal static IReadOnlyList<BossHealthPhaseBand>
            ResolveStageBands(
                IReadOnlyList<float> thresholds)
        {
            if (thresholds == null ||
                thresholds.Count == 0)
            {
                return Array.Empty<BossHealthPhaseBand>();
            }

            var bands =
                new List<BossHealthPhaseBand>(
                    thresholds.Count);
            var lowerBound = 0f;
            for (var stage = thresholds.Count;
                 stage >= 1;
                 stage--)
            {
                var upperBound =
                    thresholds[stage - 1];
                bands.Add(
                    new BossHealthPhaseBand(
                        lowerBound,
                        upperBound,
                        stage));
                lowerBound = upperBound;
            }

            return bands;
        }

        internal static IReadOnlyList<float>
            NormalizeThresholds(
                IEnumerable<float> thresholds)
        {
            if (thresholds == null)
            {
                return Array.Empty<float>();
            }

            var normalized = thresholds
                .Where(value =>
                    !float.IsNaN(value) &&
                    !float.IsInfinity(value) &&
                    value > ThresholdEpsilon &&
                    value < 1f - ThresholdEpsilon)
                .Select(Mathf.Clamp01)
                .OrderByDescending(value => value)
                .ToList();
            var result = new List<float>(
                normalized.Count);
            foreach (var value in normalized)
            {
                if (result.Count == 0 ||
                    Mathf.Abs(
                        result[result.Count - 1] -
                        value) >
                    ThresholdEpsilon)
                {
                    result.Add(value);
                }
            }

            return result;
        }

        private static IEnumerable<MonoBehaviour>
            FindComponents(Health health)
        {
            var components =
                new List<MonoBehaviour>();
            components.AddRange(
                health.GetComponents<MonoBehaviour>());
            components.AddRange(
                health.GetComponentsInChildren<MonoBehaviour>(
                    true));

            var current = health.transform.parent;
            while (current != null)
            {
                components.AddRange(
                    current.GetComponents<MonoBehaviour>());
                current = current.parent;
            }

            return components;
        }

        private static BossHealthPhaseProfile BuildProfile(
            MonoBehaviour component,
            Health health)
        {
            var componentType = component.GetType();

            if (componentType == typeof(DeathCatClone))
            {
                return Fixed(
                    componentType,
                    "DeathCatClone.Update: HP < 50%",
                    0.5f);
            }

            if (componentType == typeof(EnemyBruteBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyBruteBoss.Update: 66%/33%",
                    0.66f,
                    0.33f);
            }

            if (componentType == typeof(EnemyDogMiniboss))
            {
                return Fixed(
                    componentType,
                    "EnemyDogMiniboss: 50%",
                    0.5f);
            }

            if (componentType == typeof(EnemyFrogBoss))
            {
                return StartingHealthThresholds(
                    component,
                    health,
                    "EnemyFrogBoss.OnHit",
                    "p2HealthThreshold",
                    "p3HealthThreshold");
            }

            if (componentType == typeof(EnemyJellyBeholder))
            {
                return JellyBeholderThresholds(
                    component,
                    componentType);
            }

            if (componentType ==
                typeof(EnemyJellySpikerMiniBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyJellySpikerMiniBoss.Update: 66%/33%",
                    0.66f,
                    0.33f);
            }

            if (componentType ==
                typeof(EnemyJuicedBurrowingMiniBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyJuicedBurrowingMiniBoss: 50%",
                    0.5f);
            }

            if (componentType ==
                typeof(EnemyJuicedMaggotMiniBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyJuicedMaggotMiniBoss: 50%",
                    0.5f);
            }

            if (componentType ==
                typeof(EnemyJuicedMortarHopperMiniboss))
            {
                return Fixed(
                    componentType,
                    "EnemyJuicedMortarHopperMiniboss: 50%",
                    0.5f);
            }

            if (componentType ==
                typeof(EnemyLightningMiniboss))
            {
                return Fixed(
                    componentType,
                    "EnemyLightningMiniboss: 50%",
                    0.5f);
            }

            if (componentType ==
                typeof(EnemyMaggotMiniBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyMaggotMiniBoss: 1/3",
                    1f / 3f);
            }

            if (componentType ==
                typeof(EnemyMillipedePoisonerMiniboss))
            {
                return Fixed(
                    componentType,
                    "EnemyMillipedePoisonerMiniboss: 60%/30%",
                    0.6f,
                    0.3f);
            }

            if (componentType ==
                typeof(EnemySpiderMonster))
            {
                return Fixed(
                    componentType,
                    "EnemySpiderMonster.OnHit: 50%",
                    0.5f);
            }

            if (componentType ==
                typeof(EnemyTentacleMonster))
            {
                return StartingHealthThresholds(
                    component,
                    health,
                    "EnemyTentacleMonster.OnHit",
                    "p2HealthThreshold");
            }

            if (componentType == typeof(EnemyWolfBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyWolfBoss: 85%/40%/20%",
                    0.85f,
                    0.4f,
                    0.2f);
            }

            if (componentType ==
                typeof(EnemyWolfGuardianMiniboss))
            {
                return Fixed(
                    componentType,
                    "EnemyWolfGuardianMiniboss: 67%/34%",
                    0.67f,
                    0.34f);
            }

            if (componentType == typeof(EnemyWormBoss))
            {
                return StartingHealthThresholds(
                    component,
                    health,
                    "EnemyWormBoss.OnHit",
                    "p2HealthThreshold",
                    "p3HealthThreshold");
            }

            if (componentType == typeof(EnemyYngyaBoss))
            {
                return Fixed(
                    componentType,
                    "EnemyYngyaBoss: 80%/60%/40%",
                    0.8f,
                    0.6f,
                    0.4f);
            }

            if (componentType == typeof(WarriorTrioManager))
            {
                return WarriorTrioThresholds(
                    component,
                    componentType);
            }

            return null;
        }

        private static BossHealthPhaseProfile Fixed(
            Type componentType,
            string evidence,
            params float[] thresholds)
        {
            return new BossHealthPhaseProfile(
                componentType,
                evidence,
                thresholds);
        }

        private static BossHealthPhaseProfile
            StartingHealthThresholds(
                MonoBehaviour component,
                Health health,
                string evidence,
                params string[] fieldNames)
        {
            var startingHealth =
                ReadFloat(component, "startingHealth");
            if (startingHealth <= 0f)
            {
                startingHealth = health.totalHP;
            }

            var thresholds = new List<float>();
            foreach (var fieldName in fieldNames)
            {
                var threshold =
                    ReadFloat(component, fieldName);
                if (threshold <= 0f)
                {
                    continue;
                }

                thresholds.Add(
                    threshold *
                    startingHealth /
                    health.totalHP);
            }

            return new BossHealthPhaseProfile(
                component.GetType(),
                evidence,
                thresholds);
        }

        private static BossHealthPhaseProfile
            JellyBeholderThresholds(
                MonoBehaviour component,
                Type componentType)
        {
            var thresholds = new List<float>();
            var rounds =
                ReadMember(component, "enemyRounds")
                    as IEnumerable;
            if (rounds != null)
            {
                foreach (var round in rounds)
                {
                    if (round == null)
                    {
                        continue;
                    }

                    thresholds.Add(
                        ReadFloat(
                            round,
                            "beholderHealthThresholdToTriggerRound"));
                }
            }

            return new BossHealthPhaseProfile(
                componentType,
                "EnemyJellyBeholder enemyRounds",
                thresholds);
        }

        private static BossHealthPhaseProfile
            WarriorTrioThresholds(
                MonoBehaviour component,
                Type componentType)
        {
            var thresholds = new List<float>();
            var states =
                ReadMember(component, "states")
                    as IEnumerable;
            if (states != null)
            {
                foreach (var state in states)
                {
                    if (state == null)
                    {
                        continue;
                    }

                    thresholds.Add(
                        ReadFloat(
                            state,
                            "hpPercentage"));
                }
            }

            return new BossHealthPhaseProfile(
                componentType,
                "WarriorTrioManager states",
                thresholds);
        }

        private static object ReadMember(
            object instance,
            string memberName)
        {
            var type = instance.GetType();
            while (type != null)
            {
                var field = type.GetField(
                    memberName,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
                if (field != null)
                {
                    return field.GetValue(instance);
                }

                type = type.BaseType;
            }

            return null;
        }

        private static float ReadFloat(
            object instance,
            string memberName)
        {
            var value = ReadMember(
                instance,
                memberName);
            return value is float
                ? (float)value
                : 0f;
        }
    }

    internal sealed class BossHealthPhaseHud :
        MonoBehaviour
    {
        private const string MarkerRootName =
            "3BMod Boss Phase Boundaries";

        private static readonly List<BossHealthPhaseHud>
            KnownPresentations =
                new List<BossHealthPhaseHud>();

        private static bool applicationEnabled = true;

        private UIBossHUD singleHud;
        private DoubleUIBossHUD doubleHud;
        private BarBinding firstBar;
        private BarBinding secondBar;

        internal static void Bind(
            UIBossHUD hud,
            Health boss)
        {
            if (hud == null || boss == null)
            {
                return;
            }

            var presentation =
                hud.GetComponent<BossHealthPhaseHud>();
            if (presentation == null)
            {
                presentation = hud.gameObject
                    .AddComponent<BossHealthPhaseHud>();
            }

            presentation.singleHud = hud;
            presentation.doubleHud = null;
            presentation.firstBar =
                presentation.CreateBinding(
                    hud
                        .GetType()
                        .GetField(
                            "healthBar",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic |
                            BindingFlags.Public)
                        ?.GetValue(hud)
                        as Image,
                    boss,
                    hud
                        .GetType()
                        .GetField(
                            "bossNameText",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic |
                            BindingFlags.Public)
                        ?.GetValue(hud)
                        as TMP_Text);
            presentation.secondBar = null;
            presentation.Register();
            presentation.RebuildPresentation();
        }

        internal static void Bind(
            DoubleUIBossHUD hud,
            Health boss1,
            Health boss2)
        {
            if (hud == null ||
                (boss1 == null && boss2 == null))
            {
                return;
            }

            var presentation =
                hud.GetComponent<BossHealthPhaseHud>();
            if (presentation == null)
            {
                presentation = hud.gameObject
                    .AddComponent<BossHealthPhaseHud>();
            }

            presentation.singleHud = null;
            presentation.doubleHud = hud;
            presentation.firstBar =
                presentation.CreateBinding(
                    hud
                        .GetType()
                        .GetField(
                            "healthBar1",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic |
                            BindingFlags.Public)
                        ?.GetValue(hud)
                        as Image,
                    boss1,
                    hud
                        .GetType()
                        .GetField(
                            "bossNameText1",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic |
                            BindingFlags.Public)
                        ?.GetValue(hud)
                        as TMP_Text);
            presentation.secondBar =
                presentation.CreateBinding(
                    hud
                        .GetType()
                        .GetField(
                            "healthBar2",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic |
                            BindingFlags.Public)
                        ?.GetValue(hud)
                        as Image,
                    boss2,
                    hud
                        .GetType()
                        .GetField(
                            "bossNameText2",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic |
                            BindingFlags.Public)
                        ?.GetValue(hud)
                        as TMP_Text);
            presentation.Register();
            presentation.RebuildPresentation();
        }

        internal static void SetDifficultyEnabled(
            bool enabled)
        {
            applicationEnabled = enabled;
            foreach (var presentation in
                KnownPresentations.ToArray())
            {
                if (presentation == null)
                {
                    continue;
                }

                if (enabled)
                {
                    presentation.enabled = true;
                    presentation.RebuildPresentation();
                }
                else
                {
                    presentation.ClearPresentation();
                    presentation.enabled = false;
                }
            }
        }

        internal static void Shutdown()
        {
            SetDifficultyEnabled(false);
            foreach (var presentation in
                KnownPresentations.ToArray())
            {
                if (presentation != null)
                {
                    Destroy(presentation);
                }
            }

            KnownPresentations.Clear();
        }

        private void Register()
        {
            if (!KnownPresentations.Contains(this))
            {
                KnownPresentations.Add(this);
            }

            enabled =
                applicationEnabled &&
                BloodyBattleDifficulty.IsEnabled;
        }

        private BarBinding CreateBinding(
            Image bar,
            Health health,
            TMP_Text labelSource)
        {
            if (bar == null || health == null)
            {
                return null;
            }

            var profile =
                BossHealthPhaseRules.Resolve(health);
            if (profile == null)
            {
                return null;
            }

            Plugin.DebugLog(
                "3BMod boss phase HUD resolved: " +
                $"boss={health.GetInstanceID()}, " +
                $"component={profile.ComponentType.Name}, " +
                $"source={profile.Evidence}, " +
                $"thresholds={string.Join(
                    ",",
                    profile.Thresholds.Select(
                        value => value.ToString("F4")))}.");
            return new BarBinding(
                bar,
                health,
                profile,
                labelSource);
        }

        private void RebuildPresentation()
        {
            ClearMarkers();
            if (!applicationEnabled ||
                !BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            BuildMarkers(firstBar);
            BuildMarkers(secondBar);
            ApplyHealth(firstBar);
            ApplyHealth(secondBar);
        }

        private void LateUpdate()
        {
            if (!applicationEnabled ||
                !BloodyBattleDifficulty.IsEnabled)
            {
                ClearPresentation();
                enabled = false;
                return;
            }

            if (firstBar != null &&
                firstBar.Markers == null)
            {
                BuildMarkers(firstBar);
            }

            if (secondBar != null &&
                secondBar.Markers == null)
            {
                BuildMarkers(secondBar);
            }

            ApplyHealth(firstBar);
            ApplyHealth(secondBar);
        }

        private void OnDestroy()
        {
            ClearMarkers(firstBar);
            ClearMarkers(secondBar);
            KnownPresentations.Remove(this);
        }

        private static void ApplyHealth(
            BarBinding binding)
        {
            if (binding == null ||
                binding.Bar == null ||
                binding.Health == null ||
                binding.Health.HP < 0f ||
                binding.Health.totalHP <= 0f)
            {
                return;
            }

            var normalized =
                Mathf.Clamp01(
                    binding.Bar.fillAmount);
            var hasAilment =
                binding.Health.IsPoisoned ||
                binding.Health.IsIced;
            if (!hasAilment)
            {
                binding.Bar.color = Color.red;
            }

            if (binding.Markers != null)
            {
                if (binding.Markers.BandRoot != null)
                {
                    binding.Markers.BandRoot.SetActive(
                        !hasAilment);
                }

                UpdateMarkerGeometry(
                    binding.Markers,
                    normalized);
            }
        }

        private void BuildMarkers(
            BarBinding binding)
        {
            if (binding == null ||
                binding.Bar == null ||
                binding.Profile == null ||
                binding.Markers != null)
            {
                return;
            }

            var barRect =
                binding.Bar.rectTransform;
            var presentationParent =
                barRect.parent as RectTransform ??
                barRect;
            var bandRoot = new GameObject(
                MarkerRootName + " Color Bands",
                typeof(RectTransform));
            bandRoot.hideFlags = HideFlags.DontSave;
            var bandRootRect =
                bandRoot.GetComponent<RectTransform>();
            bandRootRect.SetParent(
                presentationParent,
                false);
            StretchToParent(bandRootRect);
            bandRootRect.SetSiblingIndex(
                Mathf.Min(
                    barRect.GetSiblingIndex() + 1,
                    presentationParent.childCount - 1));

            var clipObject = new GameObject(
                MarkerRootName + " Fill Clip",
                typeof(RectTransform),
                typeof(RectMask2D));
            clipObject.hideFlags = HideFlags.DontSave;
            var clipRect =
                clipObject.GetComponent<RectTransform>();
            clipRect.SetParent(bandRootRect, false);
            clipRect.anchorMin = Vector2.zero;
            clipRect.anchorMax = Vector2.one;
            clipRect.offsetMin = Vector2.zero;
            clipRect.offsetMax = Vector2.zero;

            var bandCanvas = new GameObject(
                MarkerRootName + " Band Canvas",
                typeof(RectTransform));
            bandCanvas.hideFlags = HideFlags.DontSave;
            var bandCanvasRect =
                bandCanvas.GetComponent<RectTransform>();
            bandCanvasRect.SetParent(clipRect, false);
            bandCanvasRect.anchorMin =
                new Vector2(0f, 0f);
            bandCanvasRect.anchorMax =
                new Vector2(0f, 1f);
            bandCanvasRect.pivot =
                new Vector2(0f, 0.5f);
            bandCanvasRect.anchoredPosition =
                Vector2.zero;
            bandCanvasRect.sizeDelta =
                new Vector2(1f, 0f);

            var thresholdCount =
                binding.Profile.Thresholds.Count;
            var stageCount = thresholdCount + 1;
            foreach (var band in
                BossHealthPhaseRules.ResolveStageBands(
                    binding.Profile.Thresholds))
            {
                CreateStageBand(
                    bandCanvasRect,
                    binding.Bar,
                    band.LowerBound,
                    band.UpperBound,
                    band.Stage,
                    stageCount);
            }

            var markerRoot = new GameObject(
                MarkerRootName,
                typeof(RectTransform));
            markerRoot.hideFlags = HideFlags.DontSave;
            var rootRect =
                markerRoot.GetComponent<RectTransform>();
            rootRect.SetParent(
                presentationParent,
                false);
            StretchToParent(rootRect);
            rootRect.SetAsLastSibling();

            var markers = new List<MarkerImages>();
            var labels = new List<TextMeshProUGUI>();
            foreach (var threshold in
                binding.Profile.Thresholds)
            {
                var outline = CreateMarkerImage(
                    rootRect,
                    threshold,
                    new Color(
                        0.12f,
                        0f,
                        0f,
                        0.96f),
                    "outline");
                var core = CreateMarkerImage(
                    rootRect,
                    threshold,
                    new Color(
                        1f,
                        0.88f,
                        0.72f,
                        0.98f),
                    "core");
                markers.Add(new MarkerImages(
                    outline,
                    core));
                labels.Add(CreateMarkerLabel(
                    rootRect,
                    threshold,
                    binding.LabelSource));
            }

            binding.Markers = new MarkerSet(
                bandRoot,
                bandRootRect,
                clipRect,
                bandCanvasRect,
                markerRoot,
                rootRect,
                markers,
                labels);
            UpdateMarkerGeometry(
                binding.Markers,
                Mathf.Clamp01(
                    binding.Bar.fillAmount));
        }

        private static void StretchToParent(
            RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void CreateStageBand(
            RectTransform parent,
            Image sourceBar,
            float lowerBound,
            float upperBound,
            int stage,
            int stageCount)
        {
            var gameObject = new GameObject(
                $"{MarkerRootName} Stage {stage + 1}",
                typeof(RectTransform),
                typeof(Image));
            gameObject.hideFlags = HideFlags.DontSave;
            var rect =
                gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin =
                new Vector2(lowerBound, 0f);
            rect.anchorMax =
                new Vector2(upperBound, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image =
                gameObject.GetComponent<Image>();
            image.sprite = sourceBar.sprite;
            image.material = sourceBar.material;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            var stageColor =
                BossHealthPhaseRules.ResolveStageColor(
                    stage,
                    stageCount);
            stageColor.a = 0.82f;
            image.color = stageColor;
            image.raycastTarget = false;
            image.maskable = true;
        }

        private static Image CreateMarkerImage(
            RectTransform parent,
            float threshold,
            Color color,
            string label)
        {
            var gameObject = new GameObject(
                $"{MarkerRootName} {label} " +
                $"{Mathf.RoundToInt(threshold * 100f)}",
                typeof(RectTransform),
                typeof(Image));
            gameObject.hideFlags = HideFlags.DontSave;
            var rect =
                gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin =
                new Vector2(threshold, 0f);
            rect.anchorMax =
                new Vector2(threshold, 1f);
            rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta =
                new Vector2(3f, 4f);

            var image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.maskable = false;
            return image;
        }

        private static TextMeshProUGUI CreateMarkerLabel(
            RectTransform parent,
            float threshold,
            TMP_Text source)
        {
            var gameObject = new GameObject(
                $"{MarkerRootName} Label " +
                $"{Mathf.RoundToInt(threshold * 100f)}",
                typeof(RectTransform),
                typeof(TextMeshProUGUI));
            gameObject.hideFlags = HideFlags.DontSave;
            var rect =
                gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin =
                new Vector2(threshold, 0.5f);
            rect.anchorMax =
                new Vector2(threshold, 0.5f);
            rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta =
                new Vector2(58f, 20f);

            var label =
                gameObject.GetComponent<TextMeshProUGUI>();
            if (source != null)
            {
                label.font = source.font;
            }

            label.text =
                Mathf.RoundToInt(
                    threshold * 100f) +
                "%";
            label.fontSize = 16f;
            label.enableWordWrapping = false;
            label.alignment =
                TextAlignmentOptions.Center;
            label.color =
                new Color(
                    1f,
                    0.95f,
                    0.86f,
                    1f);
            label.outlineColor =
                new Color32(
                    35,
                    0,
                    0,
                    255);
            label.outlineWidth = 0.18f;
            label.raycastTarget = false;
            label.maskable = false;
            return label;
        }

        private static void UpdateMarkerGeometry(
            MarkerSet markers,
            float normalizedHealth)
        {
            if (markers == null ||
                markers.RootRect == null)
            {
                return;
            }

            markers.RootRect.SetAsLastSibling();
            var barWidth =
                Mathf.Max(
                    markers.RootRect.rect.width,
                    1f);
            if (markers.BandCanvasRect != null)
            {
                markers.BandCanvasRect.sizeDelta =
                    new Vector2(barWidth, 0f);
            }

            if (markers.MaskRect != null)
            {
                markers.MaskRect.anchorMin =
                    Vector2.zero;
                markers.MaskRect.anchorMax =
                    new Vector2(
                        Mathf.Clamp01(
                            normalizedHealth),
                        1f);
                markers.MaskRect.offsetMin =
                    Vector2.zero;
                markers.MaskRect.offsetMax =
                    Vector2.zero;
            }

            var barHeight =
                Mathf.Max(
                    markers.RootRect.rect.height,
                    1f);
            var coreWidth =
                Mathf.Clamp(
                    barHeight * 0.09f,
                    2f,
                    4f);
            var outlineWidth =
                coreWidth + 2f;
            foreach (var marker in markers.Images)
            {
                if (marker.Outline != null)
                {
                    marker.Outline.rectTransform.sizeDelta =
                        new Vector2(
                            outlineWidth,
                            4f);
                }

                if (marker.Core != null)
                {
                    marker.Core.rectTransform.sizeDelta =
                        new Vector2(
                            coreWidth,
                            4f);
                }
            }

            foreach (var label in markers.Labels)
            {
                if (label == null)
                {
                    continue;
                }

                label.fontSize =
                    Mathf.Clamp(
                        barHeight * 0.52f,
                        14f,
                        20f);
                label.rectTransform.sizeDelta =
                    new Vector2(
                        58f,
                        Mathf.Clamp(
                            barHeight * 0.72f,
                            18f,
                            26f));
            }
        }

        private void ClearPresentation()
        {
            ClearMarkers(firstBar);
            ClearMarkers(secondBar);
            RestoreNativeColor(firstBar);
            RestoreNativeColor(secondBar);
        }

        private static void RestoreNativeColor(
            BarBinding binding)
        {
            if (binding == null ||
                binding.Bar == null ||
                binding.Health == null ||
                binding.Health.IsPoisoned ||
                binding.Health.IsIced)
            {
                return;
            }

            binding.Bar.color = Color.red;
        }

        private void ClearMarkers()
        {
            ClearMarkers(firstBar);
            ClearMarkers(secondBar);
        }

        private static void ClearMarkers(
            BarBinding binding)
        {
            if (binding == null ||
                binding.Markers == null)
            {
                return;
            }

            if (binding.Markers.Root != null)
            {
                Destroy(binding.Markers.Root);
            }

            if (binding.Markers.BandRoot != null)
            {
                Destroy(binding.Markers.BandRoot);
            }

            binding.Markers = null;
        }

        private sealed class BarBinding
        {
            internal BarBinding(
                Image bar,
                Health health,
                BossHealthPhaseProfile profile,
                TMP_Text labelSource)
            {
                Bar = bar;
                Health = health;
                Profile = profile;
                LabelSource = labelSource;
            }

            internal Image Bar { get; private set; }

            internal Health Health { get; private set; }

            internal BossHealthPhaseProfile Profile
            {
                get;
                private set;
            }

            internal TMP_Text LabelSource
            {
                get;
                private set;
            }

            internal MarkerSet Markers { get; set; }
        }

        private sealed class MarkerSet
        {
            internal MarkerSet(
                GameObject bandRoot,
                RectTransform bandRootRect,
                RectTransform maskRect,
                RectTransform bandCanvasRect,
                GameObject root,
                RectTransform rootRect,
                IReadOnlyList<MarkerImages> images,
                IReadOnlyList<TextMeshProUGUI> labels)
            {
                BandRoot = bandRoot;
                BandRootRect = bandRootRect;
                MaskRect = maskRect;
                BandCanvasRect = bandCanvasRect;
                Root = root;
                RootRect = rootRect;
                Images = images;
                Labels = labels;
            }

            internal GameObject BandRoot { get; private set; }

            internal RectTransform BandRootRect
            {
                get;
                private set;
            }

            internal RectTransform MaskRect { get; private set; }

            internal RectTransform BandCanvasRect
            {
                get;
                private set;
            }

            internal GameObject Root { get; private set; }

            internal RectTransform RootRect { get; private set; }

            internal IReadOnlyList<MarkerImages> Images
            {
                get;
                private set;
            }

            internal IReadOnlyList<TextMeshProUGUI> Labels
            {
                get;
                private set;
            }
        }

        private sealed class MarkerImages
        {
            internal MarkerImages(
                Image outline,
                Image core)
            {
                Outline = outline;
                Core = core;
            }

            internal Image Outline { get; private set; }

            internal Image Core { get; private set; }
        }
    }

    [HarmonyPatch(typeof(UIBossHUD), nameof(UIBossHUD.Play))]
    internal static class BossHealthPhaseSingleHudPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Health boss)
        {
            BossHealthPhaseHud.Bind(
                UIBossHUD.Instance,
                boss);
        }
    }

    [HarmonyPatch(
        typeof(DoubleUIBossHUD),
        nameof(DoubleUIBossHUD.Play))]
    internal static class BossHealthPhaseDoubleHudPatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            Health boss1,
            string name1,
            Health boss2,
            string name2)
        {
            BossHealthPhaseHud.Bind(
                DoubleUIBossHUD.Instance,
                boss1,
                boss2);
        }
    }
}
