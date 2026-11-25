using HarmonyLib;
using Lamb.UI;
using Lamb.UI.MainMenu;
using MMTools;
using Rewired;
using src.Extensions;
using src.UI;
using src.UINavigator;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace BloodyBattleBalance.TestRoom
{
    public sealed class TestRoomController : MonoBehaviour
    {
        private const float InitialSpawnRingRadius = 0.3f;
        private const string CombatRoomAddress = "Assets/_Rooms/Boss Room Dungeon 1_1.prefab";
        private const string TrainingDummyAddress =
            "Assets/Prefabs/Enemies/All/Enemy Simple Guardian.prefab";
        private const string RangedTrainingDummyAddress =
            "eb26325c4f4eb45a0b90cfbff4561d82";
        private const string RangedTrainingDummyAssetPath =
            "Assets/Prefabs/Enemies/Dungeon 1/Enemy Forest Turret.prefab";
        private const string MainMenuScene = "Main Menu";
        private const string TestRoomScene = "Base Biome 1";
        private static readonly Vector3 TestRoomPosition = new Vector3(1000f, 1000f, 0f);
        private const string ButtonObjectName = "3BMod Test Room";
        internal const float FloorTileSize = 2f;
        private const string FloorSortingLayer = "Ground";
        private const int FloorSortingOrder = 1;
        private const float TrainingDummyMaxHealth = 1000000f;
        private const float RangedDummyBodySpacing = 3f;
        private const float RangedDummyVolleyInterval = 1.5f;
        private const float RangedDummyInitialShotDelay = 0.5f;

        private static readonly EquipmentType[] WeaponTypes =
        {
            EquipmentType.Sword,
            EquipmentType.Dagger,
            EquipmentType.Axe,
            EquipmentType.Hammer,
            EquipmentType.Gauntlet,
            EquipmentType.Chain,
            EquipmentType.Blunderbuss
        };

        private static TestRoomController instance;

        private readonly List<Interaction_WeaponPickUp> weaponPickups =
            new List<Interaction_WeaponPickUp>();

        private DataManager originalData;
        private int originalSaveSlot;
        private bool originalSaveLoaded;
        private GameObject roomRoot;
        private GameObject floorRoot;
        private GameObject pickupRoot;
        private GameObject spawnedEnemyRoot;
        private GameObject dummyRoot;
        private GameObject rangedDummyRoot;
        private TestStationaryAttackDummy meleeTrainingDummy;
        private EnemyTurrret rangedTrainingTurret;
        private GameObject buttonObject;
        private Sprite floorTileSprite;
        private Texture2D floorTileTexture;
        private UIMenuConfirmationWindow exitWindow;
        private TestRoomCheatMenu cheatMenu;
        private TestRoomAiGoatController aiGoat;
        private TestRoomSpawnConsole spawnConsole;
        private BossLabController bossLab;
        private AsyncOperationHandle<GameObject> roomAssetHandle;
        private AsyncOperationHandle<GameObject> dummyAssetHandle;
        private AsyncOperationHandle<GameObject> rangedDummyAssetHandle;
        private bool entering;
        private bool exiting;
        private bool bossNormalRoomSession;
        private bool promptOpen;
        private bool respawnPending;
        private bool testObjectsVisible = true;
        private int sessionVersion;
        private PlayerFarming testPlayer;
        private PlayerWeapon testPlayerWeapon;
        private bool originalForceWeapons;
        private bool forceWeaponsCaptured;
        private bool originalUnlimitedFervour;
        private bool unlimitedFervourCaptured;
        private DifficultyManager.Difficulty originalDifficulty;
        private bool inputBindingsLogged;
        private float nextMainMenuButtonAttempt;
        private float nextMainMenuFocusCheck;
        private float nextAutomatedStartupSceneSkip;
        private bool missingMainMenuLogged;
        private bool menuTickLogged;
        private bool autoBossStartRequested;
        private bool autoBossLoadRequested;
        private static readonly int AutoBossIndex;
        private static readonly int AutoBossSweepLastIndex;
        private readonly Dictionary<string, AsyncOperationHandle<GameObject>>
            spawnedEnemyAssetHandles =
                new Dictionary<string, AsyncOperationHandle<GameObject>>();

        internal static bool IsInTestRoom => instance != null && instance.inTestRoom;

        static TestRoomController()
        {
            var sweep = ReadAutoBossSweepRange();
            if (sweep != null)
            {
                AutoBossIndex = sweep[0];
                AutoBossSweepLastIndex = sweep[1];
                Plugin.Log?.LogInfo(
                    "[BOSS3.8] automated sweep request loaded: " +
                    $"{AutoBossIndex:D2}..{AutoBossSweepLastIndex:D2}.");
                return;
            }

            AutoBossIndex = ReadAutoBossIndex();
            AutoBossSweepLastIndex = 0;
            Plugin.Log?.LogInfo(
                "[BOSS3.8] automated sweep request absent; " +
                $"autoBoss={AutoBossIndex:D2}.");
        }

        internal static bool IsBossNormalRoomSession =>
            instance != null &&
            instance.bossNormalRoomSession;

        internal bool IsSpawnConsoleReady =>
            inTestRoom &&
            roomRoot != null &&
            spawnedEnemyRoot != null;

        internal Vector3 BossLabCenter =>
            hasWalkableBounds
                ? new Vector3(
                    walkableBounds.center.x,
                    walkableBounds.center.y,
                    0f)
                : Vector3.zero;

        internal bool TestObjectsVisible =>
            testObjectsVisible;

        internal bool CanToggleTestObjects =>
            inTestRoom &&
            (dummyRoot != null ||
             rangedDummyRoot != null ||
             pickupRoot != null);
        internal static GameObject TestRoomRootObject =>
            IsInTestRoom ? instance.roomRoot : null;

        internal static bool TryGetWalkableBounds(out Bounds bounds)
        {
            if (instance != null && instance.hasWalkableBounds)
            {
                bounds = instance.walkableBounds;
                return true;
            }

            bounds = default(Bounds);
            return false;
        }

        private bool inTestRoom;
        private Bounds walkableBounds;
        private bool hasWalkableBounds;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Plugin.Log?.LogInfo(
                "[3B61.0] Test-room controller created.");
            Plugin.DebugLog("Test-room controller initialized.");
        }

        private void Update()
        {
            Tick();
        }

        internal void Tick()
        {
            BloodyBattleBalance.BloodyBattleDebugMenuController.Tick();

            if (!menuTickLogged)
            {
                menuTickLogged = true;
                Plugin.Log?.LogInfo(
                    "[3B61.0] Test-room controller Update active: " +
                    $"scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, " +
                    $"inTestRoom={inTestRoom}, " +
                    $"enabled={Plugin.EnableTestRoom}.");
            }

            if (AutoBossIndex != 0 &&
                !autoBossStartRequested)
            {
                if (nextAutomatedStartupSceneSkip <= 0f)
                {
                    nextAutomatedStartupSceneSkip =
                        Time.unscaledTime + 5f;
                }
                else if (Time.unscaledTime >=
                         nextAutomatedStartupSceneSkip)
                {
                    nextAutomatedStartupSceneSkip =
                        Time.unscaledTime + 5f;
                    var sceneName =
                        UnityEngine.SceneManagement.SceneManager
                            .GetActiveScene().name;
                    if (sceneName != MainMenuScene &&
                        sceneName != TestRoomScene)
                    {
                        Plugin.Log?.LogInfo(
                            "[BOSS3.8] bypassing startup scene for " +
                            $"automated test: scene={sceneName}.");
                        UnityEngine.SceneManagement.SceneManager.LoadScene(
                            MainMenuScene);
                        return;
                    }
                }
            }

            if (bossNormalRoomSession)
            {
                if (MMTransition.IsPlaying)
                {
                    return;
                }

                if (spawnConsole != null &&
                    spawnConsole.HandleInput())
                {
                    return;
                }

                var normalPlayer = PlayerFarming.Instance;
                if (normalPlayer == null)
                {
                    return;
                }

                var normalCancelPressed =
                    InputManager.Gameplay.GetPauseButtonDown(
                        normalPlayer) ||
                    InputManager.UI.GetCancelButtonDown(
                        normalPlayer);
                if (normalCancelPressed)
                {
                    ShowExitPrompt(normalPlayer);
                }

                return;
            }

            if (!inTestRoom)
            {
                if (!Plugin.EnableTestRoom)
                {
                    return;
                }

                EnsureMainMenuButton();
                EnsureMainMenuInputFocus();
                TryAutoStartBossSession();
                return;
            }

            if (entering || exiting || promptOpen || MMTransition.IsPlaying)
            {
                return;
            }

            if (TryAutoLoadBoss())
            {
                return;
            }

            if (spawnConsole != null && spawnConsole.IsOpen)
            {
                spawnConsole.HandleInput();
                return;
            }

            var player = PlayerFarming.Instance;
            if (player == null)
            {
                return;
            }

            if (cheatMenu != null)
            {
                cheatMenu.HandleInput();
                if (cheatMenu.ShouldBlockGameplayInput)
                {
                    aiGoat?.Halt();
                    return;
                }
            }

            if (spawnConsole != null && spawnConsole.HandleInput())
            {
                aiGoat?.Halt();
                return;
            }

            aiGoat?.Tick();

            if (InputManager.Gameplay.GetHeavyAttackButtonDown(player))
            {
                LogHeavyAttackReadiness(player);
            }

            var cancelPressed =
                InputManager.Gameplay.GetPauseButtonDown(player) ||
                InputManager.UI.GetCancelButtonDown(player);

            if (cancelPressed)
            {
                ShowExitPrompt(player);
            }
        }

        private static int ReadAutoBossIndex()
        {
            var text =
                Environment.GetEnvironmentVariable(
                    "BBB_AUTO_TEST_BOSS");
            return int.TryParse(text, out var index) &&
                   index >= 1 &&
                   index <= 49
                ? index
                : 0;
        }

        private static int[] ReadAutoBossSweepRange()
        {
            var path = System.IO.Path.Combine(
                Environment.CurrentDirectory,
                "ModDev",
                ".test-captures",
                "boss3.8-auto-sweep.txt");
            if (!System.IO.File.Exists(path))
            {
                return null;
            }

            try
            {
                var parts = System.IO.File.ReadAllText(path)
                    .Split(new[] { ' ', '\r', '\n', '\t' },
                        StringSplitOptions.RemoveEmptyEntries);
                Plugin.Log?.LogInfo(
                    "[BOSS3.8] automated sweep marker found: " +
                    $"path={path}, values={string.Join(",", parts)}.");
                System.IO.File.Delete(path);
                if (parts.Length >= 2 &&
                    int.TryParse(parts[0], out var first) &&
                    int.TryParse(parts[1], out var last) &&
                    first >= 1 &&
                    first <= last &&
                    last <= 49)
                {
                    return new[] { first, last };
                }
                Plugin.Log?.LogError(
                    "[BOSS3.8] automated sweep marker was invalid: " +
                    string.Join(",", parts));
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "[BOSS3.8] failed to read automated sweep request: " +
                    exception);
            }

            return null;
        }

        private void TryAutoStartBossSession()
        {
            if (AutoBossIndex == 0 ||
                autoBossStartRequested ||
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .name != MainMenuScene)
            {
                return;
            }

            autoBossStartRequested = true;
            Plugin.Log?.LogInfo(
                "[BOSS3.0] Automated boss test requested: " +
                $"index={AutoBossIndex:D2}.");
            StartSession();
        }

        private bool TryAutoLoadBoss()
        {
            if (AutoBossIndex == 0 ||
                autoBossLoadRequested ||
                bossLab == null)
            {
                return false;
            }

            autoBossLoadRequested = true;
            if (AutoBossSweepLastIndex >= AutoBossIndex)
            {
                StartCoroutine(RunAutomatedBossSweep());
            }
            else
            {
                Plugin.Log?.LogInfo(
                    "[BOSS3.0] Automated test room ready; loading boss " +
                    $"{AutoBossIndex:D2}.");
                bossLab.LoadBoss(
                    AutoBossIndex,
                    message =>
                        Plugin.Log?.LogInfo(
                            "[BOSS3.0] automated feedback: " +
                            message));
            }
            return true;
        }

        private IEnumerator RunAutomatedBossSweep()
        {
            while (spawnConsole == null || bossLab == null || !inTestRoom)
            {
                yield return null;
            }

            Plugin.DebugLog(
                "[BOSS3.8] automated refresh sweep begin: " +
                $"{AutoBossIndex:D2}..{AutoBossSweepLastIndex:D2}.");
            bossLab.ConfigureAutomatedSweep(
                AutoBossSweepLastIndex);
            spawnConsole.ExecuteCommandForAutomation(
                $"boss {AutoBossIndex:D2}");
        }

        private void EnsureMainMenuButton()
        {
            if (buttonObject != null)
            {
                EnsureButtonVisibility(buttonObject);
                return;
            }

            buttonObject = GameObject.Find(ButtonObjectName);
            if (buttonObject != null)
            {
                EnsureButtonVisibility(buttonObject);
                return;
            }
            if (Time.unscaledTime < nextMainMenuButtonAttempt)
            {
                return;
            }

            nextMainMenuButtonAttempt = Time.unscaledTime + 0.5f;
            CreateMainMenuButton();
        }

        private void EnsureMainMenuInputFocus()
        {
            if (entering || exiting || MMTransition.IsPlaying)
            {
                return;
            }

            if (Time.unscaledTime < nextMainMenuFocusCheck)
            {
                return;
            }

            nextMainMenuFocusCheck = Time.unscaledTime + 0.1f;

            if (buttonObject == null)
            {
                buttonObject = GameObject.Find(ButtonObjectName);
                if (buttonObject == null)
                {
                    return;
                }
                EnsureButtonVisibility(buttonObject);

                var mainMenu = FindObjectsOfType<MainMenu>()
                    .FirstOrDefault(menu => menu != null && menu.gameObject.scene.IsValid());
                if (mainMenu != null)
                {
                    var achievementsButton = AccessTools.Field(typeof(MainMenu), "_achievementsButton")
                        ?.GetValue(mainMenu) as Button;
                    var quitButton = AccessTools.Field(typeof(MainMenu), "_quitButton")
                        ?.GetValue(mainMenu) as Button;
                    var adoptedButton = buttonObject.GetComponent<Button>();
                    if (adoptedButton != null)
                    {
                        ConfigureButtonNavigation(adoptedButton, achievementsButton, quitButton);
                    }
                }
            }

            var navigator = UINavigatorNew.Instance;
            var nativeButton = buttonObject.GetComponent<MMButton>();
            if (navigator == null || nativeButton == null)
            {
                return;
            }

            // A modal window replaces EventSystem's current selection. After it
            // closes, the injected menu button can remain visible and clickable
            // while no keyboard/controller focus is restored.
            var current = navigator.CurrentSelectable?.Selectable;
            var eventSelection = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject
                : null;

            var modalVisible = FindObjectsOfType<UIMenuConfirmationWindow>()
                .Any(window => window != null && window.isActiveAndEnabled);
            if (modalVisible)
            {
                return;
            }

            if (current != null &&
                current.gameObject.activeInHierarchy &&
                current.transform.IsChildOf(buttonObject.transform.parent) &&
                eventSelection != null)
            {
                return;
            }

            navigator.NavigateToNew(nativeButton);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(buttonObject);
            }
        }

        public static void StartSession()
        {
            if (!Plugin.EnableTestRoom)
            {
                return;
            }

            if (!EnsureInstance())
            {
                return;
            }

            if (instance == null ||
                instance.entering ||
                instance.inTestRoom)
            {
                return;
            }

            instance.StartCoroutine(instance.EnterTestRoom());
        }

        internal static void Initialize()
        {
            EnsureInstance();
        }

        internal static void EnsureMainMenuEntry(
            bool force = false)
        {
            if (!Plugin.EnableTestRoom ||
                !EnsureInstance() ||
                instance == null)
            {
                Plugin.Log?.LogInfo(
                    "[3B61.0] Main-menu entry skipped: " +
                    $"enabled={Plugin.EnableTestRoom}, " +
                    $"instance={instance != null}.");
                return;
            }

            if (force)
            {
                instance.nextMainMenuButtonAttempt = 0f;
            }
            instance.EnsureMainMenuButton();
        }

        public static void InjectMainMenuEntry()
        {
            EnsureMainMenuEntry(true);
            StartAutomatedSessionFromMainMenu();
        }

        private static void StartAutomatedSessionFromMainMenu()
        {
            if (AutoBossIndex == 0 ||
                instance == null ||
                instance.autoBossStartRequested)
            {
                return;
            }

            instance.autoBossStartRequested = true;
            Plugin.Log?.LogInfo(
                "[BOSS3.9] automated session start requested from " +
                $"main-menu input: index={AutoBossIndex:D2}.");
            StartSession();
        }

        internal static void Shutdown()
        {
            var controller = instance;
            if (controller == null)
            {
                return;
            }

            instance = null;
            controller.exiting = true;
            controller.inTestRoom = false;
            controller.entering = false;
            controller.promptOpen = false;
            controller.respawnPending = false;
            controller.sessionVersion++;

            try
            {
                if (controller.testPlayerWeapon != null &&
                    controller.forceWeaponsCaptured)
                {
                    controller.testPlayerWeapon.ForceWeapons =
                        controller.originalForceWeapons;
                }

                controller.DestroyPickupRoot();
                controller.DestroyTrainingDummy();
                controller.DestroyRangedTrainingDummy();
                controller.DestroySpawnedEnemies();
                controller.DestroyTiledFloor();
                controller.DestroyCheatMenu();
                controller.DestroyAiGoat();
                TestRoomDirectPathingPatch.ResetLogState();

                if (Lamb.UI.UIManager.Instance != null)
                {
                    Lamb.UI.UIManager.Instance.ForceBlockPause = false;
                }

                Time.timeScale = 1f;
                SimulationManager.UnPause();
                controller.RestoreOriginalState();
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "3BMod failed to shut down the test-room controller: " +
                    exception);
            }
            finally
            {
                if (controller != null &&
                    controller.gameObject != null)
                {
                    Destroy(controller.gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private static bool EnsureInstance()
        {
            if (instance != null)
            {
                return true;
            }

            if (!Plugin.EnsureRuntimeInitialized())
            {
                Plugin.Log?.LogError(
                    "3BMod could not initialize the test-room controller " +
                    "because runtime patching failed.");
                return false;
            }

            var controllerObject = new GameObject("3BMod Test Room Controller");
            DontDestroyOnLoad(controllerObject);
            instance = controllerObject.AddComponent<TestRoomController>();
            return instance != null;
        }

        private static void BeginBuildTestRoom()
        {
            if (!EnsureInstance() || instance == null)
            {
                return;
            }

            try
            {
                instance.StartCoroutine(instance.BuildTestRoom());
            }
            catch (Exception exception)
            {
                Debug.LogError($"3BMod could not start the test-room build: {exception}");
            }
        }

        internal static void HandleWeaponPicked(EquipmentType type, StateMachine state)
        {
            if (instance == null || !instance.inTestRoom || state == null)
            {
                return;
            }

            instance.EquipWeaponAndResetPickups(type, state);
        }

        private void CreateMainMenuButton()
        {
            if (!Plugin.EnableTestRoom)
            {
                return;
            }

            if (buttonObject != null)
            {
                return;
            }

            var mainMenu = UIMainMenuController.Instance != null
                ? UIMainMenuController.Instance.MainMenu
                : null;
            if (mainMenu == null ||
                !mainMenu.isActiveAndEnabled)
            {
                mainMenu = FindObjectsOfType<MainMenu>()
                    .FirstOrDefault(menu => menu != null && menu.gameObject.scene.IsValid());
            }
            if (mainMenu == null)
            {
                if (!missingMainMenuLogged)
                {
                    missingMainMenuLogged = true;
                    Plugin.Log?.LogWarning(
                        "Could not find the active main menu while " +
                        "creating the test-room button.");
                }
                return;
            }

            missingMainMenuLogged = false;
            var playButton = mainMenu.PlayButton;
            var achievementsButton = AccessTools.Field(typeof(MainMenu), "_achievementsButton")
                ?.GetValue(mainMenu) as Button;
            var quitButton = AccessTools.Field(typeof(MainMenu), "_quitButton")
                ?.GetValue(mainMenu) as Button;
            Plugin.Log?.LogInfo(
                "[3B61.0] Main menu resolved: " +
                $"play={DescribeButton(playButton)}, " +
                $"achievements={DescribeButton(achievementsButton)}, " +
                $"quit={DescribeButton(quitButton)}.");
            var existing = mainMenu.transform
                .GetComponentsInChildren<Button>(true)
                .FirstOrDefault(button => button.gameObject.name == ButtonObjectName);
            if (existing != null)
            {
                buttonObject = existing.gameObject;
                buttonObject.SetActive(true);
                HideClonedAlerts(buttonObject);
                BindTestRoomButton(existing);
                ConfigureButtonNavigation(existing, achievementsButton, quitButton);
                ForceButtonVisible(existing);
                Plugin.Log?.LogInfo(
                    "[3B61.0] Reused existing test-room button: " +
                    DescribeButton(existing) + ".");
                return;
            }

            var template = FindBestButtonTemplate(
                playButton,
                achievementsButton,
                quitButton);
            if (template == null)
            {
                Plugin.Log?.LogWarning("Could not find a native main-menu button to clone.");
                return;
            }

            var clone = Instantiate(template.gameObject, template.transform.parent, false);
            clone.name = ButtonObjectName;
            clone.SetActive(false);
            HideClonedAlerts(clone);

            var targetIndex = template.transform.GetSiblingIndex() + 1;
            clone.transform.SetSiblingIndex(targetIndex);

            foreach (var component in clone.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                {
                    continue;
                }

                var typeName = component.GetType().FullName ?? string.Empty;
                if (typeName == "I2.Loc.Localize" || typeName.StartsWith("I2.Loc.LocalizeTarget", StringComparison.Ordinal))
                {
                    Destroy(component);
                }
            }

            var button = clone.GetComponent<Button>();
            var label = clone.GetComponentInChildren<TMP_Text>(true);
            if (button == null || label == null)
            {
                Plugin.Log?.LogWarning("The cloned main-menu button is missing required UI components.");
                Destroy(clone);
                return;
            }

            label.text = "测试房间";
            BindTestRoomButton(button);
            var previousButton = playButton != null
                ? playButton
                : template;
            var nextButton = previousButton != null
                ? previousButton.navigation.selectOnDown as Button
                : quitButton;
            ConfigureButtonNavigation(
                button,
                previousButton,
                nextButton);

            clone.SetActive(true);
            ForceButtonVisible(button);
            buttonObject = clone;

            if (template.transform.parent is RectTransform parentRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }
            Canvas.ForceUpdateCanvases();

            Plugin.Log?.LogInfo(
                "[3B61.0] Created test-room button: " +
                DescribeButton(button) +
                $", parent={button.transform.parent?.name ?? "<none>"}, " +
                $"sibling={button.transform.GetSiblingIndex()}.");
            Plugin.DebugLog("Added the main-menu test-room button.");
        }

        private static void BindTestRoomButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(StartSession);
            button.interactable = true;

            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = "测试房间";
                label.enabled = true;
            }
        }

        private static Button FindBestButtonTemplate(
            params Button[] candidates)
        {
            if (candidates == null)
            {
                return null;
            }

            for (var index = 0;
                 index < candidates.Length;
                 index++)
            {
                var candidate = candidates[index];
                if (candidate != null &&
                    candidate.gameObject.activeInHierarchy)
                {
                    return candidate;
                }
            }

            for (var index = 0;
                 index < candidates.Length;
                 index++)
            {
                if (candidates[index] != null)
                {
                    return candidates[index];
                }
            }
            return null;
        }

        private static void EnsureButtonVisibility(
            GameObject button)
        {
            if (button == null)
            {
                return;
            }

            if (!button.activeSelf)
            {
                button.SetActive(true);
            }

            var selectable = button.GetComponent<Selectable>();
            if (selectable != null)
            {
                selectable.interactable = true;
            }
        }

        private static void ForceButtonVisible(Button button)
        {
            if (button == null)
            {
                return;
            }

            var rect = button.transform as RectTransform;
            if (rect != null)
            {
                rect.localScale = Vector3.one;
            }

            var group = button.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
                group.ignoreParentGroups = false;
            }
        }

        private static string DescribeButton(Button button)
        {
            if (button == null)
            {
                return "<missing>";
            }

            return $"{button.name}(activeSelf={button.gameObject.activeSelf}, " +
                $"activeInHierarchy={button.gameObject.activeInHierarchy}, " +
                $"interactable={button.interactable})";
        }

        [HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Start))]
        private static class MainMenuStartPatch
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                Plugin.Log?.LogInfo(
                    "[3B61.0] MainMenu.Start postfix entered.");
                EnsureMainMenuEntry();
            }
        }

        [HarmonyPatch(typeof(MainMenu), "Update")]
        private static class MainMenuUpdatePatch
        {
            [HarmonyPostfix]
            private static void Postfix(MainMenu __instance)
            {
                if (__instance == null ||
                    !__instance.isActiveAndEnabled)
                {
                    return;
                }

                EnsureMainMenuEntry();
            }
        }

        private static void HideClonedAlerts(GameObject button)
        {
            if (button == null)
            {
                return;
            }

            foreach (var child in button.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Alert")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private static void LogHeavyAttackReadiness(PlayerFarming player)
        {
            var weapon = player.playerWeapon;
            var faithAmmo = player.playerSpells?.faithAmmo;
            var heavyUnlocked = UpgradeSystem.GetUnlocked(
                UpgradeSystem.Type.PUpgrade_HeavyAttacks);
            var unlimitedFervour =
                SettingsManager.Settings?.Accessibility?.UnlimitedFervour == true;
            var fervourCostGetter = AccessTools.PropertyGetter(
                typeof(PlayerWeapon),
                "HeavyAttackFervourCost");
            var fervourCost = weapon != null && fervourCostGetter != null
                ? (int)fervourCostGetter.Invoke(weapon, null)
                : -1;
            var currentFervour = faithAmmo != null
                ? faithAmmo.Ammo
                : -1f;
            var canAfford = faithAmmo != null &&
                            fervourCost >= 0 &&
                            faithAmmo.CanAfford(fervourCost);

            Plugin.DebugLog(
                $"3BMod heavy-attack readiness: unlocked={heavyUnlocked}, " +
                $"unlimitedFervour={unlimitedFervour}, " +
                $"fervour={currentFervour:F1}, cost={fervourCost}, " +
                $"canAfford={canAfford}, specialsDisabled=" +
                $"{DataManager.Instance.SpecialAttacksDisabled}.");
        }

        private static void ConfigureButtonNavigation(
            Button button,
            Button previous,
            Button next)
        {
            // Cloned menu buttons can inherit a non-confirmable state from their
            // template. Mouse clicks still work, but UINavigator will ignore the
            // keyboard/controller confirm action unless this is enabled.
            var nativeButton = button as MMButton;
            if (nativeButton != null)
            {
                nativeButton.Confirmable = true;
            }
            button.interactable = true;

            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = previous;
            navigation.selectOnDown = next;
            navigation.selectOnLeft = null;
            navigation.selectOnRight = null;
            button.navigation = navigation;

            if (previous != null)
            {
                var previousNavigation = previous.navigation;
                previousNavigation.selectOnDown = button;
                previous.navigation = previousNavigation;
            }

            if (next != null)
            {
                var nextNavigation = next.navigation;
                nextNavigation.selectOnUp = button;
                next.navigation = nextNavigation;
            }
        }

        private IEnumerator EnterTestRoom()
        {
            entering = true;
            hasWalkableBounds = false;
            originalData = DataManager.Instance;
            originalSaveSlot = SaveAndLoad.SAVE_SLOT;
            originalSaveLoaded = SaveAndLoad.Loaded;
            originalDifficulty = DifficultyManager.PrimaryDifficulty;
            sessionVersion++;

            var accessibility = SettingsManager.Settings?.Accessibility;
            if (accessibility != null)
            {
                originalUnlimitedFervour = accessibility.UnlimitedFervour;
                unlimitedFervourCaptured = true;
                accessibility.UnlimitedFervour = true;
            }

            SaveAndLoad.ResetSave(originalSaveSlot, true);
            var testData = DataManager.Instance;
            testData.AllowSaving = false;
            testData.DisableSaving = true;
            testData.QuickStartActive = true;
            testData.OnboardingFinished = true;
            testData.EnabledSword = true;
            testData.SpecialAttacksDisabled = false;
            testData.SetTutorialVariables();
            testData.AllowSaving = false;
            testData.DisableSaving = true;
            TestRoomCollectionMenus.UnlockAllCollections(testData);
            TestRoomGameplaySetup.UnlockHeavyAttackForTestData(testData);

            testData.MetaData.Difficulty =
                GameModes.BloodyBattleDifficulty.SavedIndex;
            DifficultyManager.ForceDifficulty(testData.MetaData.Difficulty);
            SaveAndLoad.Loaded = true;

            DungeonSandboxManager.CurrentScenario = null;
            DungeonSandboxManager.CurrentFleece = 0;
            GameManager.CurrentDungeonLayer = 1;
            GameManager.CurrentDungeonFloor = 1;
            GameManager.DungeonUseAllLayers = false;

            if (UINavigatorNew.Instance != null)
            {
                UINavigatorNew.Instance.Clear();
                UINavigatorNew.Instance.LockInput = false;
                UINavigatorNew.Instance.LockNavigation = false;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopCurrentMusic();
                UIManager.PlayAudio("event:/ui/heretics_defeated");
            }

            MMTransition.Play(
                MMTransition.TransitionType.ChangeRoomWaitToResume,
                MMTransition.Effect.BlackFade,
                TestRoomScene,
                2f,
                "测试房间",
                null,
                BeginBuildTestRoom);

            yield break;
        }

        private IEnumerator BuildTestRoom()
        {
            yield return null;

            testObjectsVisible = true;
            var timeout = Time.realtimeSinceStartup + 20f;
            while (FindCurrentPlayer() == null && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            testPlayer = FindCurrentPlayer();
            if (testPlayer == null)
            {
                Plugin.Log?.LogError("The test-room scene loaded without a player.");
                ReturnToMainMenu();
                yield break;
            }

            var hudTimeout = Time.realtimeSinceStartup + 5f;
            while (testPlayer.hudHearts?.faithAmmo == null &&
                   Time.realtimeSinceStartup < hudTimeout)
            {
                yield return null;
            }
            var faithAmmo = testPlayer.hudHearts?.faithAmmo;
            if (faithAmmo == null)
            {
                Debug.LogWarning(
                    "3BMod could not find the native FaithAmmo HUD for the test player.");
            }
            else
            {
                // The arena reuses the Base Biome HUD, but its injected player can
                // arrive before FaithAmmo.Init has run. Heavy attacks then fail the
                // unlimited-fervour affordability check and hit a null shake target.
                faithAmmo.Init(testPlayer);
                Plugin.DebugLog(
                    $"3BMod initialized FaithAmmo HUD for the test player; " +
                    $"container={(faithAmmo.Container != null)}.");
            }

            PlayerFarming.SetMainPlayer(testPlayer);
            LogInputBindings();
            testPlayerWeapon = testPlayer.playerWeapon;
            if (testPlayerWeapon != null)
            {
                originalForceWeapons = testPlayerWeapon.ForceWeapons;
                forceWeaponsCaptured = true;
                testPlayerWeapon.ForceWeapons = true;
            }

            AsyncOperationHandle<GameObject> roomHandle =
                Addressables.LoadAssetAsync<GameObject>(CombatRoomAddress);
            var assetTimeout = Time.realtimeSinceStartup + 20f;
            while (!roomHandle.IsDone && Time.realtimeSinceStartup < assetTimeout)
            {
                yield return null;
            }

            if (!roomHandle.IsDone ||
                roomHandle.Status != AsyncOperationStatus.Succeeded ||
                roomHandle.Result == null)
            {
                Debug.LogError(
                    $"3BMod could not load the test-room prefab: " +
                    $"done={roomHandle.IsDone}, status={roomHandle.Status}, " +
                    $"error={roomHandle.OperationException}");
                if (roomHandle.IsValid())
                {
                    Addressables.Release(roomHandle);
                }
                ReturnToMainMenu();
                yield break;
            }

            roomRoot = Instantiate(roomHandle.Result);
            roomAssetHandle = roomHandle;
            roomRoot.name = "3BMod Test Room Instance";
            roomRoot.transform.position = TestRoomPosition;
            roomRoot.transform.rotation = Quaternion.identity;
            roomRoot.transform.localScale = Vector3.one;
            TestRoomDirectPathingPatch.ResetLogState();

            spawnedEnemyRoot = new GameObject("3BMod Spawned Enemies");
            spawnedEnemyRoot.transform.SetParent(roomRoot.transform, false);
            spawnedEnemyRoot.transform.localPosition = Vector3.zero;

            yield return null;
            yield return null;

            RemoveDoorsAndObstacles();
            Physics2D.SyncTransforms();
            RefreshRoomCollisionGeometry();

            var walkableColliders = FindWalkableColliders();
            var bounds = CalculateWalkableBounds(walkableColliders);
            walkableBounds = bounds;
            hasWalkableBounds = true;
            Plugin.DebugLog(
                $"3BMod boss-room bounds: center={bounds.center}, size={bounds.size}, " +
                $"colliders={walkableColliders.Length}.");

            var center = new Vector3(bounds.center.x, bounds.center.y, 0f);
            CreateTiledFloor(bounds);

            PlayerFarming.Location = FollowerLocation.Base;
            PlayerFarming.LastLocation = FollowerLocation.Base;
            PlayerFarming.PositionAllPlayers(center, false);

            foreach (var player in PlayerFarming.players)
            {
                if (player != null)
                {
                    player.transform.position = center;
                }
            }

            var gameManager = GameManager.GetInstance();
            if (gameManager != null)
            {
                var cameraFollow = FindObjectOfType<CameraFollowTarget>();
                if (cameraFollow != null)
                {
                    cameraFollow.DisableCameraLimits();
                }

                gameManager.AddPlayersToCamera();
                gameManager.CameraSetZoom(7f);
                gameManager.CameraSnapToPosition(center);
            }

            SpawnWeaponPickups(bounds);
            yield return SpawnTrainingDummy(bounds);
            yield return SpawnRangedTrainingDummy(bounds);

            Explosion.CreateExplosionPool(16);
            LightningRingExplosion.CreateExplosionPool(16);
            var explosionPoolTimeout = Time.realtimeSinceStartup + 5f;
            while ((Explosion.explosionPrefab == null ||
                    Explosion.noDistortExplosionPrefab == null ||
                    LightningRingExplosion.explosionPrefab == null) &&
                   Time.realtimeSinceStartup < explosionPoolTimeout)
            {
                yield return null;
            }
            var explosionPoolsReady =
                Explosion.explosionPrefab != null &&
                Explosion.noDistortExplosionPrefab != null &&
                LightningRingExplosion.explosionPrefab != null;
            Plugin.DebugLog(
                $"[3B39.4] Test-room projectile VFX pools ready=" +
                $"{explosionPoolsReady}.");
            if (!explosionPoolsReady)
            {
                Debug.LogWarning(
                    "[3B39.4] Test-room projectile VFX pools did not finish " +
                    "loading; unavailable explosion effects will be skipped " +
                    "without interrupting projectile cleanup.");
            }

            if (Lamb.UI.UIManager.Instance != null)
            {
                Lamb.UI.UIManager.Instance.ForceBlockPause = true;
            }

            inTestRoom = true;
            CreateCheatMenu();
            entering = false;
            Plugin.DebugLog("Entered the BloodyBattleBalance test room.");
        }

        private void CreateCheatMenu()
        {
            DestroyCheatMenu();
            DestroyAiGoat();
            bossNormalRoomSession = false;

            aiGoat = gameObject.AddComponent<TestRoomAiGoatController>();
            aiGoat.Initialize(testPlayer);

            var menuObject = new GameObject("3BMod Test Room Cheat Menu");
            menuObject.transform.SetParent(transform, false);
            cheatMenu = menuObject.AddComponent<TestRoomCheatMenu>();
            cheatMenu.Initialize(
                testPlayer,
                meleeTrainingDummy,
                rangedTrainingTurret,
                aiGoat,
                this);

            var consoleObject = new GameObject("3BMod Spawn Console");
            consoleObject.transform.SetParent(transform, false);
            bossLab = consoleObject.AddComponent<BossLabController>();
            bossLab.Initialize(this, testPlayer);
            spawnConsole = consoleObject.AddComponent<TestRoomSpawnConsole>();
            spawnConsole.Initialize(this, testPlayer);
        }

        internal void PrepareBossNormalRoomSession()
        {
            if ((!inTestRoom &&
                 !bossNormalRoomSession) ||
                bossLab == null)
            {
                Plugin.Log?.LogWarning(
                    "[BOSS2.1] Normal boss-room session was requested " +
                    "outside the test room.");
                return;
            }

            bossNormalRoomSession = true;
            inTestRoom = false;
            aiGoat?.Halt();
            if (cheatMenu != null)
            {
                cheatMenu.gameObject.SetActive(false);
            }

            if (Lamb.UI.UIManager.Instance != null)
            {
                Lamb.UI.UIManager.Instance.ForceBlockPause = false;
            }

            Time.timeScale = 1f;
            SimulationManager.UnPause();
            Plugin.Log?.LogInfo(
                "[BOSS2.1] Leaving the test arena for a normal " +
                $"dungeon boss room; allowSaving=" +
                $"{DataManager.Instance?.AllowSaving}, " +
                $"disableSaving={DataManager.Instance?.DisableSaving}.");
        }

        private void DestroyCheatMenu()
        {
            if (cheatMenu != null)
            {
                Destroy(cheatMenu.gameObject);
                cheatMenu = null;
            }

            if (bossLab != null)
            {
                bossLab.Shutdown();
                Destroy(bossLab);
                bossLab = null;
            }

            if (spawnConsole != null)
            {
                spawnConsole.Shutdown();
                Destroy(spawnConsole.gameObject);
                spawnConsole = null;
            }
        }

        internal void LoadBossLabBoss(
            int commandIndex,
            Action<string> report,
            int bossPhase = 1)
        {
            if ((!inTestRoom &&
                 !bossNormalRoomSession) ||
                bossLab == null)
            {
                report?.Invoke(
                    "Boss Lab is not ready. Enter the test room first.");
                return;
            }

            bossLab.LoadBoss(
                commandIndex,
                report,
                bossPhase);
        }

        internal void AdvanceBossLabPhase(
            Action<string> report)
        {
            if ((!inTestRoom &&
                 !bossNormalRoomSession) ||
                bossLab == null)
            {
                report?.Invoke(
                    "Boss Lab is not ready. Enter the test room first.");
                return;
            }

            bossLab.AdvancePhase(report);
        }

        internal void RestartBossLab(
            Action<string> report)
        {
            if ((!inTestRoom &&
                 !bossNormalRoomSession) ||
                bossLab == null)
            {
                report?.Invoke(
                    "Boss Lab is not ready. Enter the test room first.");
                return;
            }

            bossLab.Restart(report);
        }

        internal void ToggleTestObjects()
        {
            if (!inTestRoom)
            {
                return;
            }

            testObjectsVisible = !testObjectsVisible;
            ApplyTestObjectsVisibility();
            if (testObjectsVisible &&
                rangedTrainingTurret != null &&
                rangedTrainingTurret.enabled)
            {
                rangedTrainingTurret.GetNewTarget();
            }

            Plugin.DebugLog(
                "[3B74.1] Test-room objects toggled: " +
                $"visible={testObjectsVisible}, " +
                $"meleeDummy={dummyRoot != null}, " +
                $"rangedDummy={rangedDummyRoot != null}, " +
                $"weapons={pickupRoot != null}.");
        }

        private void ApplyTestObjectsVisibility()
        {
            if (dummyRoot != null)
            {
                dummyRoot.SetActive(testObjectsVisible);
            }
            if (rangedDummyRoot != null)
            {
                rangedDummyRoot.SetActive(testObjectsVisible);
            }
            if (pickupRoot != null)
            {
                pickupRoot.SetActive(testObjectsVisible);
            }
        }

        private void DestroyAiGoat()
        {
            if (aiGoat == null)
            {
                return;
            }

            aiGoat.Shutdown();
            Destroy(aiGoat);
            aiGoat = null;
        }

        internal void SpawnEnemyAtPlayer(
            string spawnLabel,
            EnemySpawnEntry entry,
            Vector3 position,
            int count,
            Action<string> report,
            Action<GameObject> configureSpawned = null)
        {
            if (count <= 0)
            {
                report?.Invoke("Spawn count must be a positive integer.");
                return;
            }

            if (!inTestRoom ||
                roomRoot == null ||
                spawnedEnemyRoot == null)
            {
                report?.Invoke("The test room is not ready.");
                return;
            }

            StartCoroutine(
                SpawnEnemyAtPlayerRoutine(
                    spawnLabel,
                    entry,
                    position,
                    count,
                    report,
                    configureSpawned));
        }

        internal void SpawnDvdBarrierGroupAtPlayer(
            Vector3 position,
            int count,
            Action<string> report)
        {
            SpawnEnemyAtPlayer(
                "DVD barrier group",
                EnemySpawnCatalog.DvdBarrierTrio,
                position,
                count,
                report,
                group => ConfigureBarrierEyeGroup(
                    group,
                    BarrierEyeVariant.Dvd));
        }

        internal void SpawnBarrierEyeGroupAtPlayer(
            Vector3 position,
            int count,
            BarrierEyeVariant variant,
            Action<string> report)
        {
            var variantName = variant == BarrierEyeVariant.Dvd
                ? "DVD"
                : "native";
            SpawnEnemyAtPlayer(
                $"{variantName} barrier eye group",
                EnemySpawnCatalog.BarrierEyes,
                position,
                count,
                report,
                group => ConfigureBarrierEyeGroup(
                    group,
                    variant));
        }

        private IEnumerator SpawnEnemyAtPlayerRoutine(
            string spawnLabel,
            EnemySpawnEntry entry,
            Vector3 position,
            int count,
            Action<string> report,
            Action<GameObject> configureSpawned)
        {
            AsyncOperationHandle<GameObject> handle;
            if (!spawnedEnemyAssetHandles.TryGetValue(
                    entry.AddressKey,
                    out handle))
            {
                handle = Addressables.LoadAssetAsync<GameObject>(
                    entry.AddressKey);
                spawnedEnemyAssetHandles[entry.AddressKey] = handle;
            }

            var timeout = Time.realtimeSinceStartup + 20f;
            while (!handle.IsDone &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            if (!handle.IsDone ||
                handle.Status != AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                var failureMessage =
                    $"Failed to load {spawnLabel} {entry.Name}: " +
                    $"done={handle.IsDone}, status={handle.Status}, " +
                    $"error={handle.OperationException}";
                Plugin.Log?.LogError(failureMessage);
                report?.Invoke(failureMessage);
                if (spawnedEnemyAssetHandles.TryGetValue(
                        entry.AddressKey,
                        out var failedHandle) &&
                    failedHandle.IsValid())
                {
                    Addressables.Release(failedHandle);
                }
                spawnedEnemyAssetHandles.Remove(entry.AddressKey);
                yield break;
            }

            var spawnedCount = 0;
            var healthMessage = string.Empty;
            for (var instance = 1; instance <= count; instance++)
            {
                if (!inTestRoom || spawnedEnemyRoot == null)
                {
                    var partialMessage = count == 1
                        ? "The test room closed before the enemy loaded."
                        : $"The test room closed after spawning " +
                          $"{spawnedCount}/{count} {spawnLabel} {entry.Name}.";
                    report?.Invoke(partialMessage);
                    yield break;
                }

                var spawnPosition = GetInitialSpawnPosition(
                    position,
                    instance,
                    count);
                var spawned = Instantiate(
                    handle.Result,
                    spawnPosition,
                    Quaternion.identity,
                    spawnedEnemyRoot.transform);
                spawned.name = count == 1
                    ? $"{spawnLabel} {entry.Name}"
                    : $"{spawnLabel} {entry.Name} ({instance}/{count})";
                spawned.transform.position = spawnPosition;
                configureSpawned?.Invoke(spawned);
                spawned
                    .AddComponent<TestRoomSpawnPlacementGuard>()
                    .Initialize(spawnPosition);

                var health = spawned.GetComponentInChildren<Health>(true);
                healthMessage = health != null
                    ? $", hp={health.HP:F1}/{health.totalHP:F1}"
                    : string.Empty;
                spawnedCount++;

                if (instance < count)
                {
                    yield return null;
                }
            }

            var spawnMessage = count == 1
                ? $"Spawned {spawnLabel} {entry.Name} at player{healthMessage}."
                : $"Spawned {spawnedCount} x {spawnLabel} {entry.Name} at player" +
                  $"{healthMessage}.";
            Plugin.DebugLog($"[3B32.4] {spawnMessage}");
            report?.Invoke(spawnMessage);
        }

        private static Vector3 GetInitialSpawnPosition(
            Vector3 playerPosition,
            int instance,
            int count)
        {
            if (count <= 1)
            {
                return playerPosition;
            }

            var angle =
                (instance - 1) *
                Mathf.PI *
                2f /
                count;
            return playerPosition +
                new Vector3(
                    Mathf.Cos(angle) * InitialSpawnRingRadius,
                    Mathf.Sin(angle) * InitialSpawnRingRadius,
                    0f);
        }

        private void ConfigureBarrierEyeGroup(
            GameObject group,
            BarrierEyeVariant variant)
        {
            var barriers =
                group.GetComponentsInChildren<BarrierEnemy>(true);
            foreach (var barrier in barriers)
            {
                if (barrier == null ||
                    barrier.gameObject.name.StartsWith(
                        "Enemy Barrier Eye",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                barrier.gameObject.SetActive(false);
                Destroy(barrier.gameObject);
            }

            var bounds = hasWalkableBounds
                ? walkableBounds
                : new Bounds(
                    group.transform.position,
                    new Vector3(16f, 9f, 0f));
            if (variant == BarrierEyeVariant.Dvd)
            {
                var dvdGroup =
                    group.AddComponent<DvdBarrierEyeGroup>();
                dvdGroup.Initialize(bounds);
                Plugin.DebugLog(
                    $"[3B39.2] Prepared DVD barrier group at " +
                    $"{group.transform.position}; removed " +
                    $"{barriers.Length - 3} non-eye group members.");
                Plugin.DebugLog(
                    $"[DEBUG-3b392] Prepared DVD barrier group at " +
                    $"{group.transform.position}; barriers={barriers.Length}.");
            }

            var removedCount = barriers.Length - 3;
            Plugin.DebugLog(
                $"[3B39.3] Prepared {variant} barrier eye group at " +
                $"{group.transform.position}; removed {removedCount} " +
                $"non-eye group members.");
            Plugin.DebugLog(
                $"[DEBUG-3b393] Prepared barrier eye group: " +
                $"variant={variant}, position={group.transform.position}, " +
                $"barriers={barriers.Length}, removed={removedCount}.");
        }

        private void DestroySpawnedEnemies()
        {
            if (spawnedEnemyRoot != null)
            {
                Destroy(spawnedEnemyRoot);
                spawnedEnemyRoot = null;
            }

            foreach (var handle in spawnedEnemyAssetHandles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            spawnedEnemyAssetHandles.Clear();
        }

        private void LogInputBindings()
        {
            if (inputBindingsLogged)
            {
                return;
            }

            inputBindingsLogged = true;
            var player = ReInput.players?.GetPlayer(0);
            if (player == null)
            {
                Debug.LogWarning(
                    "Could not inspect Rewired gameplay bindings: player 0 is unavailable.");
                return;
            }

            var actions = new[]
            {
                new { Id = 2, Name = "Attack" },
                new { Id = 9, Name = "Interact" },
                new { Id = 68, Name = "Interact2" },
                new { Id = 94, Name = "HeavyAttack" }
            };

            foreach (var action in actions)
            {
                var maps = player.controllers.maps
                    .ElementMapsWithAction(action.Id, false)
                    .Where(map => map != null)
                    .Select(map =>
                        $"{map.controllerMap?.controllerType}:{map.elementIdentifierName}")
                    .ToArray();
                Plugin.DebugLog(
                    $"Test-room binding {action.Name} [{action.Id}]: " +
                    (maps.Length == 0 ? "<unbound>" : string.Join(", ", maps)));
            }
        }

        private void RemoveDoorsAndObstacles()
        {
            var objectsToDisable = new[]
            {
                "Doors",
                "Door North",
                "Door South",
                "Chest"
            };
            foreach (var child in roomRoot.GetComponentsInChildren<Transform>(true))
            {
                if (objectsToDisable.Contains(child.name))
                {
                    child.gameObject.SetActive(false);
                }
            }

            var scenery = roomRoot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(transform => transform.name == "SceneryTransform");
            if (scenery == null)
            {
                return;
            }

            for (var index = scenery.childCount - 1; index >= 0; index--)
            {
                Destroy(scenery.GetChild(index).gameObject);
            }
        }

        private Collider2D[] FindWalkableColliders()
        {
            var roomTransform = roomRoot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(transform => transform.name == "Room Transform");
            var searchRoot = roomTransform != null
                ? roomTransform.gameObject
                : roomRoot;

            return searchRoot.GetComponentsInChildren<Collider2D>(true)
                .Where(collider =>
                    collider != null &&
                    collider.enabled &&
                    collider.gameObject.activeInHierarchy)
                .ToArray();
        }

        private void RefreshRoomCollisionGeometry()
        {
            var roomComposite = roomRoot.GetComponentsInChildren<CompositeCollider2D>(true)
                .FirstOrDefault(collider => collider.name == "Room Transform");
            if (roomComposite == null)
            {
                return;
            }

            roomComposite.GenerateGeometry();
            Physics2D.SyncTransforms();
            Plugin.DebugLog($"3BMod refreshed room collision bounds: {roomComposite.bounds}.");
        }

        private Bounds CalculateWalkableBounds(Collider2D[] walkableColliders)
        {
            if (walkableColliders == null || walkableColliders.Length == 0)
            {
                return new Bounds(
                    roomRoot != null ? roomRoot.transform.position : TestRoomPosition,
                    new Vector3(16f, 9f, 0f));
            }

            var bounds = walkableColliders[0].bounds;
            for (var index = 1; index < walkableColliders.Length; index++)
            {
                bounds.Encapsulate(walkableColliders[index].bounds);
            }
            return bounds;
        }

        private void CreateTiledFloor(Bounds bounds)
        {
            Debug.Log("3BMod creating test-room floor tiles.");
            DestroyTiledFloor();

            floorRoot = new GameObject("3BMod Test Floor Tiles");
            floorTileTexture = CreateFloorTileTexture();
            floorTileSprite = Sprite.Create(
                floorTileTexture,
                new Rect(0f, 0f, floorTileTexture.width, floorTileTexture.height),
                new Vector2(0.5f, 0.5f),
                floorTileTexture.width,
                0,
                SpriteMeshType.FullRect);
            floorTileSprite.name = "3BMod Test Floor Tile";
            Debug.Log("3BMod created the test-room floor tile sprite.");

            var halfTile = FloorTileSize * 0.5f;
            var tileCount = 0;
            for (var y = bounds.min.y + halfTile; y < bounds.max.y; y += FloorTileSize)
            {
                for (var x = bounds.min.x + halfTile; x < bounds.max.x; x += FloorTileSize)
                {
                    var tile = new GameObject($"Floor Tile {tileCount++}");
                    tile.transform.SetParent(floorRoot.transform, false);
                    tile.transform.position = new Vector3(x, y, 0f);
                    tile.transform.localScale = Vector3.one * (FloorTileSize * 1.01f);

                    var renderer = tile.AddComponent<SpriteRenderer>();
                    renderer.sprite = floorTileSprite;
                    renderer.sortingLayerName = FloorSortingLayer;
                    renderer.sortingOrder = FloorSortingOrder;
                }
            }

            Plugin.Log?.LogInfo(
                $"[3B39.1] Generated {tileCount} test-room floor tiles within " +
                $"{bounds.size}; sortingLayer={FloorSortingLayer}, " +
                $"sortingOrder={FloorSortingOrder}, z=0.");
            Debug.Log(
                $"3BMod generated {tileCount} test-room floor tiles within {bounds.size}.");
        }

        private static Texture2D CreateFloorTileTexture()
        {
            const int size = 64;
            const int border = 3;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "3BMod Test Floor Tile Texture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            var pixels = new Color32[size * size];
            var baseColor = new Color32(177, 188, 198, 255);
            var highlight = new Color32(203, 212, 219, 255);
            var borderColor = new Color32(92, 106, 119, 255);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var isBorder =
                        x < border ||
                        x >= size - border ||
                        y < border ||
                        y >= size - border;
                    var isHighlight =
                        !isBorder &&
                        (x == border || y == border);
                    pixels[y * size + x] = isBorder
                        ? borderColor
                        : isHighlight
                            ? highlight
                            : baseColor;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private void DestroyTiledFloor()
        {
            if (floorRoot != null)
            {
                Destroy(floorRoot);
                floorRoot = null;
            }
            if (floorTileSprite != null)
            {
                Destroy(floorTileSprite);
                floorTileSprite = null;
            }
            if (floorTileTexture != null)
            {
                Destroy(floorTileTexture);
                floorTileTexture = null;
            }
        }

        private void SpawnWeaponPickups(Bounds roomBounds)
        {
            DestroyPickupRoot();

            pickupRoot = new GameObject("3BMod Test Weapons");
            if (testPlayer == null)
            {
                testPlayer = FindCurrentPlayer();
            }
            if (testPlayer != null)
            {
                pickupRoot.transform.SetParent(testPlayer.transform.parent, false);
            }

            var prefab = Resources.Load<GameObject>("Prefabs/Resources/WeaponPickUp");
            if (prefab == null)
            {
                Plugin.Log?.LogError("Could not load the native weapon-pickup prefab.");
                return;
            }

            var usableWidth = Mathf.Max(6f, roomBounds.size.x - 2f);
            var spacing = Mathf.Min(
                2.2f,
                usableWidth / (WeaponTypes.Length - 1));
            var startX = -spacing * (WeaponTypes.Length - 1) * 0.5f;
            var weaponY = Mathf.Min(
                roomBounds.max.y - 2.5f,
                roomBounds.center.y + 10f);
            Plugin.DebugLog(
                $"3BMod weapon row: y={weaponY}, spacing={spacing}, " +
                $"roomMinY={roomBounds.min.y}, roomMaxY={roomBounds.max.y}.");

            for (var index = 0; index < WeaponTypes.Length; index++)
            {
                var position = new Vector3(
                    roomBounds.center.x + startX + spacing * index,
                    weaponY,
                    0f);
                var pickupObject = Instantiate(prefab, position, Quaternion.identity, pickupRoot.transform);
                pickupObject.name = $"1级叛教者武器 {WeaponTypes[index]}";

                var pickup = pickupObject.GetComponent<PickUp>();
                if (pickup != null)
                {
                    pickup.MagnetToPlayer = false;
                    pickup.DisableSeperation = true;
                    pickup.Bounce = false;
                    pickup.Speed = 0f;
                    pickup.DestroysAfterDelay = false;
                    pickup.AddToInventory = false;
                }

                var rigidbody = pickupObject.GetComponent<Rigidbody2D>();
                if (rigidbody != null)
                {
                    rigidbody.bodyType = RigidbodyType2D.Kinematic;
                    rigidbody.velocity = Vector2.zero;
                }

                var interaction = pickupObject.GetComponent<Interaction_WeaponPickUp>();
                if (interaction == null)
                {
                    Destroy(pickupObject);
                    continue;
                }

                var marker = pickupObject.AddComponent<TestWeaponPickupMarker>();
                marker.WeaponType = WeaponTypes[index];
                interaction.SetWeapon(
                    WeaponTypes[index],
                    1,
                    Interaction_WeaponPickUp.Types.Weapon);
                var watcher = pickupObject.AddComponent<TestWeaponPickupWatcher>();
                watcher.Owner = this;
                watcher.Interaction = interaction;
                watcher.WeaponType = WeaponTypes[index];
                weaponPickups.Add(interaction);
            }

            pickupRoot.SetActive(testObjectsVisible);
        }

        private IEnumerator SpawnTrainingDummy(Bounds roomBounds)
        {
            DestroyTrainingDummy();

            var assetHandle = Addressables.LoadAssetAsync<GameObject>(TrainingDummyAddress);
            var timeout = Time.realtimeSinceStartup + 20f;
            while (!assetHandle.IsDone && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            if (!assetHandle.IsDone ||
                assetHandle.Status != AsyncOperationStatus.Succeeded ||
                assetHandle.Result == null)
            {
                Debug.LogError(
                    $"3BMod could not load the training-dummy enemy: " +
                    $"done={assetHandle.IsDone}, status={assetHandle.Status}, " +
                    $"error={assetHandle.OperationException}");
                if (assetHandle.IsValid())
                {
                    Addressables.Release(assetHandle);
                }
                yield break;
            }

            dummyAssetHandle = assetHandle;
            dummyRoot = Instantiate(assetHandle.Result, roomRoot.transform);
            dummyRoot.name = "3BMod 无限血量假人";
            dummyRoot.SetActive(false);
            dummyRoot.transform.position = new Vector3(
                roomBounds.center.x,
                Mathf.Min(roomBounds.max.y - 5f, roomBounds.center.y + 13.5f),
                0f);

            foreach (var unit in dummyRoot.GetComponentsInChildren<UnitObject>(true))
            {
                unit.enabled = false;
                unit.StopAllCoroutines();
            }

            foreach (var body in dummyRoot.GetComponentsInChildren<Rigidbody2D>(true))
            {
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.gravityScale = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }

            var health = dummyRoot.GetComponentInChildren<Health>(true);
            var guardian = dummyRoot.GetComponentInChildren<EnemySimpleGuardian>(true);
            if (health == null || guardian == null)
            {
                Debug.LogError(
                    "3BMod loaded the training-dummy enemy without its native " +
                    $"Health or EnemySimpleGuardian components: " +
                    $"health={health != null}, guardian={guardian != null}.");
                DestroyTrainingDummy();
                yield break;
            }

            health.SetTeam(Health.Team.Team2);
            ConfigureTrainingDummyHealth(health);

            dummyRoot.AddComponent<TestTrainingDummy>().Initialize(health);
            meleeTrainingDummy = dummyRoot.AddComponent<TestStationaryAttackDummy>();
            meleeTrainingDummy.Initialize(guardian);
            dummyRoot.SetActive(testObjectsVisible);
            var collidersBeforeVisuals = DescribeColliders(dummyRoot);

            var collidersAfterVisuals = DescribeColliders(dummyRoot);
            Plugin.DebugLog(
                $"3BMod spawned native-enemy training dummy {TrainingDummyAddress} at " +
                $"{dummyRoot.transform.position}, layer={dummyRoot.layer}, " +
                $"health={health.HP:F0}/{health.totalHP:F0}, " +
                $"movementEnabled={meleeTrainingDummy.MovementEnabled}, " +
                $"attackEnabled={meleeTrainingDummy.AttackEnabled}, " +
                $"collidersBeforeVisuals=[{collidersBeforeVisuals}], " +
                $"collidersAfterVisuals=[{collidersAfterVisuals}].");
        }

        private static string DescribeColliders(GameObject root)
        {
            return string.Join(
                ";",
                root.GetComponentsInChildren<Collider2D>(true)
                    .Select(collider =>
                        $"{collider.name}:{collider.GetType().Name}:" +
                        $"enabled={collider.enabled}:" +
                        $"center={collider.bounds.center}:" +
                        $"size={collider.bounds.size}"));
        }

        private void DestroyTrainingDummy()
        {
            meleeTrainingDummy = null;
            if (dummyRoot != null)
            {
                Destroy(dummyRoot);
                dummyRoot = null;
            }

            if (dummyAssetHandle.IsValid())
            {
                Addressables.Release(dummyAssetHandle);
                dummyAssetHandle = default(AsyncOperationHandle<GameObject>);
            }

        }

        private IEnumerator SpawnRangedTrainingDummy(Bounds roomBounds)
        {
            DestroyRangedTrainingDummy();

            var assetHandle =
                Addressables.LoadAssetAsync<GameObject>(RangedTrainingDummyAddress);
            var timeout = Time.realtimeSinceStartup + 20f;
            while (!assetHandle.IsDone && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            if (!assetHandle.IsDone ||
                assetHandle.Status != AsyncOperationStatus.Succeeded ||
                assetHandle.Result == null)
            {
                Debug.LogError(
                    $"3BMod could not load the ranged training dummy: " +
                    $"done={assetHandle.IsDone}, status={assetHandle.Status}, " +
                    $"error={assetHandle.OperationException}");
                if (assetHandle.IsValid())
                {
                    Addressables.Release(assetHandle);
                }
                yield break;
            }

            rangedDummyAssetHandle = assetHandle;
            rangedDummyRoot = Instantiate(assetHandle.Result, roomRoot.transform);
            rangedDummyRoot.name = "3BMod 无限血量远程假人";
            rangedDummyRoot.SetActive(false);
            var playerBodyWidth = GetPlayerBodyWidth(testPlayer);
            rangedDummyRoot.transform.position =
                dummyRoot.transform.position +
                Vector3.right * playerBodyWidth * RangedDummyBodySpacing;

            foreach (var body in rangedDummyRoot.GetComponentsInChildren<Rigidbody2D>(true))
            {
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.gravityScale = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }

            var health = rangedDummyRoot.GetComponentInChildren<Health>(true);
            var turret = rangedDummyRoot.GetComponentInChildren<EnemyTurrret>(true);
            if (health == null || turret == null)
            {
                Debug.LogError(
                    "3BMod loaded the ranged training dummy without its native " +
                    $"Health or EnemyTurrret components: health={health != null}, " +
                    $"turret={turret != null}.");
                DestroyRangedTrainingDummy();
                yield break;
            }

            health.SetTeam(Health.Team.Team2);
            ConfigureTrainingDummyHealth(health);

            // Keep the native turret update and ShootArrowRoutine intact. The
            // turret never moves; these values only keep a player target and
            // shorten the gap between native arrow volleys.
            turret.DetectEnemyRange = 100f;
            turret.VisionRange = 100;
            turret.ShotsToFire = 1;
            turret.TimeBetweenShooting = RangedDummyVolleyInterval;
            turret.ShootDelayTime = RangedDummyInitialShotDelay;
            rangedTrainingTurret = turret;
            turret.StopAllCoroutines();
            turret.enabled = false;

            rangedDummyRoot
                .AddComponent<TestTrainingDummy>()
                .Initialize(health);
            rangedDummyRoot.SetActive(testObjectsVisible);
            Plugin.DebugLog(
                $"3BMod spawned native ranged-enemy training dummy " +
                $"{RangedTrainingDummyAssetPath} at " +
                $"{rangedDummyRoot.transform.position}, layer={rangedDummyRoot.layer}, " +
                $"health={health.HP:F0}/{health.totalHP:F0}, " +
                $"shots={turret.ShotsToFire}, interval={turret.TimeBetweenShooting:F2}, " +
                $"attackEnabled={turret.enabled}, " +
                $"playerBodyWidth={playerBodyWidth:F2}, " +
                $"bodySpacing={RangedDummyBodySpacing:F0}, " +
                $"distance={Vector3.Distance(dummyRoot.transform.position, rangedDummyRoot.transform.position):F2}.");
        }

        private void DestroyRangedTrainingDummy()
        {
            rangedTrainingTurret = null;
            if (rangedDummyRoot != null)
            {
                Destroy(rangedDummyRoot);
                rangedDummyRoot = null;
            }

            if (rangedDummyAssetHandle.IsValid())
            {
                Addressables.Release(rangedDummyAssetHandle);
                rangedDummyAssetHandle =
                    default(AsyncOperationHandle<GameObject>);
            }
        }

        private static void ConfigureTrainingDummyHealth(Health health)
        {
            health.IgnoreLocationHPBuff = true;
            health.DestroyOnDeath = false;
            health.GodMode = Health.CheatMode.Immortal;
            health.CanBePoisoned = false;
            health.CanBeIced = false;
            health.CanBeCharmed = false;
            health.CanBeElectrified = false;
            health.CanBeBurned = false;
            health.CanBeTurnedIntoCritter = false;
            health.CanBeKilledByTarot = false;
            health.BloodOnHit = false;
            health.BloodOnDie = false;
            health.ImpactOnHit = true;
            health.ImpactOnHitColor = Color.white;
            health.totalHP = TrainingDummyMaxHealth;
            health.InitHP();
            health.totalHP = TrainingDummyMaxHealth;
            health.HP = TrainingDummyMaxHealth;
        }

        private static float GetPlayerBodyWidth(PlayerFarming player)
        {
            if (player != null)
            {
                var collider = player.GetComponentInChildren<Collider2D>(true);
                if (collider != null && collider.bounds.size.x > 0.1f)
                {
                    return collider.bounds.size.x;
                }
            }

            // The game's player collider is close to one world unit wide. This
            // fallback only keeps the arena usable if the collider is not ready.
            return 1f;
        }

        private void EquipWeaponAndResetPickups(EquipmentType type, StateMachine state)
        {
            var player = state.GetComponent<PlayerFarming>();
            if (player == null)
            {
                return;
            }

            player.playerWeapon.StopAttackRoutine();
            player.playerWeapon.StopHeavyAttackRoutine();
            player.playerWeapon.ForceWeapons = true;
            player.playerWeapon.SetWeapon(type, 1);
            player.currentWeaponLevel = 1;
            player.HoldingAttack = false;
            player.HeavyAttackCharge = 0f;
            state.CURRENT_STATE = StateMachine.State.Idle;
            Plugin.DebugLog($"3BMod equipped test weapon: {type}, level=1.");

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayOneShot("event:/player/weapon_equip", player.transform.position);
            }

            DetectWeaponPickup(type);
        }

        internal void OnWeaponPickupDetected(EquipmentType type)
        {
            if (!inTestRoom)
            {
                return;
            }

            DetectWeaponPickup(type);
        }

        private void DetectWeaponPickup(EquipmentType type)
        {
            if (respawnPending)
            {
                return;
            }

            foreach (var pickup in weaponPickups)
            {
                if (pickup == null)
                {
                    continue;
                }

                foreach (var renderer in pickup.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = false;
                }

                foreach (var collider in pickup.GetComponentsInChildren<Collider2D>(true))
                {
                    collider.enabled = false;
                }
            }

            if (!respawnPending)
            {
                StartCoroutine(RespawnWeaponsAfterDelay(sessionVersion));
            }
        }

        private IEnumerator RespawnWeaponsAfterDelay(int expectedVersion)
        {
            respawnPending = true;
            yield return new WaitForSecondsRealtime(3f);

            if (!inTestRoom || expectedVersion != sessionVersion || roomRoot == null)
            {
                respawnPending = false;
                yield break;
            }

            var walkableColliders = FindWalkableColliders();
            var bounds = CalculateWalkableBounds(walkableColliders);

            SpawnWeaponPickups(bounds);
            respawnPending = false;
        }

        private void DestroyPickupRoot()
        {
            weaponPickups.Clear();
            if (pickupRoot != null)
            {
                Destroy(pickupRoot);
                pickupRoot = null;
            }
        }

        private void ShowExitPrompt(PlayerFarming player)
        {
            if (exitWindow != null || Lamb.UI.UIManager.Instance == null)
            {
                return;
            }

            promptOpen = true;
            Time.timeScale = 0f;
            SimulationManager.Pause();

            if (UINavigatorNew.Instance != null)
            {
                UINavigatorNew.Instance.AllowInputOnlyFromPlayer = player;
            }

            exitWindow = Lamb.UI.UIManager.Instance.ConfirmationWindowTemplate
                .Instantiate<UIMenuConfirmationWindow>();
            exitWindow.Configure(
                bossNormalRoomSession
                    ? "Boss测试"
                    : "测试房间",
                bossNormalRoomSession
                    ? "是否退出正常Boss测试"
                    : "是否退出测试房间",
                false);
            SetConfirmationButtonLabel(exitWindow, "_confirmButton", "是");
            SetConfirmationButtonLabel(exitWindow, "_cancelButton", "否");
            exitWindow.OnCancel = () =>
            {
                if (AudioManager.Instance != null)
                {
                    UIManager.PlayAudio("event:/ui/close_menu");
                }
            };
            exitWindow.OnConfirm = ReturnToMainMenu;
            exitWindow.OnHidden += () =>
            {
                exitWindow = null;
                promptOpen = false;
                if (!exiting)
                {
                    Time.timeScale = 1f;
                    SimulationManager.UnPause();
                }
            };
            exitWindow.Show(false);
        }

        private static void SetConfirmationButtonLabel(
            UIMenuConfirmationWindow window,
            string fieldName,
            string text)
        {
            var button = AccessTools.Field(typeof(UIMenuConfirmationWindow), fieldName)
                ?.GetValue(window) as MMButton;
            var label = button?.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                return;
            }

            foreach (var component in label.GetComponents<Component>())
            {
                var typeName = component.GetType().FullName ?? string.Empty;
                if (typeName == "I2.Loc.Localize" || typeName.StartsWith("I2.Loc.LocalizeTarget", StringComparison.Ordinal))
                {
                    Destroy(component);
                }
            }

            label.text = text;
        }

        private void ReturnToMainMenu()
        {
            if (exiting)
            {
                return;
            }

            exiting = true;
            inTestRoom = false;
            hasWalkableBounds = false;
            promptOpen = false;
            entering = false;
            bossNormalRoomSession = false;
            sessionVersion++;
            respawnPending = false;
            if (forceWeaponsCaptured && testPlayerWeapon != null)
            {
                testPlayerWeapon.ForceWeapons = originalForceWeapons;
            }
            DestroyPickupRoot();
            DestroyTrainingDummy();
            DestroyRangedTrainingDummy();
            DestroySpawnedEnemies();
            DestroyTiledFloor();
            DestroyCheatMenu();
            DestroyAiGoat();
            TestRoomDirectPathingPatch.ResetLogState();
            TrinketManager.RemoveAllTrinkets();

            if (Lamb.UI.UIManager.Instance != null)
            {
                Lamb.UI.UIManager.Instance.ForceBlockPause = false;
            }

            Time.timeScale = 1f;
            SimulationManager.UnPause();

            try
            {
                MMTransition.Play(
                    MMTransition.TransitionType.ChangeSceneAutoResume,
                    MMTransition.Effect.BlackFade,
                    MainMenuScene,
                    2f,
                    string.Empty,
                    null,
                    RestoreOriginalState);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogError(
                    "3BMod could not start the test-room exit transition: " +
                    exception);
                RestoreOriginalState();
            }
        }

        private void RestoreOriginalState()
        {
            if (unlimitedFervourCaptured)
            {
                var accessibility = SettingsManager.Settings?.Accessibility;
                if (accessibility != null)
                {
                    accessibility.UnlimitedFervour = originalUnlimitedFervour;
                }
                unlimitedFervourCaptured = false;
            }

            if (originalData != null)
            {
                DataManager.Instance = originalData;
                SaveAndLoad.SAVE_SLOT = originalSaveSlot;
                SaveAndLoad.Loaded = originalSaveLoaded;
                DifficultyManager.ForceDifficulty(originalDifficulty);
            }

            originalData = null;
            roomRoot = null;
            floorRoot = null;
            floorTileSprite = null;
            floorTileTexture = null;
            hasWalkableBounds = false;
            pickupRoot = null;
            spawnedEnemyRoot = null;
            dummyRoot = null;
            rangedDummyRoot = null;
            meleeTrainingDummy = null;
            rangedTrainingTurret = null;
            testObjectsVisible = true;
            spawnConsole = null;
            exitWindow = null;
            testPlayer = null;
            testPlayerWeapon = null;
            forceWeaponsCaptured = false;
            if (roomAssetHandle.IsValid())
            {
                Addressables.Release(roomAssetHandle);
                roomAssetHandle = default(AsyncOperationHandle<GameObject>);
            }
            foreach (var handle in spawnedEnemyAssetHandles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            spawnedEnemyAssetHandles.Clear();
            exiting = false;
            bossNormalRoomSession = false;
            Plugin.DebugLog("Returned from the BloodyBattleBalance test room.");
        }

        private static PlayerFarming FindCurrentPlayer()
        {
            return PlayerFarming.Instance ??
                   PlayerFarming.players.FirstOrDefault(player => player != null) ??
                   FindObjectOfType<PlayerFarming>();
        }
    }
}
