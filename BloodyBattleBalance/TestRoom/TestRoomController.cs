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
using System.IO;
using System.Linq;
using System.Reflection;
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
        private const float FloorTileSize = 2f;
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
        private GameObject dummyRoot;
        private GameObject rangedDummyRoot;
        private TestStationaryAttackDummy meleeTrainingDummy;
        private EnemyTurrret rangedTrainingTurret;
        private GameObject buttonObject;
        private Sprite floorTileSprite;
        private Texture2D floorTileTexture;
        private UIMenuConfirmationWindow exitWindow;
        private TestRoomCheatMenu cheatMenu;
        private AsyncOperationHandle<GameObject> roomAssetHandle;
        private AsyncOperationHandle<GameObject> dummyAssetHandle;
        private AsyncOperationHandle<GameObject> rangedDummyAssetHandle;
        private bool entering;
        private bool exiting;
        private bool promptOpen;
        private bool respawnPending;
        private int sessionVersion;
        private PlayerFarming testPlayer;
        private PlayerWeapon testPlayerWeapon;
        private bool originalForceWeapons;
        private bool forceWeaponsCaptured;
        private bool originalUnlimitedFervour;
        private bool unlimitedFervourCaptured;
        private bool inputBindingsLogged;

        internal static bool IsInTestRoom => instance != null && instance.inTestRoom;
        internal static GameObject TestRoomRootObject =>
            IsInTestRoom ? instance.roomRoot : null;

        private bool inTestRoom;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Plugin.Log?.LogInfo("Test-room controller initialized.");
        }

        private void Update()
        {
            Tick();
        }

        internal void Tick()
        {
            if (!inTestRoom)
            {
                EnsureMainMenuInputFocus();
                return;
            }

            if (entering || exiting || promptOpen || MMTransition.IsPlaying)
            {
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
            }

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

        private void EnsureMainMenuInputFocus()
        {
            if (entering || exiting || MMTransition.IsPlaying)
            {
                return;
            }

            if (buttonObject == null)
            {
                buttonObject = GameObject.Find(ButtonObjectName);
                if (buttonObject == null)
                {
                    return;
                }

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

        public static void InjectMainMenuButton()
        {
            EnsureInstance();

            var patcherPath = Path.Combine(
                BepInEx.Paths.PatcherPluginPath,
                "3BMod.StartupPatcher.dll");
            var patcherType = Assembly.LoadFrom(patcherPath).GetType(
                "BloodyBattleBalance.StartupPatcher.StartupPatcher",
                false);
            var callbackField = patcherType?.GetField(
                "StartTestRoomCallback",
                BindingFlags.Public | BindingFlags.Static);
            callbackField?.SetValue(null, new Action(StartSession));
        }

        public static void StartSession()
        {
            EnsureInstance();

            if (instance.entering || instance.inTestRoom)
            {
                return;
            }

            instance.StartCoroutine(instance.EnterTestRoom());
        }

        internal static void Initialize()
        {
            EnsureInstance();
        }

        private static void EnsureInstance()
        {
            if (instance != null)
            {
                return;
            }

            Plugin.EnsureRuntimeInitialized();
            var controllerObject = new GameObject("3BMod Test Room Controller");
            DontDestroyOnLoad(controllerObject);
            instance = controllerObject.AddComponent<TestRoomController>();
        }

        private static void BeginBuildTestRoom()
        {
            EnsureInstance();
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
            if (buttonObject != null)
            {
                return;
            }

            var mainMenu = UIMainMenuController.Instance != null
                ? UIMainMenuController.Instance.MainMenu
                : null;
            if (mainMenu == null)
            {
                mainMenu = FindObjectsOfType<MainMenu>()
                    .FirstOrDefault(menu => menu != null && menu.gameObject.scene.IsValid());
            }
            if (mainMenu == null)
            {
                Plugin.Log?.LogWarning("Could not find the active main menu.");
                return;
            }

            var achievementsButton = AccessTools.Field(typeof(MainMenu), "_achievementsButton")
                ?.GetValue(mainMenu) as Button;
            var quitButton = AccessTools.Field(typeof(MainMenu), "_quitButton")
                ?.GetValue(mainMenu) as Button;
            var existing = mainMenu.transform
                .GetComponentsInChildren<Button>(true)
                .FirstOrDefault(button => button.gameObject.name == ButtonObjectName);
            if (existing != null)
            {
                buttonObject = existing.gameObject;
                HideClonedAlerts(buttonObject);
                ConfigureButtonNavigation(existing, achievementsButton, quitButton);
                return;
            }

            var template = achievementsButton != null ? achievementsButton : quitButton;
            if (template == null)
            {
                Plugin.Log?.LogWarning("Could not find a native main-menu button to clone.");
                return;
            }

            var clone = Instantiate(template.gameObject, template.transform.parent, false);
            clone.name = ButtonObjectName;
            clone.SetActive(false);
            HideClonedAlerts(clone);

            var targetIndex = quitButton != null
                ? quitButton.transform.GetSiblingIndex()
                : template.transform.GetSiblingIndex() + 1;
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
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(StartSession);
            ConfigureButtonNavigation(button, achievementsButton, quitButton);

            clone.SetActive(true);
            buttonObject = clone;

            if (template.transform.parent is RectTransform parentRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }

            Plugin.Log?.LogInfo("Added the main-menu test-room button.");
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

            Debug.Log(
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
            originalData = DataManager.Instance;
            originalSaveSlot = SaveAndLoad.SAVE_SLOT;
            originalSaveLoaded = SaveAndLoad.Loaded;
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
            TestRoomGameplaySetup.UnlockHeavyAttackForTestData(testData);

            var mediumDifficulty = Array.IndexOf(
                DifficultyManager.AllAvailableDifficulties(),
                DifficultyManager.Difficulty.Medium);
            testData.MetaData.Difficulty = Mathf.Max(0, mediumDifficulty);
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
                Debug.Log(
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
                ReturnToMainMenu();
                yield break;
            }

            roomRoot = Instantiate(roomHandle.Result);
            roomAssetHandle = roomHandle;
            roomRoot.name = "3BMod Test Room Instance";
            roomRoot.transform.position = TestRoomPosition;
            roomRoot.transform.rotation = Quaternion.identity;
            roomRoot.transform.localScale = Vector3.one;

            yield return null;
            yield return null;

            RemoveDoorsAndObstacles();
            Physics2D.SyncTransforms();
            RefreshRoomCollisionGeometry();

            var walkableColliders = FindWalkableColliders();
            var bounds = CalculateWalkableBounds(walkableColliders);
            var center = new Vector3(bounds.center.x, bounds.center.y, 0f);
            Debug.Log(
                $"3BMod boss-room bounds: center={bounds.center}, size={bounds.size}, " +
                $"colliders={walkableColliders.Length}.");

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

            if (Lamb.UI.UIManager.Instance != null)
            {
                Lamb.UI.UIManager.Instance.ForceBlockPause = true;
            }

            inTestRoom = true;
            CreateCheatMenu();
            entering = false;
            Plugin.Log?.LogInfo("Entered the BloodyBattleBalance test room.");
        }

        private void CreateCheatMenu()
        {
            DestroyCheatMenu();
            var menuObject = new GameObject("3BMod Test Room Cheat Menu");
            menuObject.transform.SetParent(transform, false);
            cheatMenu = menuObject.AddComponent<TestRoomCheatMenu>();
            cheatMenu.Initialize(
                testPlayer,
                meleeTrainingDummy,
                rangedTrainingTurret);
        }

        private void DestroyCheatMenu()
        {
            if (cheatMenu != null)
            {
                Destroy(cheatMenu.gameObject);
                cheatMenu = null;
            }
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
                Debug.Log(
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
            Debug.Log($"3BMod refreshed room collision bounds: {roomComposite.bounds}.");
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
                    tile.transform.position = new Vector3(x, y, 0.15f);
                    tile.transform.localScale = Vector3.one * (FloorTileSize * 1.01f);

                    var renderer = tile.AddComponent<SpriteRenderer>();
                    renderer.sprite = floorTileSprite;
                    renderer.sortingOrder = 1;
                }
            }

            Plugin.Log?.LogInfo(
                $"Generated {tileCount} test-room floor tiles within {bounds.size}.");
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
            Debug.Log(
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
            dummyRoot.SetActive(true);
            var collidersBeforeVisuals = DescribeColliders(dummyRoot);

            var collidersAfterVisuals = DescribeColliders(dummyRoot);
            Debug.Log(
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
            rangedDummyRoot.SetActive(true);
            Debug.Log(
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
            Debug.Log($"3BMod equipped test weapon: {type}, level=1.");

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
            exitWindow.Configure("测试房间", "是否退出测试房间", false);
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
            promptOpen = false;
            entering = false;
            sessionVersion++;
            respawnPending = false;
            if (forceWeaponsCaptured && testPlayerWeapon != null)
            {
                testPlayerWeapon.ForceWeapons = originalForceWeapons;
            }
            DestroyPickupRoot();
            DestroyTrainingDummy();
            DestroyRangedTrainingDummy();
            DestroyTiledFloor();
            DestroyCheatMenu();

            if (Lamb.UI.UIManager.Instance != null)
            {
                Lamb.UI.UIManager.Instance.ForceBlockPause = false;
            }

            Time.timeScale = 1f;
            SimulationManager.UnPause();

            MMTransition.Play(
                MMTransition.TransitionType.ChangeSceneAutoResume,
                MMTransition.Effect.BlackFade,
                MainMenuScene,
                2f,
                string.Empty,
                null,
                RestoreOriginalState);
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

            DataManager.Instance = originalData;
            SaveAndLoad.SAVE_SLOT = originalSaveSlot;
            SaveAndLoad.Loaded = originalSaveLoaded;
            originalData = null;
            roomRoot = null;
            floorRoot = null;
            pickupRoot = null;
            dummyRoot = null;
            rangedDummyRoot = null;
            meleeTrainingDummy = null;
            rangedTrainingTurret = null;
            exitWindow = null;
            testPlayer = null;
            testPlayerWeapon = null;
            forceWeaponsCaptured = false;
            if (roomAssetHandle.IsValid())
            {
                Addressables.Release(roomAssetHandle);
                roomAssetHandle = default(AsyncOperationHandle<GameObject>);
            }
            exiting = false;
            Plugin.Log?.LogInfo("Returned from the BloodyBattleBalance test room.");
        }

        private static PlayerFarming FindCurrentPlayer()
        {
            return PlayerFarming.Instance ??
                   PlayerFarming.players.FirstOrDefault(player => player != null) ??
                   FindObjectOfType<PlayerFarming>();
        }
    }
}
