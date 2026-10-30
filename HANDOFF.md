# BloodyBattleBalance v0.0.1 handoff

Last updated: 2026-10-30

## Role and project direction

- The user is the game designer and creative decision-maker.
- The assistant is 大肥鱼, the implementer and technical tester.
- Target mod: `BloodyBattleBalance`, abbreviated `3BMod`.
- Long-term gameplay direction: harder enemy attacks, new weapon mechanics, and
  an overall more difficult game flow.
- No enemy or weapon gameplay changes have been implemented yet.

Dual-input support is mandatory. Every custom menu, popup, prompt, and gameplay
feature must work with both Steam keyboard/mouse and controller. Prefer the
game's `UINavigator`, input abstractions, selectable UI, and control-prompt
systems.

## Environment

- Game: Cult of the Lamb
- Unity: `2022.3.62f2`, 64-bit Mono
- Loader: BepInEx `5.4.23.6`, Windows x64
- Harmony: HarmonyX bundled with BepInEx
- .NET target: .NET Framework `4.7.2`
- Game root:
  `D:\Steam\steamapps\common\Cult of the Lamb`
- Source root:
  `D:\Steam\steamapps\common\Cult of the Lamb\ModDev`

BepInEx, Harmony, the game binaries, generated DLLs, caches, and verification
screenshots are installed locally but are intentionally excluded from Git.

## Current release and build output

- Mod/plugin version: `0.0.1`
- Startup patcher version: `0.0.1`
- Installed plugin:
  `BepInEx\plugins\3BMod\BloodyBattleBalance.dll`
- Installed preloader patcher:
  `BepInEx\patchers\3BMod.StartupPatcher.dll`
- The currently installed binaries were built in Release configuration on
  2026-10-30 around 01:01 local time.

Release build command, run from the game root:

```powershell
.\ModDev\build.ps1 -Configuration Release
```

The build script rebuilds both projects and copies the outputs into the correct
BepInEx directories. Visual Studio's SDK cache may require running the build
outside the restricted sandbox.

## Source layout

- `ModDev\BloodyBattleBalance\Plugin.cs`
  - BepInEx plugin entry point.
  - GUID: `local.cultofthelamb.bloodybattlebalance`.
  - Applies Harmony patches and verifies a temporary Harmony detour.
- `ModDev\BloodyBattleBalance\HarmonySmokeTest.cs`
  - Confirms Harmony patching and unpatching at startup.
- `ModDev\StartupPatcher\StartupPatcher.cs`
  - BepInEx Preloader patcher.
  - Skips developer/publisher/controller intro content.
  - Injects the native welcome popup after `MainMenuController.StartInput()`.
- `ModDev\build.ps1`
  - Rebuilds the Release or Debug plugin and patcher.
- `ModDev\README.md`
  - Setup and build notes.
- `AGENTS.md` and `ModDev\AGENTS.md`
  - Permanent team roles, dual-input rule, and context-handoff rule.

## Implemented startup behavior

The startup patcher modifies the generated
`LoadMainMenu/<RunSplashScreens>d__9.MoveNext` coroutine before
`Assembly-CSharp` is loaded.

Current intended sequence:

1. Skip the developer logo, Devolver publisher video, and controller prompt.
2. Wait about 1.5 seconds for Unity resources and `MMTransition` to initialize.
3. Transition to the normal `Main Menu` scene.
4. Display the normal “press any button to start” title screen.
5. On the game's own confirmation event, execute
   `MainMenuController.StartInput()`.
6. Show the main menu.
7. Display the native confirmation window titled `3BMod / 策划验收`.

The welcome popup is injected at the end of `MainMenuController.StartInput()`,
after `UIMenuBase.Show()` is called for the main menu. It is not supposed to
appear before the player confirms the title screen.

Popup copy currently says:

