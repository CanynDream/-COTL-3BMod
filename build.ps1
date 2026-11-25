[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$pluginProject = Join-Path $projectDir "BloodyBattleBalance\BloodyBattleBalance.csproj"
$patcherProject = Join-Path $projectDir "StartupPatcher\StartupPatcher.csproj"
$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"

$msbuild = $null
if (Test-Path -LiteralPath $vswhere) {
    $msbuild = & $vswhere -latest -products * -find "MSBuild\**\Bin\MSBuild.exe" |
        Select-Object -First 1
}

if (-not $msbuild) {
    $currentMsbuild = Join-Path ${env:ProgramFiles} "Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
    if (Test-Path -LiteralPath $currentMsbuild) {
        $msbuild = $currentMsbuild
    }
}

if (-not $msbuild) {
    $msbuild = Get-ChildItem `
        -Path (Join-Path ${env:ProgramFiles} "Microsoft Visual Studio\*\*\MSBuild\Current\Bin\MSBuild.exe") `
        -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}

if (-not $msbuild) {
    throw "MSBuild was not found. Install Visual Studio or the .NET Framework build tools."
}

foreach ($projectPath in @($patcherProject, $pluginProject)) {
    & $msbuild $projectPath `
        /t:Rebuild `
        /m `
        /nologo `
        "/p:Configuration=$Configuration" `
        "/p:Platform=AnyCPU"

    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE`: $projectPath"
    }
}

$pluginAssembly = Join-Path $projectDir "BloodyBattleBalance\obj\$Configuration\BloodyBattleBalance.dll"
$gameAssembly = Join-Path (Split-Path -Parent $projectDir) "Cult Of The Lamb_Data\Managed\Assembly-CSharp.dll"
$cecilAssembly = Join-Path (Split-Path -Parent $projectDir) "BepInEx\core\Mono.Cecil.dll"
$harmonyTargetCheck = Join-Path $projectDir "Tools\verify-harmony-targets.ps1"
$thrownAxeWallHitCheck = Join-Path $projectDir "Tools\verify-thrown-axe-wall-hit-feedback.ps1"
$dvdNaturalCheck = Join-Path $projectDir "Tools\verify-dvd-natural-integration.ps1"
$bossHudCheck = Join-Path $projectDir "Tools\verify-boss-health-phase-hud.ps1"
$bossRulesTest = Join-Path $projectDir "Tools\test-boss-health-phase-rules.ps1"
$bossLabRouteTest = Join-Path $projectDir "Tools\test-boss-lab-routes.ps1"
$bossNativeRouteTest = Join-Path $projectDir "Tools\test-boss-native-routes.ps1"

& $harmonyTargetCheck `
    -PluginAssembly $pluginAssembly `
    -GameAssembly $gameAssembly `
    -CecilAssembly $cecilAssembly

if ($LASTEXITCODE -ne 0) {
    throw "Harmony target preflight failed: $pluginAssembly"
}

& $thrownAxeWallHitCheck `
    -PluginAssembly $pluginAssembly `
    -GameAssembly $gameAssembly `
    -CecilAssembly $cecilAssembly

if ($LASTEXITCODE -ne 0) {
    throw "Thrown-axe wall-hit feedback check failed: $pluginAssembly"
}

& $dvdNaturalCheck `
    -PluginAssembly $pluginAssembly `
    -CecilAssembly $cecilAssembly

if ($LASTEXITCODE -ne 0) {
    throw "DVD natural-group integration check failed: $pluginAssembly"
}

& $bossHudCheck `
    -PluginAssembly $pluginAssembly `
    -GameAssembly $gameAssembly `
    -CecilAssembly $cecilAssembly

if ($LASTEXITCODE -ne 0) {
    throw "Boss health phase HUD check failed: $pluginAssembly"
}

& powershell.exe `
    -NoProfile `
    -ExecutionPolicy Bypass `
    -File $bossRulesTest `
    -PluginAssembly $pluginAssembly `
    -GameAssembly $gameAssembly

if ($LASTEXITCODE -ne 0) {
    throw "Boss health phase rules test failed: $pluginAssembly"
}

& powershell.exe `
    -NoProfile `
    -ExecutionPolicy Bypass `
    -File $bossLabRouteTest `
    -PluginAssembly $pluginAssembly `
    -GameAssembly $gameAssembly

if ($LASTEXITCODE -ne 0) {
    throw "Boss Lab route test failed: $pluginAssembly"
}

& powershell.exe `
    -NoProfile `
    -ExecutionPolicy Bypass `
    -File $bossNativeRouteTest `
    -PluginAssembly $pluginAssembly `
    -GameAssembly $gameAssembly

if ($LASTEXITCODE -ne 0) {
    throw "Boss native route test failed: $pluginAssembly"
}

$pluginOutput = Join-Path (Split-Path -Parent $projectDir) "BepInEx\plugins\3BMod"
$patcherOutput = Join-Path (Split-Path -Parent $projectDir) "BepInEx\patchers"
Write-Host "Built $Configuration plugin to $pluginOutput"
Write-Host "Built $Configuration patcher to $patcherOutput"
