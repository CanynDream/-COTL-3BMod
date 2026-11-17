# -COTL-3B-Mod-resource

## Agent-assisted development

3BMod 的后续开发接入 Matt Pocock 的工程技能工作流。开始新功能、疑难缺陷、
架构调整或跨对话交接前，先读
[`docs/agents/engineering-workflow.md`](docs/agents/engineering-workflow.md)。
项目测试责任、禁止自行启动游戏、双输入基线和现有任务记录规则优先于通用
技能默认行为。

## BloodyBattleBalance (3BMod) development environment

Current release: `v0.2.0`

## Installed runtime

- Game: Unity 2022.3.62f2, 64-bit Mono
- BepInEx: 5.4.23.6, Windows x64
- Harmony: HarmonyX bundled with BepInEx (`BepInEx/core/0Harmony.dll`)

The loader files were extracted directly into the game root:

- `BepInEx/`
- `winhttp.dll`
- `doorstop_config.ini`
- `.doorstop_version`
- `changelog.txt`

## Project

The starter plugin is in `ModDev/BloodyBattleBalance`. Its display name is
`Bloody Battle Balance (3BMod)`, and its GUID is
`local.cultofthelamb.bloodybattlebalance`.

All project features must support both Steam keyboard/mouse and controller input.
New UI and gameplay mechanics must keep both paths reachable and test both where
practical. See `AGENTS.md` in the game root for the permanent project rules.

The project references:

- BepInEx and HarmonyX from `BepInEx/core`
- The game's `Assembly-CSharp.dll`
- `Assembly-CSharp-firstpass.dll`
- The required Unity core assemblies under `Cult Of The Lamb_Data/Managed`
- Microsoft's .NET Framework 4.7.2 reference assemblies, matching the game build

The build also produces the early startup patcher in
`BepInEx/patchers/3BMod.StartupPatcher.dll`. It must stay installed because the
splash scene starts before normal Harmony plugins are loaded.

Build either Debug or Release from PowerShell:

```powershell
.\ModDev\build.ps1 -Configuration Debug
```

The plugin DLL and symbols are copied to:

```text
BepInEx/plugins/3BMod/
```

The preloader patcher DLL and symbols are copied to:

```text
BepInEx/patchers/
```

On startup, the plugin verifies that a temporary Harmony patch can be applied
and removed. Runtime diagnostics are written to `BepInEx/LogOutput.log`.

Once the main menu finishes loading, the preloader patch displays a native
in-game confirmation window addressed to 大肥鱼. The window uses the game's own
font, input navigation, and modal UI.

At startup, the preloader patch skips the developer logo animation, publisher
video, and controller recommendation, then leaves the game at the normal
"press any button to start" screen. After the player confirms and the main menu
opens, the welcome dialog is displayed.

This release contains the first seven-weapon balance and optimization pass and
the isolated in-game test room. New weapon behavior remains implemented as
Harmony patches under the `BloodyBattleBalance` namespace.
