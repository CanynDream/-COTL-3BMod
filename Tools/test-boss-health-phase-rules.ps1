[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$PluginAssembly,

    [Parameter(Mandatory = $true)]
    [string]$GameAssembly
)

$ErrorActionPreference = "Stop"
$managedDir = Split-Path -Parent $GameAssembly
$bepInExCore = Join-Path (Split-Path -Parent (Split-Path -Parent $managedDir)) `
    "BepInEx\core"

$resolver = [ResolveEventHandler] {
    param($sender, $eventArgs)
    $name = ([Reflection.AssemblyName]$eventArgs.Name).Name + ".dll"
    foreach ($directory in @($managedDir, $bepInExCore)) {
        $candidate = Join-Path $directory $name
        if (Test-Path -LiteralPath $candidate) {
            return [Reflection.Assembly]::LoadFrom($candidate)
        }
    }

    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolver)

foreach ($dependency in @(
        "Assembly-CSharp.dll",
        "UnityEngine.CoreModule.dll",
        "UnityEngine.UI.dll")) {
    [void][Reflection.Assembly]::LoadFrom(
        (Join-Path $managedDir $dependency))
}

$plugin = [Reflection.Assembly]::LoadFrom(
    (Resolve-Path -LiteralPath $PluginAssembly))
$rulesType = $plugin.GetType(
    "BloodyBattleBalance.UI.BossHealthPhaseRules",
    $true)
$flags = [Reflection.BindingFlags]::Static -bor
    [Reflection.BindingFlags]::NonPublic -bor
    [Reflection.BindingFlags]::Public
$normalize = $rulesType.GetMethod(
    "NormalizeThresholds",
    $flags)
$resolve = $rulesType.GetMethod(
    "ResolveStage",
    $flags)
$resolveColor = $rulesType.GetMethod(
    "ResolveStageColor",
    $flags)
$resolveBands = $rulesType.GetMethod(
    "ResolveStageBands",
    $flags)

$input = [single[]]@(0.33, 0.66, 0.66, 1, 0, -1)
$arguments = New-Object object[] 1
$arguments[0] = $input
$normalized = $normalize.Invoke(
    $null,
    $arguments)
$thresholds =
    New-Object "System.Collections.Generic.List[float]"
foreach ($value in $normalized) {
    $thresholds.Add($value)
}

if (($thresholds -join ",") -ne "0.66,0.33") {
    throw (
        "Threshold normalization failed: " +
        ($thresholds -join ","))
}

foreach ($case in @(
        @(1.0, 0),
        @(0.66, 1),
        @(0.5, 1),
        @(0.33, 2),
        @(0.2, 2))) {
    $arguments = New-Object object[] 2
    $arguments[0] = [single]$case[0]
    $arguments[1] = $thresholds.PSObject.BaseObject
    $actual = $resolve.Invoke(
        $null,
        $arguments)
    if ($actual -ne $case[1]) {
        throw (
            "Stage resolution failed for " +
            "$($case[0]): expected $($case[1]), " +
            "actual $actual")
    }
}

foreach ($case in @(
        @(0, 1.0),
        @(1, 0.78),
        @(2, 0.58),
        @(3, 0.40))) {
    $arguments = New-Object object[] 2
    $arguments[0] = [int]$case[0]
    $arguments[1] = [int]4
    $color = $resolveColor.Invoke(
        $null,
        $arguments)
    if ([Math]::Abs($color.r - [single]$case[1]) -gt
        0.0001 -or
        $color.g -ne 0 -or
        $color.b -ne 0) {
        throw (
            "Stage color failed for $($case[0]): " +
            "$($color.r),$($color.g),$($color.b)")
    }
}

$wolfThresholds =
    New-Object "System.Collections.Generic.List[float]"
foreach ($value in [single[]]@(0.85, 0.4, 0.2)) {
    $wolfThresholds.Add($value)
}
$arguments = New-Object object[] 1
$arguments[0] = $wolfThresholds.PSObject.BaseObject
$bands = $resolveBands.Invoke(
    $null,
    $arguments)
$actualBands = @(
    $bands |
        ForEach-Object {
            $bandType = $_.GetType()
            $lower = $bandType.GetProperty(
                "LowerBound",
                [Reflection.BindingFlags]::Instance -bor
                [Reflection.BindingFlags]::NonPublic -bor
                [Reflection.BindingFlags]::Public).GetValue($_)
            $upper = $bandType.GetProperty(
                "UpperBound",
                [Reflection.BindingFlags]::Instance -bor
                [Reflection.BindingFlags]::NonPublic -bor
                [Reflection.BindingFlags]::Public).GetValue($_)
            $stage = $bandType.GetProperty(
                "Stage",
                [Reflection.BindingFlags]::Instance -bor
                [Reflection.BindingFlags]::NonPublic -bor
                [Reflection.BindingFlags]::Public).GetValue($_)
            "{0:F2}-{1:F2}:{2}" -f
                $lower,
                $upper,
                $stage
        })
$expectedBands = @(
    "0.00-0.20:3",
    "0.20-0.40:2",
    "0.40-0.85:1"
)
if (($actualBands -join "|") -ne
    ($expectedBands -join "|")) {
    throw (
        "Stage bands failed: expected " +
        ($expectedBands -join "|") +
        ", actual " +
        ($actualBands -join "|"))
}

Write-Host (
    "Boss health phase rules passed: " +
    "threshold normalization, 3-zone stage resolution, " +
    "continuous phase bands, and four red levels.")
