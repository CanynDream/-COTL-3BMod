[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
Set-StrictMode -Version 3.0

$modRoot = Split-Path -Parent $PSScriptRoot
$gameRoot = Split-Path -Parent $modRoot
$captureDir = Join-Path $modRoot ".test-captures"
$configPath = Join-Path $gameRoot "BepInEx/config/local.cultofthelamb.bloodybattlebalance.cfg"
$pluginPath = Join-Path $gameRoot "BepInEx/plugins/3BMod/BloodyBattleBalance.dll"
$patcherPath = Join-Path $gameRoot "BepInEx/patchers/3BMod.StartupPatcher.dll"
$mainLogPath = Join-Path $gameRoot "BepInEx/LogOutput.log"
$playerLogPath = Join-Path $env:USERPROFILE "AppData/LocalLow/Massive Monster/Cult of the Lamb/Player.log"
$markerPath = Join-Path $captureDir "purgatory-bloody-test-session.json"

foreach ($requiredPath in @($configPath, $pluginPath, $patcherPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "缺少测试所需文件：$requiredPath"
    }
}

$configText = Get-Content -LiteralPath $configPath -Raw

function Read-BooleanSetting {
    param([string]$Name)

    $match = [regex]::Match(
        $configText,
        "(?m)^\s*$([regex]::Escape($Name))\s*=\s*(True|False)\s*$",
        [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if (-not $match.Success) {
        throw "配置中找不到布尔开关 $Name"
    }
    return [bool]::Parse($match.Groups[1].Value)
}

$config = [ordered]@{
    EnableTestRoom = Read-BooleanSetting "EnableTestRoom"
    EnableRuntimeTraces = Read-BooleanSetting "EnableRuntimeTraces"
    EnableVerboseRuntimeLogs = Read-BooleanSetting "EnableVerboseRuntimeLogs"
    EnablePausedEnemyPrototypes = Read-BooleanSetting "EnablePausedEnemyPrototypes"
}

$expected = [ordered]@{
    EnableTestRoom = $true
    EnableRuntimeTraces = $true
    EnableVerboseRuntimeLogs = $true
    EnablePausedEnemyPrototypes = $true
}

foreach ($name in $expected.Keys) {
    if ($config[$name] -ne $expected[$name]) {
        throw "配置不符合测试要求：$name=$($config[$name])，期望=$($expected[$name])"
    }
}

New-Item -ItemType Directory -Path $captureDir -Force | Out-Null
$startedAt = [DateTimeOffset]::Now
$sessionId = "purgatory-bloody-" + (Get-Date -Format "yyyyMMdd-HHmmss")
$baseline = [ordered]@{}
$logFiles = @()

$logFiles += @(Get-ChildItem -LiteralPath $captureDir -Filter "*.log" -File)
if (Test-Path -LiteralPath $mainLogPath -PathType Leaf) {
    $logFiles += Get-Item -LiteralPath $mainLogPath
}
if (Test-Path -LiteralPath $playerLogPath -PathType Leaf) {
    $logFiles += Get-Item -LiteralPath $playerLogPath
}

foreach ($file in $logFiles) {
    if ([string]::Equals($file.DirectoryName, $captureDir, [StringComparison]::OrdinalIgnoreCase)) {
        $relativePath = ".test-captures/" + $file.Name
    }
    elseif ([string]::Equals($file.FullName, $playerLogPath, [StringComparison]::OrdinalIgnoreCase)) {
        $relativePath = "Player.log"
    }
    else {
        $relativePath = $file.FullName
        if ($relativePath.StartsWith($gameRoot, [StringComparison]::OrdinalIgnoreCase)) {
            $relativePath = $relativePath.Substring($gameRoot.Length).TrimStart('\', '/')
        }
        $relativePath = $relativePath.Replace('\', '/')
    }

    $baseline[$relativePath] = [ordered]@{
        length = [long]$file.Length
        lastWriteUtc = $file.LastWriteTimeUtc.ToString("o")
    }
}

$marker = [ordered]@{
    version = 1
    sessionId = $sessionId
    startedAt = $startedAt.ToString("o")
    startedAtLocal = $startedAt.ToString("yyyy-MM-dd HH:mm:ss.fff")
    config = $config
    installed = [ordered]@{
        pluginPath = $pluginPath
        pluginSha256 = (Get-FileHash -LiteralPath $pluginPath -Algorithm SHA256).Hash
        patcherPath = $patcherPath
        patcherSha256 = (Get-FileHash -LiteralPath $patcherPath -Algorithm SHA256).Hash
    }
    baseline = $baseline
}

[System.IO.File]::WriteAllText(
    $markerPath,
    ($marker | ConvertTo-Json -Depth 8),
    [System.Text.UTF8Encoding]::new($false))

Write-Output "Purgatory Bloody Battle test started: $sessionId"
Write-Output "Marker: $markerPath"
Write-Output "Restart the game, confirm selected difficulty is Bloody Battle 102, then enter Purgatory."

