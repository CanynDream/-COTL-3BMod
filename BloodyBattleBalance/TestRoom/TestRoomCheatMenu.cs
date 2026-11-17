using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomCheatMenu : MonoBehaviour
    {
        private const string PopupResourcePath = "Prefabs/UI/UI Text PopUp";
        private static readonly Color MenuBackground =
            new Color(0.035f, 0.03f, 0.055f, 0.84f);
        private static readonly Color EnabledColor =
            new Color(1f, 0.72f, 0.24f);
        private static readonly Color DisabledColor =
            new Color(0.67f, 0.65f, 0.7f);

        private static TestRoomCheatMenu instance;
        private static bool alwaysCriticalEnabled;

        private PlayerFarming player;
        private TestStationaryAttackDummy meleeDummy;
        private EnemyTurrret rangedTurret;
        private TestRoomAiGoatController aiGoat;
        private TestRoomController roomController;
        private TestRoomCollectionMenus collectionMenus;
        private GameObject menuRoot;
        private UITextPopUp menuTextTemplate;
        private TextMeshProUGUI menuText;
        private MMButton objectToggleButton;
        private Image objectToggleImage;
        private TextMeshProUGUI objectToggleLabel;
        private bool initialized;
        private bool formalGame;
        private bool meleeMovementEnabled;
        private bool meleeAttackEnabled;
        private bool turretAttackEnabled;
        private bool lastAiGoatActive;
        private bool lastAiGoatBusy;
        private string lastAiGoatDecision;

        internal static bool ShouldForceCriticalHit =>
            alwaysCriticalEnabled &&
            GameModes.BloodyBattleDifficulty.IsEnabled &&
            instance != null &&
            instance.IsDebugContextActive;

        internal bool ShouldBlockGameplayInput =>
            collectionMenus != null &&
            collectionMenus.ShouldBlockGameplayInput;

        internal bool IsReady =>
            initialized && menuText != null;

        private bool IsDebugContextActive =>
            initialized &&
            (formalGame || TestRoomController.IsInTestRoom);

        internal void Initialize(
            PlayerFarming owner,
            TestStationaryAttackDummy melee,
            EnemyTurrret turret,
            TestRoomAiGoatController aiGoatController,
            TestRoomController controller)
        {
            InitializeInternal(
                owner,
                melee,
                turret,
                aiGoatController,
                controller,
                false);
        }

        internal void InitializeFormal(PlayerFarming owner)
        {
            InitializeInternal(
                owner,
                null,
                null,
                null,
                null,
                true);
        }

        private void InitializeInternal(
            PlayerFarming owner,
            TestStationaryAttackDummy melee,
            EnemyTurrret turret,
            TestRoomAiGoatController aiGoatController,
            TestRoomController controller,
            bool isFormalGame)
        {
            instance = this;
            player = owner;
            formalGame = isFormalGame;
            alwaysCriticalEnabled = false;
            meleeDummy = melee;
            meleeMovementEnabled = melee != null && melee.MovementEnabled;
            meleeAttackEnabled = melee != null && melee.AttackEnabled;
            rangedTurret = turret;
            turretAttackEnabled = turret != null && turret.enabled;
            aiGoat = aiGoatController;
            roomController = controller;

            var popupPrefab = Resources.Load<UITextPopUp>(PopupResourcePath);
            var canvas = GlobalCanvasReference.Instance;
            if (popupPrefab == null || canvas == null)
            {
                Plugin.Log?.LogError(
                    "[3B65.0] menu creation failed: " +
                    $"popupPrefab={(popupPrefab != null)}, " +
                    $"canvas={(canvas != null)}, " +
                    $"formal={formalGame}.");
                Debug.LogError(
                    "3BMod could not create the weapon test menu: " +
                    $"popupPrefab={(popupPrefab != null)}, canvas={(canvas != null)}.");
                return;
            }

            menuRoot = new GameObject(
                formalGame
                    ? "3BMod Bloody Battle Debug Menu"
                    : "3BMod Weapon Test Menu",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            menuRoot.transform.SetParent(canvas, false);
            menuRoot.transform.SetAsLastSibling();

            var rootRect = menuRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(36f, -170f);
            rootRect.sizeDelta = new Vector2(570f, 520f);
            rootRect.localScale = Vector3.one;

            var background = menuRoot.GetComponent<Image>();
            background.color = MenuBackground;
            background.raycastTarget = false;

            menuTextTemplate = Instantiate(popupPrefab, menuRoot.transform, false);
            menuTextTemplate.gameObject.name = "3BMod Weapon Test Menu Text";
            menuTextTemplate.enabled = false;

            var textRect = menuTextTemplate.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(0f, 72f);
            textRect.offsetMax = Vector2.zero;
            textRect.localScale = Vector3.one;

            menuText = menuTextTemplate.Text;
            menuText.alignment = TextAlignmentOptions.TopLeft;
            menuText.fontSize = 24f;
            menuText.margin = new Vector4(22f, 14f, 22f, 14f);
            menuText.color = Color.white;
            menuText.raycastTarget = false;

            if (!formalGame)
            {
                CreateObjectToggleButton();
            }

            if (menuTextTemplate.canvasGroup != null)
            {
                menuTextTemplate.canvasGroup.alpha = 1f;
                menuTextTemplate.canvasGroup.interactable = false;
                menuTextTemplate.canvasGroup.blocksRaycasts = false;
            }

            var collectionObject = new GameObject(
                "3BMod Test Room Collection Menus");
            collectionObject.transform.SetParent(transform, false);
            collectionMenus = collectionObject
                .AddComponent<TestRoomCollectionMenus>();
            collectionMenus.Initialize(owner);

            initialized = true;
            RefreshMenu();
            Plugin.Log?.LogInfo(
                "[3B65.0] menu created: " +
                $"formal={formalGame}, " +
                $"rootActive={menuRoot.activeInHierarchy}, " +
                $"text={(menuText.text ?? string.Empty).Replace("\n", " | ")}.");
            Plugin.DebugLog(
                "3BMod created the debug menu using the native " +
                "UI Text PopUp font and material.");
        }

        private void CreateObjectToggleButton()
        {
            var buttonObject = new GameObject(
                "3BMod Toggle Test Objects",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(MMButton));
            buttonObject.transform.SetParent(
                menuRoot.transform,
                false);
            buttonObject.transform.SetAsLastSibling();

            var buttonRect =
                buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 0f);
            buttonRect.anchorMax = new Vector2(1f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition =
                new Vector2(0f, 14f);
            buttonRect.sizeDelta = new Vector2(-44f, 46f);
            buttonRect.localScale = Vector3.one;

            objectToggleImage =
                buttonObject.GetComponent<Image>();
            objectToggleImage.raycastTarget = true;

            objectToggleButton =
                buttonObject.GetComponent<MMButton>();
            objectToggleButton.targetGraphic =
                objectToggleImage;
            objectToggleButton.Confirmable = true;
            objectToggleButton.onClick.AddListener(
                ToggleTestObjects);

            var labelObject = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(
                buttonObject.transform,
                false);
            var labelRect =
                labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(10f, 3f);
            labelRect.offsetMax = new Vector2(-10f, -3f);
            labelRect.localScale = Vector3.one;

            objectToggleLabel =
                labelObject.GetComponent<TextMeshProUGUI>();
            objectToggleLabel.font = menuText.font;
            objectToggleLabel.fontSharedMaterial =
                menuText.fontSharedMaterial;
            objectToggleLabel.fontSize = 22f;
            objectToggleLabel.alignment =
                TextAlignmentOptions.Center;
            objectToggleLabel.color = Color.white;
            objectToggleLabel.raycastTarget = false;
        }

        private void Update()
        {
            if (!initialized || formalGame || aiGoat == null)
            {
                return;
            }

            if (lastAiGoatActive == aiGoat.IsActive &&
                lastAiGoatBusy == aiGoat.IsBusy &&
                string.Equals(
                    lastAiGoatDecision,
                    aiGoat.DecisionLabel,
                    StringComparison.Ordinal))
            {
                return;
            }

            RefreshMenu();
        }

        internal void HandleInput()
        {
            if (!initialized ||
                !IsDebugContextActive)
            {
                return;
            }

            if (ShouldBlockGameplayInput)
            {
                return;
            }

            if (!formalGame &&
                Input.GetKeyDown(KeyCode.B))
            {
                ToggleBloodyBattleDifficulty();
                return;
            }

            if (!formalGame &&
                Input.GetKeyDown(KeyCode.I))
            {
                aiGoat?.Toggle();
                RefreshMenu();
                return;
            }

            if (!formalGame &&
                (Input.GetKeyDown(KeyCode.Alpha6) ||
                 Input.GetKeyDown(KeyCode.Keypad6)))
            {
                ToggleTestObjects();
                return;
            }

            if (formalGame)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) ||
                    Input.GetKeyDown(KeyCode.Keypad1))
                {
                    ToggleAlwaysCritical();
                }

                return;
            }

            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.N))
            {
                collectionMenus?.OpenTarotCatalog();
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                collectionMenus?.OpenRelicCatalog();
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                collectionMenus?.OpenCurrentTarotDetails();
            }

            if (Input.GetKeyDown(KeyCode.Alpha5) ||
                Input.GetKeyDown(KeyCode.Keypad5))
            {
                DestroyAllTarotCards();
            }

            if (Input.GetKeyDown(KeyCode.Alpha1) ||
                Input.GetKeyDown(KeyCode.Keypad1))
            {
                ToggleAlwaysCritical();
            }

            if (Input.GetKeyDown(KeyCode.Alpha2) ||
                Input.GetKeyDown(KeyCode.Keypad2))
            {
                ToggleMeleeMovement();
            }

            if (Input.GetKeyDown(KeyCode.Alpha3) ||
                Input.GetKeyDown(KeyCode.Keypad3))
            {
                ToggleMeleeAttack();
            }

            if (Input.GetKeyDown(KeyCode.Alpha4) ||
                Input.GetKeyDown(KeyCode.Keypad4))
            {
                ToggleTurretAttack();
            }
        }

        internal void ToggleBloodyBattleDifficulty()
        {
            if (!initialized || !TestRoomController.IsInTestRoom)
            {
                return;
            }

            var enabled = !GameModes.BloodyBattleDifficulty.IsEnabled;
            var target = enabled
                ? GameModes.BloodyBattleDifficulty.Value
                : DifficultyManager.Difficulty.ExtraHard;
            var difficulties =
                DifficultyManager.AllAvailableDifficulties();
            var targetIndex = Array.IndexOf(difficulties, target);
            if (targetIndex < 0)
            {
                Debug.LogError(
                    "[3B35.0] Could not resolve test-room difficulty: " +
                    $"target={target}.");
                return;
            }

            if (DataManager.Instance != null)
            {
                DataManager.Instance.MetaData.Difficulty = targetIndex;
            }

            DifficultyManager.ForceDifficulty(target);
            RefreshMenu();
            ShowToggleFeedback(
                enabled
                    ? "血战难度：开启"
                    : "血战难度：关闭（超级困难）",
                enabled ? EnabledColor : DisabledColor);
            Plugin.DebugLog(
                "[3B35.0] Test-room difficulty toggled: " +
                $"bloodyBattle={enabled}, " +
                $"difficulty={DifficultyManager.PrimaryDifficulty}, " +
                $"savedIndex={targetIndex}.");
        }

        internal void ToggleTestObjects()
        {
            if (!initialized ||
                roomController == null ||
                !roomController.CanToggleTestObjects)
            {
                return;
            }

            roomController.ToggleTestObjects();
            RefreshMenu();
            ShowToggleFeedback(
                roomController.TestObjectsVisible
                    ? "Object：显示"
                    : "Object：隐藏",
                roomController.TestObjectsVisible
                    ? EnabledColor
                    : DisabledColor);
        }

        private void DestroyAllTarotCards()
        {
            if (!initialized || !TestRoomController.IsInTestRoom)
            {
                return;
            }

            var removedCount = collectionMenus?.DestroyAllTarotCards() ?? 0;
            ShowToggleFeedback(
                $"已销毁塔罗牌：{removedCount}",
                EnabledColor);
        }

        internal void ToggleAlwaysCritical()
        {
            if (!IsDebugContextActive)
            {
                return;
            }

            alwaysCriticalEnabled = !alwaysCriticalEnabled;
            RefreshMenu();
            ShowToggleFeedback();
            Plugin.DebugLog(
                $"3BMod 100% critical toggle: " +
                $"enabled={alwaysCriticalEnabled}.");
        }

        internal void ToggleTurretAttack()
        {
            if (!initialized || !TestRoomController.IsInTestRoom)
            {
                return;
            }

            if (rangedTurret == null)
            {
                Debug.LogWarning(
                    "3BMod could not toggle the ranged training dummy: " +
                    "EnemyTurrret is unavailable.");
                return;
            }

            turretAttackEnabled = !turretAttackEnabled;
            SetTurretAttackEnabled(turretAttackEnabled);
            RefreshMenu();
            ShowToggleFeedback(
                turretAttackEnabled ? "炮塔攻击：开" : "炮塔攻击：关",
                turretAttackEnabled ? EnabledColor : DisabledColor);
            Plugin.DebugLog(
                $"3BMod ranged training dummy attack toggle: " +
                $"enabled={turretAttackEnabled}.");
        }

        internal void ToggleMeleeAttack()
        {
            if (!initialized || !TestRoomController.IsInTestRoom)
            {
                return;
            }

            if (meleeDummy == null)
            {
                Debug.LogWarning(
                    "3BMod could not toggle the melee training dummy: " +
                    "TestStationaryAttackDummy is unavailable.");
                return;
            }

            meleeDummy.SetAttackEnabled(!meleeAttackEnabled);
            meleeAttackEnabled = meleeDummy.AttackEnabled;
            RefreshMenu();
            ShowToggleFeedback(
                meleeAttackEnabled ? "近战假人攻击：开" : "近战假人攻击：关",
                meleeAttackEnabled ? EnabledColor : DisabledColor);
        }

        internal void ToggleMeleeMovement()
        {
            if (!initialized || !TestRoomController.IsInTestRoom)
            {
                return;
            }

            if (meleeDummy == null)
            {
                Debug.LogWarning(
                    "3BMod could not toggle melee training dummy movement: " +
                    "TestStationaryAttackDummy is unavailable.");
                return;
            }

            meleeDummy.SetMovementEnabled(!meleeMovementEnabled);
            meleeMovementEnabled = meleeDummy.MovementEnabled;
            RefreshMenu();
            ShowToggleFeedback(
                meleeMovementEnabled ? "近战假人移动：开" : "近战假人移动：关",
                meleeMovementEnabled ? EnabledColor : DisabledColor);
        }

        private void SetTurretAttackEnabled(bool enabled)
        {
            if (rangedTurret == null)
            {
                return;
            }

            if (enabled)
            {
                rangedTurret.enabled = true;
                rangedTurret.GetNewTarget();
                return;
            }

            rangedTurret.StopAllCoroutines();
            rangedTurret.enabled = false;
        }

        private void RefreshMenu()
        {
            if (menuText == null)
            {
                return;
            }

            var difficultyEnabled =
                GameModes.BloodyBattleDifficulty.IsEnabled;
            var difficultyStateColor = difficultyEnabled
                ? ColorUtility.ToHtmlStringRGB(EnabledColor)
                : ColorUtility.ToHtmlStringRGB(DisabledColor);
            var difficultyState = difficultyEnabled
                ? "开启"
                : "关闭 · 超级困难";
            var stateColor = alwaysCriticalEnabled &&
                difficultyEnabled
                ? ColorUtility.ToHtmlStringRGB(EnabledColor)
                : ColorUtility.ToHtmlStringRGB(DisabledColor);
            var state = !difficultyEnabled
                ? "不可用"
                : alwaysCriticalEnabled ? "开启" : "关闭";
            var movementStateColor = meleeMovementEnabled &&
                difficultyEnabled
                ? ColorUtility.ToHtmlStringRGB(EnabledColor)
                : ColorUtility.ToHtmlStringRGB(DisabledColor);
            var movementState = !difficultyEnabled || meleeDummy == null
                ? "不可用"
                : meleeMovementEnabled ? "开启" : "关闭";
            var meleeStateColor = meleeAttackEnabled &&
                difficultyEnabled
                ? ColorUtility.ToHtmlStringRGB(EnabledColor)
                : ColorUtility.ToHtmlStringRGB(DisabledColor);
            var meleeState = !difficultyEnabled || meleeDummy == null
                ? "不可用"
                : meleeAttackEnabled ? "开启" : "关闭";
            var turretStateColor = turretAttackEnabled &&
                difficultyEnabled
                ? ColorUtility.ToHtmlStringRGB(EnabledColor)
                : ColorUtility.ToHtmlStringRGB(DisabledColor);
            var turretState = !difficultyEnabled || rangedTurret == null
                ? "不可用"
                : turretAttackEnabled ? "开启" : "关闭";
            var aiGoatActive = aiGoat != null && aiGoat.IsActive;
            var aiGoatBusy = aiGoat != null && aiGoat.IsBusy;
            var aiGoatDecision = aiGoat != null
                ? aiGoat.DecisionLabel
                : string.Empty;
            lastAiGoatActive = aiGoatActive;
            lastAiGoatBusy = aiGoatBusy;
            lastAiGoatDecision = aiGoatDecision;
            var aiGoatStateColor = aiGoatActive
                ? ColorUtility.ToHtmlStringRGB(EnabledColor)
                : ColorUtility.ToHtmlStringRGB(DisabledColor);
            var aiGoatState = aiGoat == null
                ? "不可用"
                : aiGoatBusy
                    ? "处理中"
                    : aiGoatActive
                        ? "开启 · " + aiGoatDecision
                        : "关闭";
            var keyColor = ColorUtility.ToHtmlStringRGB(EnabledColor);

            if (formalGame)
            {
                menuText.text =
                    "<size=17><color=#E4D7B7>3BMOD / 血战调试</color></size>\n" +
                    "<size=22>血战功能    <color=#E4D7B7>开启</color></size>\n" +
                    "<size=23><color=#" + keyColor + ">[ 1 ]</color>  " +
                    "100% 暴击    <color=#" + stateColor + ">" +
                    state + "</color></size>\n" +
                    "<size=23><color=#" + keyColor + ">[ Enter ]</color>  " +
                    "spawn 控制台</size>\n" +
                    "<size=15><color=#9D98A3>" +
                    "Enter 打开控制台 · 测试房专属项目已隐藏" +
                    "</color></size>";
                return;
            }

            menuText.text =
                "<size=17><color=#E4D7B7>3BMOD / 武器试验</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ B ]</color>  " +
                "血战难度    <color=#" + difficultyStateColor + ">" +
                difficultyState + "</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ 1 ]</color>  " +
                "100% 暴击    <color=#" + stateColor + ">" + state +
                "</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ 2 ]</color>  " +
                "近战假人移动    <color=#" + movementStateColor + ">" +
                movementState + "</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ 3 ]</color>  " +
                "近战假人攻击    <color=#" + meleeStateColor + ">" +
                meleeState + "</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ 4 ]</color>  " +
                "炮塔攻击    <color=#" + turretStateColor + ">" +
                turretState + "</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ I ]</color>  " +
                "AI Goat    <color=#" + aiGoatStateColor + ">" +
                aiGoatState + "</color></size>\n" +
                "<size=23><color=#" + keyColor + ">[ N ]</color>  " +
                "塔罗牌图鉴</size>\n" +
                "<size=23><color=#" + keyColor + ">[ M ]</color>  " +
                "圣物图鉴</size>\n" +
                "<size=23><color=#" + keyColor + ">[ T ]</color>  " +
                "当前塔罗牌</size>\n" +
                "<size=23><color=#" + keyColor + ">[ 5 ]</color>  " +
                "销毁全部塔罗牌</size>\n" +
                "<size=15><color=#9D98A3>" +
                "B 切换难度 · 1 / 2 / 3 / 4 切换 · I AI Goat · N / M 图鉴" +
                "</color></size>";
            RefreshObjectToggleButton();
        }

        private void RefreshObjectToggleButton()
        {
            if (objectToggleButton == null ||
                objectToggleImage == null ||
                objectToggleLabel == null)
            {
                return;
            }

            var available =
                roomController != null &&
                roomController.CanToggleTestObjects;
            var visible =
                available &&
                roomController.TestObjectsVisible;
            objectToggleButton.interactable = available;
            objectToggleImage.color = available
                ? visible
                    ? new Color(0.14f, 0.28f, 0.19f, 0.96f)
                    : new Color(0.25f, 0.23f, 0.28f, 0.96f)
                : new Color(0.12f, 0.11f, 0.14f, 0.82f);
            objectToggleLabel.text =
                "<color=#F2C15A>[ 6 ]</color> 开关Object    " +
                (visible ? "显示中" : "已隐藏");
        }

        private void ShowToggleFeedback()
        {
            ShowToggleFeedback(
                alwaysCriticalEnabled ? "暴击：开" : "暴击：关",
                alwaysCriticalEnabled ? EnabledColor : DisabledColor);
        }

        private void ShowToggleFeedback(string message, Color color)
        {
            var position = player != null
                ? player.transform.position + Vector3.up * 2.6f
                : Vector3.zero;

            UITextPopUp.Create(
                message,
                color,
                position,
                Vector3.up * 0.8f,
                null);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }

            alwaysCriticalEnabled = false;
            formalGame = false;
            SetTurretAttackEnabled(true);
            initialized = false;
            player = null;
            meleeDummy = null;
            rangedTurret = null;
            aiGoat = null;
            roomController = null;
            collectionMenus = null;
            menuText = null;
            menuTextTemplate = null;
            objectToggleButton = null;
            objectToggleImage = null;
            objectToggleLabel = null;

            if (menuRoot != null)
            {
                Destroy(menuRoot);
                menuRoot = null;
            }
        }
    }
}
