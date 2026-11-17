using HarmonyLib;
using Lamb.UI;
using Lamb.UI.Menus.PlayerMenu;
using src.Extensions;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomCollectionMenus : MonoBehaviour
    {
        private static readonly Color AcquiredColor =
            new Color(0.52f, 1f, 0.56f);

        private PlayerFarming player;
        private UITarotCardsMenuController tarotMenu;
        private UIRelicMenuController relicMenu;
        private UIPauseDetailsMenuController detailsMenu;
        private float gameplayInputBlockedUntil;

        internal bool IsOpen =>
            IsAlive(tarotMenu) ||
            IsAlive(relicMenu) ||
            IsAlive(detailsMenu);

        internal bool ShouldBlockGameplayInput =>
            IsOpen ||
            UIMenuBase.ActiveMenus.Count > 0 ||
            Time.unscaledTime < gameplayInputBlockedUntil;

        internal void Initialize(PlayerFarming owner)
        {
            player = owner;
        }

        internal static void UnlockAllCollections(DataManager testData)
        {
            if (testData == null)
            {
                Debug.LogError(
                    "3BMod could not unlock the test-room collections: " +
                    "DataManager is unavailable.");
                return;
            }

            testData.PlayerFoundTrinkets.Clear();
            if (DataManager.AllTrinkets != null)
            {
                foreach (var card in DataManager.AllTrinkets)
                {
                    if (!testData.PlayerFoundTrinkets.Contains(card))
                    {
                        testData.PlayerFoundTrinkets.Add(card);
                    }
                }
            }

            testData.PlayerFoundRelics.Clear();
            var relicData = EquipmentManager.RelicData;
            if (relicData != null)
            {
                foreach (var relic in relicData)
                {
                    if (relic == null ||
                        relic.RelicType == RelicType.None ||
                        testData.PlayerFoundRelics.Contains(relic.RelicType))
                    {
                        continue;
                    }

                    testData.PlayerFoundRelics.Add(relic.RelicType);
                }
            }

            testData.CanFindTarotCards = true;
            testData.CanUnlockRelics = true;
            testData.UnlockedCoopRelicsAndTarots = true;
            testData.UnlockedCoopTarots = true;
            testData.UnlockedCoopRelics = true;
            testData.UnlockedCorruptedRelicsAndTarots = true;

            Plugin.DebugLog(
                "3BMod unlocked the complete test-room collections; " +
                $"tarots={testData.PlayerFoundTrinkets.Count}, " +
                $"relics={testData.PlayerFoundRelics.Count}.");
        }

        internal bool OpenTarotCatalog()
        {
            if (!CanOpenCatalog("tarot"))
            {
                return false;
            }

            var template = UIManager.Instance?.TarotCardsMenuTemplate;
            if (template == null)
            {
                Debug.LogError(
                    "3BMod could not open the tarot catalog: " +
                    "UIManager.TarotCardsMenuTemplate is unavailable.");
                return false;
            }

            UITarotCardsMenuController menu = null;
            try
            {
                menu = template.Instantiate<UITarotCardsMenuController>();
                if (menu == null)
                {
                    Debug.LogError(
                        "3BMod could not instantiate the tarot catalog.");
                    return false;
                }

                tarotMenu = menu;
                menu.OnHidden += () => OnTarotMenuHidden(menu);

                // Empty show data opens the complete collection without
                // unlocking or featuring a specific card.
                menu.Show(
                    Array.Empty<TarotCards.Card>(),
                    true);

                var items = AccessTools
                    .Field(
                        typeof(UITarotCardsMenuController),
                        "_items")
                    ?.GetValue(menu) as List<TarotCardItem_Unlocked>;
                if (items == null)
                {
                    Debug.LogError(
                        "3BMod could not resolve the tarot catalog items.");
                    return true;
                }

                foreach (var item in items)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    var cardType = item.Type;
                    BindSelectable(
                        item.Selectable,
                        () => AcquireTarotCard(cardType, item));
                }

                Plugin.DebugLog(
                    $"3BMod opened the tarot catalog with {items.Count} " +
                    "clickable entries.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"3BMod failed to open the tarot catalog: {exception}");
                if (menu != null)
                {
                    tarotMenu = null;
                    Destroy(menu.gameObject);
                }

                return false;
            }
        }

        internal bool OpenRelicCatalog()
        {
            if (!CanOpenCatalog("relic"))
            {
                return false;
            }

            var template = UIManager.Instance?.RelicMenuTemplate;
            if (template == null)
            {
                Debug.LogError(
                    "3BMod could not open the relic catalog: " +
                    "UIManager.RelicMenuTemplate is unavailable.");
                return false;
            }

            UIRelicMenuController menu = null;
            try
            {
                menu = template.Instantiate<UIRelicMenuController>();
                if (menu == null)
                {
                    Debug.LogError(
                        "3BMod could not instantiate the relic catalog.");
                    return false;
                }

                relicMenu = menu;
                menu.OnHidden += () => OnRelicMenuHidden(menu);

                // An empty list opens the full collection with native default
                // navigation instead of a single-item unlock presentation.
                menu.Show(new List<RelicData>(), true);

                var items = AccessTools
                    .Field(typeof(UIRelicMenuController), "_items")
                    ?.GetValue(menu) as List<src.UI.Items.RelicItem>;
                if (items == null)
                {
                    Debug.LogError(
                        "3BMod could not resolve the relic catalog items.");
                    return true;
                }

                foreach (var item in items)
                {
                    if (item == null || item.Data == null)
                    {
                        continue;
                    }

                    var relicData = item.Data;
                    BindSelectable(
                        item.Selectable,
                        () => AcquireRelic(relicData, item));
                }

                Plugin.DebugLog(
                    $"3BMod opened the relic catalog with {items.Count} " +
                    "clickable entries.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"3BMod failed to open the relic catalog: {exception}");
                if (menu != null)
                {
                    relicMenu = null;
                    Destroy(menu.gameObject);
                }

                return false;
            }
        }

        internal bool OpenCurrentTarotDetails()
        {
            if (!TestRoomController.IsInTestRoom ||
                ShouldBlockGameplayInput)
            {
                return false;
            }

            var target = ResolvePlayer();
            var uiManager = UIManager.Instance;
            if (target == null || uiManager == null)
            {
                Debug.LogError(
                    "3BMod could not open the native player details menu: " +
                    $"player={(target != null)}, " +
                    $"uiManager={(uiManager != null)}.");
                return false;
            }

            var tarotCount = target.RunTrinkets?.Count ?? 0;
            uiManager.ShowDetailsMenu(target);
            BlockGameplayInputBriefly();

            if (UIManager.GetActiveMenu(
                    out UIPauseDetailsMenuController menu) &&
                menu != null)
            {
                detailsMenu = menu;
                menu.OnHidden += () => OnDetailsMenuHidden(menu);
            }

            Plugin.DebugLog(
                "3BMod opened the native player details menu; " +
                $"activeTarots={tarotCount}.");
            return true;
        }

        internal int DestroyAllTarotCards()
        {
            var count = 0;
            if (PlayerFarming.players != null)
            {
                foreach (var ownedPlayer in PlayerFarming.players)
                {
                    if (ownedPlayer?.RunTrinkets != null)
                    {
                        count += ownedPlayer.RunTrinkets.Count;
                    }
                }
            }

            TrinketManager.RemoveAllTrinkets();
            Plugin.DebugLog(
                $"3BMod removed all owned tarot cards; count={count}.");
            return count;
        }

        private bool CanOpenCatalog(string catalogName)
        {
            if (!TestRoomController.IsInTestRoom)
            {
                return false;
            }

            if (ShouldBlockGameplayInput)
            {
                Plugin.DebugLog(
                    $"3BMod ignored the {catalogName} catalog shortcut " +
                    "while a collection menu is active.");
                return false;
            }

            return true;
        }

        private void BindSelectable(
            MMSelectable selectable,
            Action acquireAction)
        {
            if (selectable == null)
            {
                return;
            }

            selectable.interactable = true;
            selectable.Confirmable = true;
            selectable.OnConfirm += () => acquireAction();

            var trigger = selectable.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = selectable.gameObject.AddComponent<EventTrigger>();
            }

            var entry = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerClick
            };
            entry.callback.AddListener(eventData =>
            {
                var pointerData = eventData as PointerEventData;
                if (pointerData == null ||
                    pointerData.button == PointerEventData.InputButton.Left)
                {
                    acquireAction();
                }
            });
            trigger.triggers.Add(entry);
        }

        private void AcquireTarotCard(
            TarotCards.Card cardType,
            TarotCardItem_Unlocked item)
        {
            var target = ResolvePlayer();
            if (target == null)
            {
                Debug.LogError(
                    $"3BMod could not acquire tarot {cardType}: " +
                    "PlayerFarming is unavailable.");
                return;
            }

            TarotCards.UnlockTrinket(cardType);
            TrinketManager.AddTrinket(
                new TarotCards.TarotCard(cardType, 0),
                target);

            item?.Configure(cardType);
            ShowAcquiredFeedback($"塔罗牌已获取：{cardType}");
            Plugin.DebugLog(
                $"3BMod acquired and equipped tarot {cardType}; " +
                $"active={CountTarotCard(target, cardType)}.");
        }

        private void AcquireRelic(
            RelicData relicData,
            src.UI.Items.RelicItem item)
        {
            var target = ResolvePlayer();
            if (target == null || target.playerRelic == null)
            {
                Debug.LogError(
                    "3BMod could not acquire the selected relic: " +
                    "PlayerFarming or PlayerRelic is unavailable.");
                return;
            }

            DataManager.UnlockRelic(relicData.RelicType);
            target.playerRelic.EquipRelic(
                relicData,
                true,
                true);

            if (item != null)
            {
                item.Configure(relicData);
                if (item.Locked)
                {
                    StartCoroutine(item.DoUnlock());
                }
            }

            ShowAcquiredFeedback(
                $"圣物已装备：{relicData.RelicType}");
            Plugin.DebugLog(
                "3BMod unlocked and equipped relic " +
                $"{relicData.RelicType}.");
            RefreshNativeRelicHud("equip");
        }

        private PlayerFarming ResolvePlayer()
        {
            if (player != null)
            {
                return player;
            }

            player = PlayerFarming.Instance;
            return player;
        }

        private static int CountTarotCard(
            PlayerFarming target,
            TarotCards.Card cardType)
        {
            var count = 0;
            if (target?.RunTrinkets == null)
            {
                return count;
            }

            foreach (var card in target.RunTrinkets)
            {
                if (card != null && card.CardType == cardType)
                {
                    count++;
                }
            }

            return count;
        }

        private void ShowAcquiredFeedback(string message)
        {
            var position = player != null
                ? player.transform.position + Vector3.up * 2.6f
                : Vector3.zero;

            UITextPopUp.Create(
                message,
                AcquiredColor,
                position,
                Vector3.up * 0.8f,
                null);
        }

        private void OnTarotMenuHidden(
            UITarotCardsMenuController menu)
        {
            if (tarotMenu == menu)
            {
                tarotMenu = null;
            }

            BlockGameplayInputBriefly();
            RestoreGameplayHud("tarot catalog");
        }

        private void OnRelicMenuHidden(
            UIRelicMenuController menu)
        {
            if (relicMenu == menu)
            {
                relicMenu = null;
            }

            BlockGameplayInputBriefly();
            RestoreGameplayHud("relic catalog");
            RefreshNativeRelicHud("relic catalog close");
        }

        private void OnDetailsMenuHidden(
            UIPauseDetailsMenuController menu)
        {
            if (detailsMenu == menu)
            {
                detailsMenu = null;
            }

            BlockGameplayInputBriefly();
            RestoreGameplayHud("player details");
        }

        private void RestoreGameplayHud(string source)
        {
            var hud = HUD_Manager.Instance;
            if (hud == null || !hud.Hidden)
            {
                return;
            }

            hud.Show(0, true);
            Plugin.DebugLog(
                $"3BMod restored the native gameplay HUD after {source}.");
        }

        private void RefreshNativeRelicHud(string source)
        {
            var target = ResolvePlayer();
            var currentRelic = target?.playerRelic?.CurrentRelic;
            if (target == null || currentRelic == null)
            {
                return;
            }

            CurrentRelic relicHud = null;
            foreach (var candidate in Resources.FindObjectsOfTypeAll<CurrentRelic>())
            {
                if (candidate == null ||
                    !candidate.gameObject.scene.IsValid())
                {
                    continue;
                }

                relicHud = candidate;
                if (candidate.playerFarming == target)
                {
                    break;
                }
            }

            if (relicHud == null)
            {
                Debug.LogWarning(
                    "3BMod could not refresh the native relic HUD: " +
                    "CurrentRelic is unavailable.");
                return;
            }

            var wasActive = relicHud.gameObject.activeInHierarchy;
            ActivateHierarchy(relicHud.transform);
            relicHud.Init(target);
            relicHud.transition?.MoveBackInFunction();
            if (relicHud.icon != null)
            {
                relicHud.icon.enabled = true;
            }

            Plugin.DebugLog(
                $"3BMod refreshed the native relic HUD after {source}; " +
                $"relic={currentRelic.RelicType}, " +
                $"wasActive={wasActive}, " +
                $"activeSelf={relicHud.gameObject.activeSelf}, " +
                $"active={relicHud.gameObject.activeInHierarchy}, " +
                $"scale={relicHud.transform.localScale}, " +
                $"transitionHidden={relicHud.transition?.Hidden}.");
        }

        private static void ActivateHierarchy(Transform target)
        {
            var current = target;
            while (current != null)
            {
                if (!current.gameObject.activeSelf)
                {
                    current.gameObject.SetActive(true);
                }

                current = current.parent;
            }
        }

        private void BlockGameplayInputBriefly()
        {
            gameplayInputBlockedUntil = Mathf.Max(
                gameplayInputBlockedUntil,
                Time.unscaledTime + 0.25f);
        }

        private static bool IsAlive(UnityEngine.Object target)
        {
            return target != null;
        }

        private void OnDestroy()
        {
            if (tarotMenu != null)
            {
                var menu = tarotMenu;
                tarotMenu = null;
                Destroy(menu.gameObject);
            }

            if (relicMenu != null)
            {
                var menu = relicMenu;
                relicMenu = null;
                Destroy(menu.gameObject);
            }

            if (detailsMenu != null)
            {
                var menu = detailsMenu;
                detailsMenu = null;
                menu.Hide(true);
            }

            player = null;
        }
    }
}