- `策划大人，开发环境已经就位。`
- `我是大肥鱼，血管已接通，规则已咬开。`
- `敌人正在磨牙，新武器也准备好了第一口惊喜。`
- Signed as `大肥鱼，负责挨刀与报信`.

## Known issue that must be fixed next

The user reports that moving the mouse on the “press any button to start” screen
is incorrectly treated as confirmation and enters the main menu.

An attempted fix inserted an early guard at the beginning of
`MainMenuController.StartInput()` using:

- `RewiredGameplayInputSource.GetAnyButtonDownExcludingMouse(null)`
- `UnityEngine.Input.anyKeyDown`

That attempted change was rolled back because the user then reported that the
main menu contained no buttons. The current `v0.0.1` source does not contain
that guard. Do not re-apply it unchanged.

Other unresolved input concern:

- Control prompts can display controller glyphs while the user is in Steam
  keyboard/mouse mode. Active-device switching and prompt refresh must be
  verified and fixed through the game's input/UINavigator systems.

## Recommended next debugging path

1. Reproduce from Steam with BepInEx cache cleared.
2. Read `BepInEx\LogOutput.log` and the Unity `Player.log`.
3. Find the actual source that invokes `MainMenuController.StartInput()`.
   It is likely a serialized UnityEvent, animator event, or title-screen UI
   component rather than a direct managed call.
4. Prevent mouse movement from raising that event, or reject it before any
   menu state is changed. Preserve the normal `Show(true)` path so all main-menu
   buttons are created and populated.
5. Do not add an early `ret` inside `StartInput()` unless the menu can still
   complete initialization. The previous attempt demonstrated this failure.
6. Test all required paths before declaring the issue fixed:
   - Mouse movement only: remains on title screen.
   - Mouse left click: enters the main menu.
   - Keyboard key: enters the main menu.
   - Controller button: enters the main menu.
   - Main menu buttons are visible and navigable with both input types.
   - Welcome popup appears only after the main menu appears.
   - Popup can be confirmed with keyboard/mouse and controller.

## Verification state

- Release build for `v0.0.1`: 0 warnings, 0 errors.
- BepInEx and Harmony load successfully.
- Startup patcher is recognized by BepInEx.
- Earlier builds successfully reached the main menu and displayed the native
  welcome popup.
- The current release is not fully accepted by the designer because of the
  mouse-movement confirmation bug.
- Automated synthetic key/mouse events are unreliable in this Unity/Rewired
  game. Prefer real user verification or test at the specific game event source.

Useful runtime checks:

```powershell
Get-Content "BepInEx\LogOutput.log" -Tail 200
```

Look for:

- `Loaded ... patcher method ... from [3BMod.StartupPatcher]`
- `3BMod bypassed startup intros and queued the post-input welcome popup.`
- `Main Menu Controller_SHOWN`
- `Confirmation Menu(Clone)_SHOWN`
- `InvalidProgramException`
- `NullReferenceException` in `SkeletonAnimationLODGlobalManager.Update()`
  (this appears frequently in normal game logs and may be unrelated)

## Git state

- Repository root: `D:\Steam\steamapps\common\Cult of the Lamb\ModDev`
- Branch: `main`
- Release commit: `c06e91b` (`Release v0.0.1`)
- Annotated tag: `v0.0.1` (tag object `d695bbf`)
- Remote: none configured
- Push/upload is intentionally paused by the designer.
- Working tree contains an uncommitted modification to `ModDev\AGENTS.md` for
  the new context-handoff rule.
- This `HANDOFF.md` file will also be untracked until a later commit.
- Do not push or create a remote repository until the designer explicitly
  resumes that task and provides the target repository.

## Continuation instruction for the new conversation

Continue from `BloodyBattleBalance v0.0.1`. Read this document and both
`AGENTS.md` files first. The next immediate task is to diagnose and correctly
fix mouse movement being treated as confirmation on the title screen without
breaking main-menu population or dual-input support. Git upload remains paused.
