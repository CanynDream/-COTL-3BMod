[CmdletBinding()]
param(
    [ValidateRange(8, 49)]
    [int]$FirstBoss = 8,
    [ValidateRange(8, 49)]
    [int]$LastBoss = 49,
    [ValidateRange(60, 900)]
    [int]$StartupTimeoutSeconds = 120,
    [ValidateRange(2, 30)]
    [int]$CommandTimeoutSeconds = 8,
    [ValidateRange(60, 1800)]
    [int]$CompletionTimeoutSeconds = 600,
    [switch]$KeepGameRunning
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version 3.0

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class BossRefreshWin32
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(
        EnumWindowsProc callback,
        IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(
        IntPtr hWnd,
        out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(
        IntPtr hWnd,
        StringBuilder text,
        int count);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern bool AllowSetForegroundWindow(int processId);

    [DllImport("user32.dll")]
    public static extern bool AttachThreadInput(
        uint idAttach,
        uint idAttachTo,
        bool attach);

    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    public static extern void SwitchToThisWindow(
        IntPtr hWnd,
        bool altTab);

    [DllImport("user32.dll")]
    public static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr SetActiveWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(
        IntPtr hWnd,
        out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(
        IntPtr hWnd,
        IntPtr hdc,
        uint flags);

    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    public static extern void mouse_event(
        uint flags,
        uint dx,
        uint dy,
        uint data,
        UIntPtr extraInfo);

    [DllImport("user32.dll")]
    public static extern void keybd_event(
        byte virtualKey,
        byte scanCode,
        uint flags,
        UIntPtr extraInfo);
}
"@

if ($FirstBoss -gt $LastBoss) {
    throw "FirstBoss must not exceed LastBoss."
}

$modRoot = Split-Path -Parent $PSScriptRoot
$gameRoot = Split-Path -Parent $modRoot
$captureDir = Join-Path $modRoot ".test-captures"
$gameExe = Join-Path $gameRoot "Cult Of The Lamb.exe"
$runtimeLog = Join-Path $captureDir "boss2.1-runtime.log"
$bepInExLog = Join-Path $gameRoot "BepInEx\LogOutput.log"
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$prefix = "boss3.9-refresh-$stamp"
$playerLog = Join-Path $captureDir "$prefix.player.log"

New-Item -ItemType Directory -Path $captureDir -Force | Out-Null
$runtimeOffset = if (Test-Path -LiteralPath $runtimeLog) {
    (Get-Item -LiteralPath $runtimeLog).Length
}
else {
    0L
}
$bepInExOffset = if (Test-Path -LiteralPath $bepInExLog) {
    (Get-Item -LiteralPath $bepInExLog).Length
}
else {
    0L
}

function Get-GameWindow {
    $processes = @(
        Get-Process |
            Where-Object { $_.ProcessName -eq "Cult Of The Lamb" }
    )
    if ($processes.Count -eq 0) {
        return $null
    }

    $processIds = @($processes | ForEach-Object { [uint32]$_.Id })
    $windows = New-Object System.Collections.Generic.List[object]
    [BossRefreshWin32]::EnumWindows(
        {
            param([IntPtr]$handle, [IntPtr]$parameter)

            [uint32]$owner = 0
            [BossRefreshWin32]::GetWindowThreadProcessId(
                $handle,
                [ref]$owner) | Out-Null
            if ($owner -notin $processIds -or
                ![BossRefreshWin32]::IsWindowVisible($handle)) {
                return $true
            }

            $title = New-Object System.Text.StringBuilder 512
            [BossRefreshWin32]::GetWindowText(
                $handle,
                $title,
                512) | Out-Null
            $rect = New-Object BossRefreshWin32+RECT
            if (![BossRefreshWin32]::GetWindowRect(
                    $handle,
                    [ref]$rect)) {
                return $true
            }
            $width = $rect.Right - $rect.Left
            $height = $rect.Bottom - $rect.Top
            if ($width -le 0 -or $height -le 0) {
                return $true
            }

            $windows.Add(
                [pscustomobject]@{
                    Handle = $handle
                    ProcessId = $owner
                    Title = $title.ToString()
                    Area = $width * $height
                })
            return $true
        },
        [IntPtr]::Zero) | Out-Null

    return $windows |
        Sort-Object Area -Descending |
        Select-Object -First 1
}

function Read-RuntimeLogSinceStart {
    if (!(Test-Path -LiteralPath $runtimeLog)) {
        return ""
    }

    $stream = [System.IO.File]::Open(
        $runtimeLog,
        [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read,
        [System.IO.FileShare]::ReadWrite)
    try {
        if ($runtimeOffset -gt $stream.Length) {
            $script:runtimeOffset = 0L
        }
        if ($script:runtimeOffset -le $stream.Length) {
            $stream.Seek(
                $script:runtimeOffset,
                [System.IO.SeekOrigin]::Begin) | Out-Null
        }
        $reader = [System.IO.StreamReader]::new(
            $stream,
            [System.Text.Encoding]::UTF8,
            $true,
            4096,
            $true)
        return $reader.ReadToEnd()
    }
    finally {
        $stream.Dispose()
    }
}

function Read-BepInExLogSinceStart {
    if (!(Test-Path -LiteralPath $bepInExLog)) {
        return ""
    }

    $stream = [System.IO.File]::Open(
        $bepInExLog,
        [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read,
        [System.IO.FileShare]::ReadWrite)
    try {
        if ($bepInExOffset -gt $stream.Length) {
            $script:bepInExOffset = 0L
        }
        if ($script:bepInExOffset -le $stream.Length) {
            $stream.Seek(
                $script:bepInExOffset,
                [System.IO.SeekOrigin]::Begin) | Out-Null
        }
        $reader = [System.IO.StreamReader]::new(
            $stream,
            [System.Text.Encoding]::UTF8,
            $true,
            4096,
            $true)
        return $reader.ReadToEnd()
    }
    finally {
        $stream.Dispose()
    }
}

function Wait-ForRuntimeText {
    param(
        [string]$Pattern,
        [int]$TimeoutSeconds
    )

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    do {
        $runtime = Read-RuntimeLogSinceStart
        if ($runtime -match $Pattern) {
            return $runtime
        }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)

    throw "Timed out waiting for runtime pattern: $Pattern"
}

function Set-GameFocus {
    param([IntPtr]$Handle)

    [BossRefreshWin32]::AllowSetForegroundWindow(-1) | Out-Null
    [BossRefreshWin32]::ShowWindow($Handle, 9) | Out-Null
    [BossRefreshWin32]::BringWindowToTop($Handle) | Out-Null
    [BossRefreshWin32]::SwitchToThisWindow($Handle, $true)
    $foreground = [BossRefreshWin32]::GetForegroundWindow()
    [uint32]$foregroundProcess = 0
    [uint32]$targetProcess = 0
    [BossRefreshWin32]::GetWindowThreadProcessId(
        $foreground,
        [ref]$foregroundProcess) | Out-Null
    [BossRefreshWin32]::GetWindowThreadProcessId(
        $Handle,
        [ref]$targetProcess) | Out-Null
    $currentThread = [BossRefreshWin32]::GetCurrentThreadId()
    $targetThread = [BossRefreshWin32]::GetWindowThreadProcessId(
        $Handle,
        [ref]$targetProcess)
    $foregroundThread = [BossRefreshWin32]::GetWindowThreadProcessId(
        $foreground,
        [ref]$foregroundProcess)
    if ($currentThread -ne $targetThread) {
        [BossRefreshWin32]::AttachThreadInput(
            $currentThread,
            $targetThread,
            $true) | Out-Null
    }
    if ($foregroundThread -ne $targetThread) {
        [BossRefreshWin32]::AttachThreadInput(
            $foregroundThread,
            $targetThread,
            $true) | Out-Null
    }
    [BossRefreshWin32]::SetActiveWindow($Handle) | Out-Null
    [BossRefreshWin32]::SetForegroundWindow($Handle) | Out-Null
    if ($foregroundThread -ne $targetThread) {
        [BossRefreshWin32]::AttachThreadInput(
            $foregroundThread,
            $targetThread,
            $false) | Out-Null
    }
    if ($currentThread -ne $targetThread) {
        [BossRefreshWin32]::AttachThreadInput(
            $currentThread,
            $targetThread,
            $false) | Out-Null
    }
    $rect = New-Object BossRefreshWin32+RECT
    [BossRefreshWin32]::GetWindowRect($Handle, [ref]$rect) | Out-Null
    [BossRefreshWin32]::SetCursorPos(
        [int](($rect.Left + $rect.Right) / 2),
        [int](($rect.Top + $rect.Bottom) / 2)) | Out-Null
    [BossRefreshWin32]::mouse_event(
        0x0002, 0, 0, 0, [UIntPtr]::Zero)
    [BossRefreshWin32]::mouse_event(
        0x0004, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 350
}

function Send-GameKey {
    param(
        [byte]$VirtualKey,
        [int]$HoldMilliseconds = 55
    )

    [BossRefreshWin32]::keybd_event(
        $VirtualKey, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds $HoldMilliseconds
    [BossRefreshWin32]::keybd_event(
        $VirtualKey, 0, 2, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 250
}

function Send-Command {
    param([string]$Command)

    [System.Windows.Forms.SendKeys]::SendWait($Command)
    Start-Sleep -Milliseconds 180
    [System.Windows.Forms.SendKeys]::SendWait("{ENTER}")
    Start-Sleep -Milliseconds 250
}

function Save-WindowCapture {
    param(
        [IntPtr]$Handle,
        [string]$Suffix
    )

    $rect = New-Object BossRefreshWin32+RECT
    if (![BossRefreshWin32]::GetWindowRect($Handle, [ref]$rect)) {
        throw "Cannot read the game window bounds."
    }
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) {
        throw "Invalid game window bounds: ${width}x${height}."
    }

    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    try {
        $captured = [BossRefreshWin32]::PrintWindow($Handle, $hdc, 2)
        $graphics.ReleaseHdc($hdc)
        $hdc = [IntPtr]::Zero
        if (!$captured) {
            $graphics.CopyFromScreen(
                $rect.Left,
                $rect.Top,
                0,
                0,
                [System.Drawing.Size]::new($width, $height))
        }
        $path = Join-Path $captureDir "$prefix-$Suffix.png"
        $bitmap.Save(
            $path,
            [System.Drawing.Imaging.ImageFormat]::Png)
        return $path
    }
    finally {
        if ($hdc -ne [IntPtr]::Zero) {
            $graphics.ReleaseHdc($hdc)
        }
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

$existing = @(
    Get-Process |
        Where-Object { $_.ProcessName -eq "Cult Of The Lamb" }
)
if ($existing.Count -gt 0) {
    throw (
        "Cult Of The Lamb is already running. Close it before the " +
        "refresh sweep so the captured log and input have one owner.")
}

$markerPath = Join-Path $captureDir "boss3.8-auto-sweep.txt"
[System.IO.File]::WriteAllText(
    $markerPath,
    "$FirstBoss`n$LastBoss`n",
    [System.Text.UTF8Encoding]::new($false))

$gameProcess = $null
$gameProcess = Start-Process `
    -FilePath $gameExe `
    -WorkingDirectory $gameRoot `
    -ArgumentList @("-logFile", "`"$playerLog`"") `
    -PassThru

try {
    $window = $null
    $windowDeadline =
        [DateTime]::UtcNow.AddSeconds($StartupTimeoutSeconds)
    while ($null -eq $window -and
           [DateTime]::UtcNow -lt $windowDeadline) {
        Start-Sleep -Milliseconds 500
        $window = Get-GameWindow
    }
    if ($null -eq $window) {
        throw "The game window did not appear."
    }

    $handle = $window.Handle
    $gameProcess = Get-Process -Id $window.ProcessId
    $entryDeadline =
        [DateTime]::UtcNow.AddSeconds($StartupTimeoutSeconds)
    $runtime = ""
    $pluginLog = ""
    $firstCommand =
        "boss {0:D2}" -f $FirstBoss
    while ([DateTime]::UtcNow -lt $entryDeadline) {
        $runtime = Read-RuntimeLogSinceStart
        $pluginLog = Read-BepInExLogSinceStart
        if ($pluginLog -match (
                "automated command dispatch: " +
                [regex]::Escape($firstCommand) + "\.") -or
            $runtime -match (
                "load requested: index={0:D2}" -f $FirstBoss)) {
            break
        }

        $focusedWindow = Get-GameWindow
        if ($null -ne $focusedWindow) {
            $handle = $focusedWindow.Handle
            $gameProcess = Get-Process -Id $focusedWindow.ProcessId
        }
        Set-GameFocus $handle
        Send-GameKey 0x20
        Start-Sleep -Milliseconds 500
        Send-GameKey 0x0D
        Start-Sleep -Seconds 4
    }
    if ($pluginLog -notmatch (
            "automated command dispatch: " +
            [regex]::Escape($firstCommand) + "\.") -and
        $runtime -notmatch (
            "load requested: index={0:D2}" -f $FirstBoss)) {
        throw "Timed out dispatching the first Boss command."
    }
    $activeWindow = Get-GameWindow
    if ($null -ne $activeWindow) {
        $handle = $activeWindow.Handle
        $gameProcess = Get-Process -Id $activeWindow.ProcessId
    }
    $beforePath = Save-WindowCapture $handle "before"
    if ($FirstBoss -eq $LastBoss) {
        $singlePattern = (
            "route routine complete: index={0:D2}\.|" +
            "route routine failed: index={0:D2}|" +
            "native route pending: index={0:D2}") -f
            $FirstBoss,
            $FirstBoss,
            $FirstBoss
        $runtime = Wait-ForRuntimeText `
            -Pattern $singlePattern `
            -TimeoutSeconds $CompletionTimeoutSeconds
    }
    else {
        $runtime = Wait-ForRuntimeText `
            -Pattern "\[BOSS3\.9\] automated refresh sweep complete" `
            -TimeoutSeconds $CompletionTimeoutSeconds
    }

    $results = New-Object System.Collections.Generic.List[object]
    for ($boss = $FirstBoss;
         $boss -le $LastBoss;
         $boss++) {
        $command = "boss {0:D2}" -f $boss
        $submitted = $runtime -match (
            "spawn command submitted: command=" +
            [regex]::Escape($command) + "\.") -or
            $runtime -match (
                "load requested: index={0:D2}" -f $boss)
        $accepted = $runtime -match (
            "boss command accepted: index={0:D2}" -f $boss) -or
            $runtime -match (
                "native route resolved: index={0:D2}" -f $boss)
        $pending = $runtime -match (
            "native route pending: index={0:D2}" -f $boss)
        $refreshed = $runtime -match (
            "(native boss|native mini-boss|native special-room|" +
            "native leader-room) " +
            "resolved: index={0:D2}" -f $boss)

        $results.Add(
            [pscustomobject]@{
                Boss = $boss
                Input = $command
                Submitted = $submitted
                Accepted = $accepted
                Refreshed = $refreshed
                Outcome = if ($refreshed) {
                    "refreshed"
                } elseif ($accepted -and $pending) {
                    "pending/no refresh"
                } elseif (!$submitted) {
                    "not submitted"
                } else {
                    "failed"
                }
                Evidence = if ($refreshed) {
                    "native boss resolved"
                } elseif ($accepted -and $pending) {
                    "native route pending"
                } else {
                    "missing command/pending log"
                }
            })
    }

    $failedResults = @(
        $results |
            Where-Object {
                $_.Outcome -notin @(
                    "pending/no refresh",
                    "refreshed")
            })
    if ($failedResults.Count -gt 0) {
        throw (
            "Refresh sweep produced incomplete results: " +
            (($failedResults | ForEach-Object {
                "$($_.Input)=$($_.Outcome)"
            }) -join ", "))
    }

    $afterPath = Save-WindowCapture $handle "after"
    $runtimePath = Join-Path $captureDir "$prefix.runtime.log"
    [System.IO.File]::WriteAllText(
        $runtimePath,
        $runtime,
        [System.Text.UTF8Encoding]::new($false))

    $bepInExPath = $null
    if (Test-Path -LiteralPath $bepInExLog) {
        $bepInExPath = Join-Path $captureDir "$prefix.bepinex.log"
        Copy-Item -LiteralPath $bepInExLog -Destination $bepInExPath
    }

    $summaryPath = Join-Path $captureDir "$prefix.summary.csv"
    $results |
        Export-Csv `
            -LiteralPath $summaryPath `
            -NoTypeInformation `
            -Encoding UTF8

    [pscustomobject]@{
        Prefix = $prefix
        TestedPending = @(
            $results |
                Where-Object { $_.Outcome -eq "pending/no refresh" }
        ).Count
        Rejected = @(
            $results |
                Where-Object { $_.Outcome -eq "rejected" }
        ).Count
        Refreshed = @(
            $results |
                Where-Object { $_.Outcome -eq "refreshed" }
        ).Count
        RuntimeLog = $runtimePath
        BepInExLog = $bepInExPath
        SummaryCsv = $summaryPath
        BeforeCapture = $beforePath
        AfterCapture = $afterPath
    } | Format-List
}
finally {
    if (Test-Path -LiteralPath $markerPath) {
        Remove-Item -LiteralPath $markerPath -Force
    }
    if (!$KeepGameRunning -and
        $null -ne $gameProcess -and
        !$gameProcess.HasExited) {
        Stop-Process -Id $gameProcess.Id -Force
    }
}
