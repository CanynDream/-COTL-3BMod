using HarmonyLib;
using Lamb.UI;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BloodyBattleBalance.GameModes
{
    [HarmonyPatch(
        typeof(UIDifficultySelectorOverlayController),
        "OnShowStarted")]
    internal static class BloodyBattleDifficultySelectorPatch
    {
        private const string ButtonObjectName =
            "3BMod Bloody Battle Difficulty";

        private static readonly AccessTools.FieldRef<
            UIDifficultySelectorOverlayController,
            MMButton> ExtraHardButton =
                AccessTools.FieldRefAccess<
                    UIDifficultySelectorOverlayController,
                    MMButton>("_extraHardButton");

        private static readonly AccessTools.FieldRef<
            UIDifficultySelectorOverlayController,
            TextMeshProUGUI> DescriptionText =
                AccessTools.FieldRefAccess<
                    UIDifficultySelectorOverlayController,
                    TextMeshProUGUI>("_difficutlyDescriptionText");

        [HarmonyPostfix]
        private static void Postfix(
            UIDifficultySelectorOverlayController __instance)
        {
            if (__instance == null)
            {
                return;
            }

            var extraHard = ExtraHardButton(__instance);
            if (extraHard == null)
            {
                return;
            }

            var existing = extraHard.transform.parent.Find(ButtonObjectName);
            if (existing != null)
            {
                return;
            }

            var clone = UnityEngine.Object.Instantiate(
                extraHard.gameObject,
                extraHard.transform.parent,
                false);
            clone.name = ButtonObjectName;
            clone.transform.SetSiblingIndex(
                extraHard.transform.GetSiblingIndex() + 1);

            foreach (var component in
                     clone.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                {
                    continue;
                }

                var typeName = component.GetType().FullName ?? string.Empty;
                if (typeName == "I2.Loc.Localize" ||
                    typeName.StartsWith(
                        "I2.Loc.LocalizeTarget",
                        StringComparison.Ordinal))
                {
                    if (component is Behaviour behaviour)
                    {
                        behaviour.enabled = false;
                    }

                    UnityEngine.Object.Destroy(component);
                }
            }

            var button = clone.GetComponent<MMButton>();
            if (button == null)
            {
                Plugin.Log?.LogWarning(
                    "3BMod cloned difficulty button has no MMButton.");
                UnityEngine.Object.Destroy(clone);
                return;
            }

            button.Confirmable = true;
            button.interactable = true;
            button.OnSelected = () =>
                UpdateDescription(__instance);
            button.OnDeselected = null;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(
                () => SelectDifficulty(__instance));

            ConfigureNavigation(
                extraHard,
                button);

            var label = clone.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text =
                    BloodyBattleDifficulty.GetDisplayName();
            }

            PositionClone(
                extraHard,
                button);
            Plugin.Log?.LogInfo(
                "3BMod added the Bloody Battle difficulty button " +
                "(Extra Hard artwork reused).");
        }

        private static void ConfigureNavigation(
            MMButton extraHard,
            MMButton newButton)
        {
            var extraNavigation = extraHard.navigation;
            var previousDown = extraNavigation.selectOnDown;

            extraNavigation.selectOnDown = newButton;
            extraHard.navigation = extraNavigation;

            var navigation = extraNavigation;
            navigation.selectOnUp = extraHard;
            navigation.selectOnDown = previousDown;
            newButton.navigation = navigation;

            if (previousDown != null)
            {
                var following = previousDown.navigation;
                following.selectOnUp = newButton;
                previousDown.navigation = following;
            }
        }

        private static void PositionClone(
            MMButton reference,
            MMButton clone)
        {
            if (!(reference.transform is RectTransform referenceRect) ||
                !(clone.transform is RectTransform cloneRect))
            {
                return;
            }

            cloneRect.anchorMin = referenceRect.anchorMin;
            cloneRect.anchorMax = referenceRect.anchorMax;
            cloneRect.pivot = referenceRect.pivot;
            cloneRect.sizeDelta = referenceRect.sizeDelta;
            cloneRect.localScale = referenceRect.localScale;

            var parent = referenceRect.parent;
            if (parent.GetComponent<LayoutGroup>() != null)
            {
                if (parent is RectTransform parentRect)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(
                        parentRect);
                }
                return;
            }

            var referenceIndex =
                referenceRect.GetSiblingIndex();
            var previous =
                referenceIndex > 0
                    ? parent.GetChild(referenceIndex - 1)
                        as RectTransform
                    : null;
            var step = previous != null
                ? referenceRect.anchoredPosition -
                  previous.anchoredPosition
                : Vector2.zero;
            cloneRect.anchoredPosition =
                referenceRect.anchoredPosition + step;
        }

        private static void SelectDifficulty(
            UIDifficultySelectorOverlayController instance)
        {
            instance.OnDifficultySelected?.Invoke(
                BloodyBattleDifficulty.SavedIndex);
            instance.Hide(false);
        }

        private static void UpdateDescription(
            UIDifficultySelectorOverlayController instance)
        {
            var text = DescriptionText(instance);
            if (text != null)
            {
                text.text =
                    BloodyBattleDifficulty.GetDescription();
            }
        }
    }
}
