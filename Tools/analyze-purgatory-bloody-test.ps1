[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
Set-StrictMode -Version 3.0

$modRoot = Split-Path -Parent $PSScriptRoot
$gameRoot = Split-Path -Parent $modRoot
$captureDir = Join-Path $modRoot ".test-captures"
$markerPath = Join-Path $captureDir "purgatory-bloody-test-session.json"
$mainLogPath = Join-Path $gameRoot "BepInEx/LogOutput.log"
$playerLogPath = Join-Path $env:USERPROFILE "AppData/LocalLow/Massive Monster/Cult of the Lamb/Player.log"

if (-not (Test-Path -LiteralPath $markerPath -PathType Leaf)) {
    throw "找不到测试会话标记：$markerPath"
}

$marker = Get-Content -LiteralPath $markerPath -Raw | ConvertFrom-Json
$startedAtLocal = [datetime]::ParseExact(
    $marker.startedAtLocal,
    "yyyy-MM-dd HH:mm:ss.fff",
    [Globalization.CultureInfo]::InvariantCulture)
$sessionId = [string]$marker.sessionId

function Get-BaselineLength {
    param([string]$RelativePath)
    $property = $marker.baseline.PSObject.Properties[$RelativePath]
    if ($null -eq $property -or $null -eq $property.Value) {
        return 0L
    }
    return [long]$property.Value.length
}

function Read-AppendedLog {
    param([string]$Path, [long]$Offset)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return @()
    }
    $length = (Get-Item -LiteralPath $Path).Length
    $from = if ($length -ge $Offset) { $Offset } else { 0L }
    if ($from -ge $length) {
        return @()
    }

    $stream = [System.IO.File]::Open(
        $Path,
        [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read,
        [System.IO.FileShare]::ReadWrite)
    try {
        [void]$stream.Seek($from, [System.IO.SeekOrigin]::Begin)
        $reader = [System.IO.StreamReader]::new(
            $stream,
            [System.Text.Encoding]::UTF8,
            $true)
        try {
            return @($reader.ReadToEnd() -split "\r?\n")
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $stream.Dispose()
    }
}

function Read-SessionCaptureLog {
    param([string]$Path, [string]$RelativePath)

    $timestamped = [System.Collections.Generic.List[string]]::new()
    $reader = [System.IO.File]::OpenText($Path)
    try {
        while ($null -ne ($line = $reader.ReadLine())) {
            $match = [regex]::Match(
                $line,
                "^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3})")
            if (-not $match.Success) {
                continue
            }
            $timestamp = [datetime]::ParseExact(
                $match.Groups[1].Value,
                "yyyy-MM-dd HH:mm:ss.fff",
                [Globalization.CultureInfo]::InvariantCulture)
            if ($timestamp -ge $startedAtLocal) {
                $timestamped.Add($line)
            }
        }
    }
    finally {
        $reader.Dispose()
    }

    if ($timestamped.Count -gt 0) {
        return @($timestamped)
    }
    return @(Read-AppendedLog -Path $Path -Offset (Get-BaselineLength $RelativePath))
}

$sessionLines = [System.Collections.Generic.List[object]]::new()
$captureFiles = Get-ChildItem -LiteralPath $captureDir -Filter "*.log" -File |
    Where-Object Name -NotMatch "^purgatory-bloody-.*\.combined\.log$"

foreach ($file in $captureFiles) {
    $relativePath = ".test-captures/" + $file.Name
    foreach ($line in @(Read-SessionCaptureLog -Path $file.FullName -RelativePath $relativePath)) {
        if (-not [string]::IsNullOrWhiteSpace($line)) {
            $sessionLines.Add([pscustomobject]@{
                Source = $relativePath
                Line = $line
            })
        }
    }
}

foreach ($pair in @(
    @{ Path = $mainLogPath; Relative = "BepInEx/LogOutput.log" },
    @{ Path = $playerLogPath; Relative = "Player.log" })) {
    foreach ($line in @(Read-AppendedLog -Path $pair.Path -Offset (Get-BaselineLength $pair.Relative))) {
        if (-not [string]::IsNullOrWhiteSpace($line)) {
            $sessionLines.Add([pscustomobject]@{
                Source = $pair.Relative
                Line = $line
            })
        }
    }
}

$criticalPattern =
    "(?i)(\[Error\s*:|Exception\s*(:|of type)|Unhandled|Fatal|NullReference|" +
    "failed to initialize|could not initialize|cleanup failed|restore failed)"
$warningPattern =
    "(?i)(\[Warning\s*:|\bfailed\b|\binvalid\b|\bcould not\b|" +
    "\bnot found\b|\bunsupported\b|\btimeout\b|\bmismatch\b|\bmissing\b)"

$issues = [System.Collections.Generic.List[object]]::new()
$summary = @{}
$combined = [System.Collections.Generic.List[string]]::new()

foreach ($entry in $sessionLines) {
    $severity = "Info"
    if ($entry.Line -match $criticalPattern) {
        $severity = "Error"
    }
    elseif ($entry.Line -match $warningPattern) {
        $severity = "Warning"
    }

    $combined.Add("$($entry.Source): $($entry.Line)")
    if (-not $summary.ContainsKey($entry.Source)) {
        $summary[$entry.Source] = [pscustomobject]@{
            Source = $entry.Source
            Lines = 0
            Errors = 0
            Warnings = 0
        }
    }
    $row = $summary[$entry.Source]
    $row.Lines += 1
    if ($severity -eq "Error") {
        $row.Errors += 1
        $issues.Add([pscustomobject]@{ Severity = "Error"; Source = $entry.Source; Line = $entry.Line })
    }
    elseif ($severity -eq "Warning") {
        $row.Warnings += 1
        $issues.Add([pscustomobject]@{ Severity = "Warning"; Source = $entry.Source; Line = $entry.Line })
    }
}

$allText = (@(
    $sessionLines |
        ForEach-Object { $_.Line }) -join "`n")
$playerText = (@(
    $sessionLines |
        Where-Object Source -eq "Player.log" |
        ForEach-Object { $_.Line }) -join "`n")
$pluginLoaded =
    $allText -match "3BMod plugin Awake|Harmony patched \d+ methods|Bloody Battle Balance \(3BMod\)"
$bloodyBattleActive =
    $allText -match "active mode enabled; selected=(102|BloodyBattle)"
$harmonyMatch = [regex]::Match($allText, "Harmony patched (\d+) methods\.")
$harmonyTargets = if ($harmonyMatch.Success) { [int]$harmonyMatch.Groups[1].Value } else { $null }
$enteredPurgatory = $playerText -match "Dungeon Sandbox"

$config = $marker.config
$configProblems = [System.Collections.Generic.List[string]]::new()
if ($config.EnableTestRoom -ne $true) { $configProblems.Add("EnableTestRoom应为true") }
if ($config.EnableRuntimeTraces -ne $true) { $configProblems.Add("EnableRuntimeTraces应为true") }
if ($config.EnableVerboseRuntimeLogs -ne $true) { $configProblems.Add("EnableVerboseRuntimeLogs应为true") }
if ($config.EnablePausedEnemyPrototypes -ne $true) { $configProblems.Add("EnablePausedEnemyPrototypes应为true") }

$errorCount = @($issues | Where-Object Severity -eq "Error").Count
$warningCount = @($issues | Where-Object Severity -eq "Warning").Count

if ($sessionLines.Count -eq 0) {
    $verdict = "未发现本轮新增日志；请确认游戏已重启并完成测试。"
}
elseif (-not $pluginLoaded) {
    $verdict = "未能证明3BMod插件在本次会话加载。"
}
elseif (-not $bloodyBattleActive) {
    $verdict = "插件已加载，但未证明当前存档运行在血战难度102。"
}
elseif ($configProblems.Count -gt 0) {
    $verdict = "血战已激活，但测试配置与要求不一致。"
}
elseif ($errorCount -gt 0) {
    $verdict = "发现运行错误或异常，需要按问题清单定位。"
}
elseif ($warningCount -gt 0) {
    $verdict = "未发现明确异常，但存在需要人工确认的警告。"
}
else {
    $verdict = "日志层面未发现明确错误；仍需结合实机画面、碰撞和手感判断。"
}

$reportPath = Join-Path $captureDir "$sessionId.analysis.md"
$jsonPath = Join-Path $captureDir "$sessionId.analysis.json"
$combinedPath = Join-Path $captureDir "$sessionId.combined.log"

[System.IO.File]::WriteAllLines(
    $combinedPath,
    $combined,
    [System.Text.UTF8Encoding]::new($false))

$rows = @($summary.Values | Sort-Object Source)
$report = [System.Collections.Generic.List[string]]::new()
$report.Add("# 血战难度炼狱一轮测试分析")
$report.Add("")
$report.Add("- 会话：$sessionId")
$report.Add("- 开始：$($marker.startedAtLocal)")
$report.Add("- 结论：$verdict")
$report.Add("- 插件加载：$pluginLoaded")
$report.Add("- 血战难度102激活：$bloodyBattleActive")
$report.Add("- 进入炼狱场景：$enteredPurgatory")
$report.Add("- Harmony目标：$(if ($null -eq $harmonyTargets) { '未记录' } else { $harmonyTargets })")
$report.Add("- 会话日志行：$($sessionLines.Count)")
$report.Add("- 错误：$errorCount")
$report.Add("- 警告：$warningCount")
$report.Add("")
$report.Add("## 日志覆盖")
$report.Add("")
$report.Add("| 来源 | 行数 | 错误 | 警告 |")
$report.Add("|---|---:|---:|---:|")
foreach ($row in $rows) {
    $report.Add("| $($row.Source) | $($row.Lines) | $($row.Errors) | $($row.Warnings) |")
}
$report.Add("")
$report.Add("## 问题与警告")
$report.Add("")
if ($issues.Count -eq 0) {
    $report.Add("- 无。")
}
else {
    foreach ($issue in @($issues | Select-Object -First 120)) {
        $line = $issue.Line.Replace("|", "\|")
        $report.Add("- **$($issue.Severity)** $($issue.Source): $line")
    }
}

[System.IO.File]::WriteAllLines(
    $reportPath,
    $report,
    [System.Text.UTF8Encoding]::new($false))

$json = [ordered]@{
    sessionId = $sessionId
    verdict = $verdict
    pluginLoaded = $pluginLoaded
    bloodyBattleActive = $bloodyBattleActive
    enteredPurgatory = $enteredPurgatory
    harmonyTargets = $harmonyTargets
    sessionLineCount = $sessionLines.Count
    errorCount = $errorCount
    warningCount = $warningCount
    config = $config
    configProblems = @($configProblems)
    files = $rows
}
[System.IO.File]::WriteAllText(
    $jsonPath,
    ($json | ConvertTo-Json -Depth 7),
    [System.Text.UTF8Encoding]::new($false))

Write-Output "Session: $sessionId"
Write-Output "Verdict: $verdict"
Write-Output "Plugin loaded: $pluginLoaded"
Write-Output "Bloody Battle active: $bloodyBattleActive"
Write-Output "Purgatory scene observed: $enteredPurgatory"
Write-Output "Session lines: $($sessionLines.Count), errors: $errorCount, warnings: $warningCount"
Write-Output "Report: $reportPath"
Write-Output "Combined log: $combinedPath"

