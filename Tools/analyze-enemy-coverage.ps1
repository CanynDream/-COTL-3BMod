[CmdletBinding()]
param(
    [string]$LogPath,
    [string]$WorkbookPath
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem

$toolsDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($LogPath)) {
    $LogPath = Join-Path $toolsDirectory "..\..\BepInEx\LogOutput.log"
}
if ([string]::IsNullOrWhiteSpace($WorkbookPath)) {
    $WorkbookPath = Get-ChildItem `
        -LiteralPath (Join-Path $toolsDirectory "..") `
        -Filter "3B30_*.xlsx" |
        Select-Object -First 1 -ExpandProperty FullName
}

function Normalize-EnemyName {
    param([string]$Name)

    if ([string]::IsNullOrWhiteSpace($Name)) {
        return ""
    }

    $value = $Name.Trim()
    $value = $value -replace '^#\d+\s+', ''
    $value = $value -replace '^\[[^\]]+\]\s+', ''
    $value = $value -replace '\s*\(Clone\)$', ''
    $value = $value -replace '\s+\(\d+/\d+\)$', ''
    $value = $value -replace '\s+\(\d+\)$', ''
    $value = $value -replace '\s+-\s+Spawned$', ''
    $value = $value -replace '\.$', ''
    return $value.Trim()
}

function Read-ZipXml {
    param(
        [System.IO.Compression.ZipArchive]$Archive,
        [string]$EntryName
    )

    $entry = $Archive.GetEntry($EntryName)
    if ($null -eq $entry) {
        throw "Workbook entry not found: $EntryName"
    }

    $reader = [System.IO.StreamReader]::new($entry.Open())
    try {
        [xml]$document = $reader.ReadToEnd()
        return $document
    }
    finally {
        $reader.Dispose()
    }
}

function Get-CellValue {
    param(
        [object]$Row,
        [string]$Column,
        [string[]]$SharedStrings
    )

    $cell = @($Row.c) |
        Where-Object {
            ($_.r -replace '\d+$', '') -eq $Column
        } |
        Select-Object -First 1
    if ($null -eq $cell) {
        return ""
    }

    if ($cell.t -eq "s") {
        return $SharedStrings[[int]$cell.v]
    }
    if ($cell.t -eq "inlineStr") {
        return $cell.is.InnerText
    }
    return [string]$cell.v
}

$resolvedLogPath = (Resolve-Path -LiteralPath $LogPath).Path
$resolvedWorkbookPath = (Resolve-Path -LiteralPath $WorkbookPath).Path
$implementedPrefix = -join @(
    [char]0x3010,
    [char]0x5DF2,
    [char]0x5B9E,
    [char]0x73B0)
$keepPrefix = -join @(
    [char]0x3010,
    [char]0x4FDD,
    [char]0x6301)

$archive = [System.IO.Compression.ZipFile]::OpenRead(
    $resolvedWorkbookPath)
try {
    [xml]$shared = Read-ZipXml $archive "xl/sharedStrings.xml"
    [xml]$sheet = Read-ZipXml $archive "xl/worksheets/sheet1.xml"
    $sharedStrings = @(
        $shared.sst.si |
            ForEach-Object { $_.InnerText }
    )

    $catalog = @{}
    foreach ($row in @($sheet.worksheet.sheetData.row)) {
        $rowIndex = [int]$row.r
        if ($rowIndex -lt 7 -or $rowIndex -gt 117) {
            continue
        }

        $prefab = Get-CellValue $row "U" $sharedStrings
        $key = Normalize-EnemyName $prefab
        if ([string]::IsNullOrWhiteSpace($key)) {
            continue
        }

        $single = [string](Get-CellValue $row "D" $sharedStrings)
        $general = [string](Get-CellValue $row "E" $sharedStrings)
        $implemented =
            $single.StartsWith(
                $implementedPrefix,
                [System.StringComparison]::Ordinal) -or
            $general.StartsWith(
                $implementedPrefix,
                [System.StringComparison]::Ordinal) -or
            $single.StartsWith(
                $keepPrefix,
                [System.StringComparison]::Ordinal) -or
            $general.StartsWith(
                $keepPrefix,
                [System.StringComparison]::Ordinal)

        $catalog[$key] = [pscustomobject]@{
            Sequence = Get-CellValue $row "A" $sharedStrings
            Name = Get-CellValue $row "G" $sharedStrings
            Prefab = $prefab
            Single = $single
            General = $general
            Implemented = $implemented
        }
    }
}
finally {
    $archive.Dispose()
}

