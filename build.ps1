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

$pluginOutput = Join-Path (Split-Path -Parent $projectDir) "BepInEx\plugins\3BMod"
$patcherOutput = Join-Path (Split-Path -Parent $projectDir) "BepInEx\patchers"
Write-Host "Built $Configuration plugin to $pluginOutput"
Write-Host "Built $Configuration patcher to $patcherOutput"
