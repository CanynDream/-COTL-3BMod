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
        private TestRoomCollectionMenus collectionMenus;
        private GameObject menuRoot;
        private UITextPopUp menuTextTemplate;
        private TextMeshProUGUI menuText;
        private bool initialized;
        private bool meleeMovementEnabled;
        private bool meleeAttackEnabled;
        private bool turretAttackEnabled;

        internal static bool ShouldForceCriticalHit =>
            alwaysCriticalEnabled &&
            TestRoomController.IsInTestRoom &&
            GameModes.BloodyBattleDifficulty.IsEnabled &&
            instance != null;

        internal bool ShouldBlockGameplayInput =>
            collectionMenus != null &&
            collectionMenus.ShouldBlockGameplayInput;

        internal void Initialize(
            PlayerFarming owner,
            TestStationaryAttackDummy melee,
            EnemyTurrret turret)
        {
            instance = this;
            player = owner;
            alwaysCriticalEnabled = false;
            meleeDummy = melee;
            meleeMovementEnabled = melee != null && melee.MovementEnabled;
            meleeAttackEnabled = melee != null && melee.AttackEnabled;
            rangedTurret = turret;
            turretAttackEnabled = turret != null && turret.enabled;

            var popupPrefab = Resources.Load<UITextPopUp>(PopupResourcePath);
            var canvas = GlobalCanvasReference.Instance;
            if (popupPrefab == null || canvas == null)
            {
                Debug.LogError(
                    "3BMod could not create the weapon test menu: " +
                    $"popupPrefab={(popupPrefab != null)}, canvas={(canvas != null)}.");
                return;
            }

            menuRoot = new GameObject(
                "3BMod Weapon Test Menu",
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
            rootRect.sizeDelta = new Vector2(570f, 420f);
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
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            textRect.localScale = Vector3.one;

            menuText = menuTextTemplate.Text;
            menuText.alignment = TextAlignmentOptions.TopLeft;
            menuText.fontSize = 24f;
            menuText.margin = new Vector4(22f, 14f, 22f, 14f);
            menuText.color = Color.white;
            menuText.raycastTarget = false;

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
            Debug.Log(
                "3BMod created the test-room weapon menu using the native " +
                "UI Text PopUp font and material.");
        }

        internal void HandleInput()
        {
            if (!initialized ||
                !TestRoomController.IsInTestRoom)
            {
                return;
            }

            if (ShouldBlockGameplayInput)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                ToggleBloodyBattleDifficulty();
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
            Debug.Log(
                "[3B35.0] Test-room difficulty toggled: " +
                $"bloodyBattle={enabled}, " +
                $"difficulty={DifficultyManager.PrimaryDifficulty}, " +
                $"savedIndex={targetIndex}.");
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
            if (!initialized || !TestRoomController.IsInTestRoom)
            {
                return;
            }

            alwaysCriticalEnabled = !alwaysCriticalEnabled;
            RefreshMenu();
            ShowToggleFeedback();
            Debug.Log(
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
            Debug.Log(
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
            var keyColor = ColorUtility.ToHtmlStringRGB(EnabledColor);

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
                "<size=23><color=#" + keyColor + ">[ N ]</color>  " +
                "塔罗牌图鉴</size>\n" +
                "<size=23><color=#" + keyColor + ">[ M ]</color>  " +
                "圣物图鉴</size>\n" +
                "<size=23><color=#" + keyColor + ">[ T ]</color>  " +
                "当前塔罗牌</size>\n" +
                "<size=23><color=#" + keyColor + ">[ 5 ]</color>  " +
                "销毁全部塔罗牌</size>\n" +
                "<size=15><color=#9D98A3>" +
                "B 切换难度 · 1 / 2 / 3 / 4 切换 · N / M 图鉴" +
                "</color></size>";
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
            SetTurretAttackEnabled(true);
            initialized = false;
            player = null;
            meleeDummy = null;
            rangedTurret = null;
            collectionMenus = null;
            menuText = null;
            menuTextTemplate = null;

            if (menuRoot != null)
            {
                Destroy(menuRoot);
                menuRoot = null;
            }
        }
    }
}
