[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$LogPath,
    [Parameter(Mandatory = $true)]
    [string]$OutputPath,
    [ValidateRange(1, 49)]
    [int]$FirstBoss = 8,
    [ValidateRange(1, 49)]
    [int]$LastBoss = 49
)

$ErrorActionPreference = "Stop"
$text = [System.IO.File]::ReadAllText(
    (Resolve-Path -LiteralPath $LogPath),
    [System.Text.Encoding]::UTF8)

$results = New-Object System.Collections.Generic.List[object]
for ($boss = $FirstBoss; $boss -le $LastBoss; $boss++) {
    $dispatch = $text.Contains(
        "[BOSS3.8] automated command dispatch: boss $($boss.ToString('D2')).")
    $submitted = $text.Contains(
        "spawn command submitted: command=boss $($boss.ToString('D2')).")
    $accepted = $text.Contains(
        "boss command accepted: index=$($boss.ToString('D2')),")
    $pending = $text.Contains(
        "native route pending: index=$($boss.ToString('D2')),")
    $resolved = $text.Contains(
        "native boss resolved: index=$($boss.ToString('D2')),")
    $resolved = $resolved -or $text.Contains(
        "native mini-boss resolved: index=$($boss.ToString('D2')),")
    $resolved = $resolved -or $text.Contains(
        "native special-room resolved: index=$($boss.ToString('D2')),")
    $resolved = $resolved -or $text.Contains(
        "native leader-room resolved: index=$($boss.ToString('D2')),")

    $outcome = if ($resolved) {
        "refreshed"
    }
    elseif ($dispatch -and
            $submitted -and
            $accepted -and
            $pending) {
        "pending/no refresh"
    }
    else {
        "incomplete"
    }

    $results.Add(
        [pscustomobject]@{
            Boss = $boss
            Command = "boss $($boss.ToString('D2'))"
            Dispatched = $dispatch
            Submitted = $submitted
            Accepted = $accepted
            Refreshed = $resolved
            NativeRoutePending = $pending
            Outcome = $outcome
        })
}

foreach ($invalid in @("boss 50", "boss 51")) {
    $submitted = $text.Contains(
        "spawn command submitted: command=$invalid.")
    $rejected = $text.Contains(
        "boss command rejected: invalid text=$invalid.")
    if ($submitted -or $rejected) {
        $results.Add(
            [pscustomobject]@{
                Boss = [int]$invalid.Substring(5)
                Command = $invalid
                Dispatched = $false
                Submitted = $submitted
                Accepted = $false
                Refreshed = $false
                NativeRoutePending = $false
                Outcome = if ($rejected) {
                    "rejected"
                }
                else {
                    "missing rejection"
                }
            })
    }
}

$results |
    Export-Csv `
        -LiteralPath $OutputPath `
        -NoTypeInformation `
        -Encoding UTF8

$tested = @($results | Where-Object { $_.Boss -ge 8 -and $_.Boss -le 49 })
$incomplete = @($tested | Where-Object { $_.Outcome -eq "incomplete" })
$refreshed = @($tested | Where-Object { $_.Outcome -eq "refreshed" })
$pendingCount = @(
    $tested | Where-Object { $_.Outcome -eq "pending/no refresh" }
).Count
$invalidFailures = @(
    $results |
        Where-Object {
            $_.Boss -in @(50, 51) -and
            $_.Outcome -ne "rejected"
        })

[pscustomobject]@{
    CommandsTested = $tested.Count
    PendingNoRefresh = $pendingCount
    Refreshed = $refreshed.Count
    Incomplete = $incomplete.Count
    InvalidRejectFailures = $invalidFailures.Count
    SummaryCsv = (Resolve-Path -LiteralPath $OutputPath).Path
} | Format-List

if ($incomplete.Count -gt 0 -or
    $invalidFailures.Count -gt 0) {
    exit 1
}
