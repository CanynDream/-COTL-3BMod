# BloodyBattleBalance development tools

This directory contains local, reproducible reverse-engineering tools for the
current Mono build of Cult of the Lamb. Tool binaries and downloaded archives
are ignored by Git.

## Installed tools

| Tool | Version | Purpose |
| --- | --- | --- |
| dnSpyEx | 6.6.0 | Browse/decompile game assemblies and attach the debugger to the running Unity player. |
| ILSpy | 11.2 | High-quality C# decompilation and project export. |
| AssetRipper | 2.0.0 | Export scenes, prefabs, textures, and other Unity assets. |
| UnityPy | 1.25.4 | Scripted inspection of Addressables bundles and SerializedFiles. |
| Mono.Cecil | BepInEx bundled | Fast method/IL inspection and preloader patching. |

`Cpp2IL` is intentionally not installed because this game currently uses the
Mono backend. Add it only if a future update switches the game to IL2CPP.

## First install or reinstall

From the repository root:

```powershell
.\Tools\setup-tools.ps1
```

Use `-Force` to reinstall all tools and upgrade the pinned packages:

```powershell
.\Tools\setup-tools.ps1 -Force
```

The script downloads into `Tools/_downloads`. The archives are kept so a
reinstall does not require downloading them again. Expected SHA-256 hashes are
recorded in `tool-manifest.txt` and checked before extraction.

## Common locations

- Game code: `..\Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll`
- First-pass code: `..\Cult Of The Lamb_Data\Managed\Assembly-CSharp-firstpass.dll`
- Main Addressables bundle directory:
  `..\Cult Of The Lamb_Data\StreamingAssets\aa\StandaloneWindows64`
- BepInEx Mono.Cecil: `..\BepInEx\core\Mono.Cecil.dll`

## Typical workflows

### Decompile or debug C#

Run `Tools\dnSpy.cmd` or `Tools\ILSpy.cmd`, then load:

```text
..\Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll
```

dnSpyEx can also attach to the running `Cult Of The Lamb.exe` process. Use that
for breakpoints and call-stack inspection; use ILSpy when exporting a clean
decompiled project.

### Inspect an Addressables bundle

Run a Python script through the bundled interpreter:

```powershell
.\Tools\UnityPy.cmd .\Tools\your-analysis-script.py
```

Minimal object listing:

```python
import UnityPy

env = UnityPy.load(r"path\to\bundle")
for obj in env.objects:
    print(obj.path_id, obj.type.name)
```

UnityPy is the fastest path for checking serialized fields, animation events,
component links, and scene object names.

### Export complete assets

Run `Tools\AssetRipper.cmd` and select the game's
`Cult Of The Lamb_Data` directory. Export into a separate temporary directory,
not back into the game installation.

### Inspect IL without a GUI

The BepInEx-bundled Mono.Cecil assembly can be loaded from PowerShell:

```powershell
Add-Type -Path "..\BepInEx\core\Mono.Cecil.dll"
$assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Resolve-Path "..\Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll"))
```

This is useful for finding method callers, parameters, attributes, and exact
IL before writing a Harmony or preloader patch.

## Rules

- Decompile and inspect a private local game installation only.
- Do not commit proprietary game assemblies or extracted game assets.
- Export assets to a temporary directory outside the game folder.
- Do not patch generated or installed assemblies in place; use the existing
  plugin and preloader projects.
- Keep custom UI accessible to keyboard/mouse and controller.