"Normal-enemy workbook coverage"
$catalog.Values |
    Group-Object {
        if ($_.Implemented) {
            "IMPLEMENTED_OR_KEEP"
        }
        else {
            "NO_IMPLEMENTED_PLAN"
        }
    } |
    Sort-Object Name |
    Select-Object Name, Count |
    Format-Table -AutoSize

"Workbook normal enemies without final implemented/keep status"
$catalog.Values |
    Where-Object { -not $_.Implemented } |
    Sort-Object { [int]$_.Sequence } |
    Select-Object Sequence, Name, Prefab |
    Format-Table -AutoSize

$patterns = @(
    'target=(Enemy[^,\r\n]+)',
    'enemy=(Enemy[^,\r\n]+)',
    'attacker=(Enemy[^,\r\n]+)',
    'swordsman=(Enemy[^,\r\n]+)',
    'turret=(Enemy[^,\r\n]+)',
    'name=(Enemy[^,\r\n]+)'
)

$runtimeEnemies = @{}
$lineNumber = 0
foreach ($line in Get-Content -LiteralPath $resolvedLogPath) {
    $lineNumber++
    if ($line -match 'armed:|initialized|module initialized') {
        continue
    }

    foreach ($pattern in $patterns) {
        foreach ($match in [regex]::Matches($line, $pattern)) {
            $raw = $match.Groups[1].Value.Trim()
            $normalized = Normalize-EnemyName $raw
            if ([string]::IsNullOrWhiteSpace($normalized)) {
                continue
            }

            if (-not $runtimeEnemies.ContainsKey($normalized)) {
                $runtimeEnemies[$normalized] =
                    [pscustomobject]@{
                        Enemy = $normalized
                        Raw = $raw
                        Count = 0
                        FirstLine = $lineNumber
                        LastLine = $lineNumber
                    }
            }
            $runtimeEnemies[$normalized].Count++
            $runtimeEnemies[$normalized].LastLine = $lineNumber
        }
    }
}

$normal = @()
$miniBosses = @()
foreach ($encounter in $runtimeEnemies.Values) {
    if ($encounter.Enemy -match 'Miniboss') {
        $miniBosses += $encounter
        continue
    }

    $catalogRow = $catalog[$encounter.Enemy]
    $status = "NO_WORKBOOK_MATCH"
    if ($null -ne $catalogRow) {
        $status = if ($catalogRow.Implemented) {
            "IMPLEMENTED"
        }
        else {
            "NO_IMPLEMENTED_PLAN"
        }
    }

    $normal += [pscustomobject]@{
        Enemy = $encounter.Enemy
        Raw = $encounter.Raw
        Count = $encounter.Count
        Sequence = if ($null -ne $catalogRow) {
            $catalogRow.Sequence
        }
        else {
            ""
        }
        Name = if ($null -ne $catalogRow) {
            $catalogRow.Name
        }
        else {
            ""
        }
        Status = $status
    }
}

$normal |
    Sort-Object Status, Sequence, Enemy |
    Format-Table -AutoSize

"Coverage summary"
$normal |
    Group-Object Status |
    Sort-Object Name |
    Select-Object Name, Count |
    Format-Table -AutoSize

$withoutPlan = @(
    $normal |
        Where-Object Status -eq "NO_IMPLEMENTED_PLAN"
)
if ($withoutPlan.Count -gt 0) {
    "Normal enemies without an implemented plan"
    $withoutPlan |
        Sort-Object Sequence |
        Select-Object Sequence, Enemy, Raw, Count |
        Format-Table -AutoSize
}

$unmatched = @(
    $normal |
        Where-Object Status -eq "NO_WORKBOOK_MATCH"
)
if ($unmatched.Count -gt 0) {
    "Runtime names that do not map to one unique normal-enemy row"
    $unmatched |
        Sort-Object Enemy |
        Select-Object Enemy, Raw, Count |
        Format-Table -AutoSize
}

if ($miniBosses.Count -gt 0) {
    "MiniBosses encountered (separate from the 111 normal-enemy matrix)"
    $miniBosses |
        Sort-Object Enemy |
        Select-Object Enemy, Raw, Count |
        Format-Table -AutoSize
}

$failed =
    @($normal | Where-Object {
        $_.Status -ne "IMPLEMENTED"
    }).Count -gt 0
if ($failed) {
    exit 2
}
