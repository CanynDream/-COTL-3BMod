[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot
$enemyRoot = Join-Path $modRoot "BloodyBattleBalance/Enemies"
$failures = @()

foreach ($file in Get-ChildItem -LiteralPath $enemyRoot -Filter "*.cs" -File) {
    $text = Get-Content -LiteralPath $file.FullName -Raw
    if ($text -notmatch "NormalizeTargetName") {
        continue
    }

    $usesShared = $text -match "EnemyTargetName\.Normalize"
    $handlesBatch = $text -match "LastIndexOf\(\s*`" \(`""
    if (-not $usesShared -and -not $handlesBatch) {
        $failures += $file.Name
    }
}

if ($failures.Count -gt 0) {
    Write-Output "Enemy name normalizers missing batch suffix support:"
    $failures | Sort-Object | ForEach-Object { Write-Output "- $_" }
    exit 1
}

Write-Output "All enemy name normalizers support Clone and batch suffixes."
