[CmdletBinding()]
param(
    [ValidateRange(1, 49)]
    [int]$BossIndex = 27,
    [string]$CapturePrefix = "boss2.1-agent",
    [ValidateRange(60, 600)]
    [int]$ReadyTimeoutSeconds = 300,
    [switch]$StopGameAfterRun,
    [switch]$AutoInteract
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version 3.0

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class BossAgentWin32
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

$modRoot = Split-Path -Parent $PSScriptRoot
$gameRoot = Split-Path -Parent $modRoot
$captureDir = Join-Path $modRoot ".test-captures"
$gameExe = Join-Path $gameRoot "Cult Of The Lamb.exe"
$runtimeLog = Join-Path $captureDir "boss2.1-runtime.log"
$startedProcess = $null
$runStartedAt = (Get-Date).AddSeconds(-2)
$runtimeStartOffset = if (Test-Path -LiteralPath $runtimeLog)
{
    (Get-Item -LiteralPath $runtimeLog).Length
}
else
{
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
    [BossAgentWin32]::EnumWindows(
        {
            param([IntPtr]$handle, [IntPtr]$parameter)

            [uint32]$owner = 0
            [BossAgentWin32]::GetWindowThreadProcessId(
                $handle,
                [ref]$owner) | Out-Null
            if ($owner -notin $processIds -or
                ![BossAgentWin32]::IsWindowVisible($handle))
            {
                return $true
            }

            $title = New-Object System.Text.StringBuilder 512
            [BossAgentWin32]::GetWindowText(
                $handle,
                $title,
                512) | Out-Null
            if ($title.Length -eq 0)
            {
                return $true
            }

            $windows.Add(
                [pscustomobject]@{
                    Handle = $handle
                    ProcessId = $owner
                    Title = $title.ToString()
                })
            return $true
        },
        [IntPtr]::Zero) | Out-Null

    return $windows |
        Where-Object { $_.Title -like "Cult Of The Lamb*" } |
        Select-Object -First 1
}

function Send-Key {
    param(
        [byte]$VirtualKey,
        [int]$HoldMilliseconds = 40
    )

    [BossAgentWin32]::keybd_event(
        $VirtualKey,
        0,
        0,
        [UIntPtr]::Zero)
    if ($HoldMilliseconds -gt 0)
    {
        Start-Sleep -Milliseconds $HoldMilliseconds
    }
    [BossAgentWin32]::keybd_event(
        $VirtualKey,
        0,
        2,
        [UIntPtr]::Zero)
}

function Set-GameFocus {
    param([IntPtr]$Handle)

    [BossAgentWin32]::SetForegroundWindow($Handle) | Out-Null
    Start-Sleep -Milliseconds 350
}

function Click-WindowPoint {
    param(
        [IntPtr]$Handle,
        [int]$X,
        [int]$Y
    )

    $rect = New-Object BossAgentWin32+RECT
    [BossAgentWin32]::GetWindowRect(
        $Handle,
        [ref]$rect) | Out-Null
    [BossAgentWin32]::SetCursorPos(
        $rect.Left + $X,
        $rect.Top + $Y) | Out-Null
    [BossAgentWin32]::mouse_event(
        0x0002,
        0,
        0,
        0,
        [UIntPtr]::Zero)
    [BossAgentWin32]::mouse_event(
        0x0004,
        0,
        0,
        0,
        [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 250
}

function Save-WindowCapture {
    param(
        [IntPtr]$Handle,
        [string]$Suffix
    )

    if ($Handle -eq [IntPtr]::Zero -or
        ![BossAgentWin32]::IsWindow($Handle))
    {
        throw "Cannot capture an invalid game window."
    }

    $rect = New-Object BossAgentWin32+RECT
    if (![BossAgentWin32]::GetWindowRect(
            $Handle,
            [ref]$rect))
    {
        throw "Cannot read the game window bounds."
    }
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0)
    {
        throw (
            "Game window has invalid capture bounds: " +
            "{0}x{1}." -f $width, $height)
    }
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    try
    {
        $captured = [BossAgentWin32]::PrintWindow(
            $Handle,
            $hdc,
            2)
        $graphics.ReleaseHdc($hdc)
        $hdc = [IntPtr]::Zero
        if (!$captured)
        {
            $graphics.CopyFromScreen(
                $rect.Left,
                $rect.Top,
                0,
                0,
                [System.Drawing.Size]::new($width, $height))
        }
        $path = Join-Path $captureDir "$CapturePrefix-$Suffix.png"
        $bitmap.Save(
            $path,
            [System.Drawing.Imaging.ImageFormat]::Png)
        return $path
    }
    finally
    {
        if ($hdc -ne [IntPtr]::Zero)
        {
            $graphics.ReleaseHdc($hdc)
        }
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

function Read-RuntimeLogSinceStart {
    if (!(Test-Path -LiteralPath $runtimeLog))
    {
        return ""
    }

    $stream = [System.IO.File]::Open(
        $runtimeLog,
        [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read,
        [System.IO.FileShare]::ReadWrite)
    try
    {
        if ($runtimeStartOffset -lt $stream.Length)
        {
            $stream.Seek(
                $runtimeStartOffset,
                [System.IO.SeekOrigin]::Begin) | Out-Null
        }
        $reader = [System.IO.StreamReader]::new(
            $stream,
            [System.Text.Encoding]::UTF8,
            $true,
            4096,
            $true)
        $text = $reader.ReadToEnd()
        $lines = $text -split "`r?`n"
        $current = New-Object System.Collections.Generic.List[string]
        foreach ($line in $lines)
        {
            if ($line.Length -lt 23)
            {
                continue
            }

            $timestamp = [DateTime]::MinValue
            $parsed = [DateTime]::TryParseExact(
                $line.Substring(0, 23),
                "yyyy-MM-dd HH:mm:ss.fff",
                [System.Globalization.CultureInfo]::InvariantCulture,
                [System.Globalization.DateTimeStyles]::None,
                [ref]$timestamp)
            if ($parsed -and $timestamp -ge $runStartedAt)
            {
                $current.Add($line)
            }
        }

        return ($current -join [Environment]::NewLine)
    }
    finally
    {
        $stream.Dispose()
    }
}

New-Item -ItemType Directory -Path $captureDir -Force | Out-Null

$gameWindow = Get-GameWindow
if ($null -eq $gameWindow)
{
    $env:BBB_AUTO_TEST_BOSS = $BossIndex.ToString()
    $startedProcess = Start-Process `
        -FilePath $gameExe `
        -WorkingDirectory $gameRoot `
        -PassThru

    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    while ($null -eq $gameWindow -and
           [DateTime]::UtcNow -lt $deadline)
    {
        Start-Sleep -Milliseconds 500
        $gameWindow = Get-GameWindow
    }
}

if ($null -eq $gameWindow)
{
    throw "The game window did not appear."
}

$handle = $gameWindow.Handle
$gameProcessId = [uint32]$gameWindow.ProcessId
Set-GameFocus $handle

$routeMarker = "load requested: index={0:D2}," -f $BossIndex
$routeEndedPattern = (
    "route routine complete: index={0:D2}\.|" +
    "route routine failed: index={0:D2}|" +
    "auto-interaction missing: index={0:D2}|" +
    "native boss missing: index={0:D2}|" +
    "did not enter the boss room|" +
    "did not finish generating|" +
    "Timed out loading scene") -f $BossIndex
$readyDeadline =
    [DateTime]::UtcNow.AddSeconds($ReadyTimeoutSeconds)
$lastKeySend = [DateTime]::MinValue
$routeStarted = $false
while ([DateTime]::UtcNow -lt $readyDeadline)
{
    $gameProcess = Get-Process -Id $gameProcessId -ErrorAction SilentlyContinue
    if ($null -eq $gameProcess -or $gameProcess.HasExited)
    {
        $exitCode = "unavailable"
        if ($null -ne $startedProcess)
        {
            try
            {
                $startedProcess.Refresh()
                if ($startedProcess.HasExited)
                {
                    $exitCode = $startedProcess.ExitCode.ToString()
                }
            }
            catch
            {
                $exitCode = "unavailable"
            }
        }

        throw (
            "Game process {0} exited before native route {1:D2} " +
            "started (exitCode={2})." -f
                $gameProcessId, $BossIndex, $exitCode)
    }

    $runtime = Read-RuntimeLogSinceStart
    $routeStarted =
        $runtime.Contains($routeMarker)
    if ($routeStarted -and
        $runtime -match $routeEndedPattern)
    {
        break
    }

    if (!$routeStarted -and
        ([DateTime]::UtcNow - $lastKeySend).TotalSeconds -ge 8)
    {
        Set-GameFocus $handle
        Send-Key 0x20
        $lastKeySend = [DateTime]::UtcNow
    }

    Start-Sleep -Milliseconds 500
}

$runtime = Read-RuntimeLogSinceStart
if (!$routeStarted)
{
    $path = Save-WindowCapture $handle (
        "boss-{0:D2}-route-not-started-{1}" -f
            $BossIndex,
            [DateTime]::Now.ToString("HHmmss"))
    Write-Output "Route did not start before timeout. Capture: $path"
}
else
{
    $combatPattern = (
        "route=boss {0:D2} .*state=(Idle|Moving|HitThrown|HitRecover)" +
        ".*healths=[1-9]") -f $BossIndex
    $combatDeadline =
        [DateTime]::UtcNow.AddSeconds(120)
    $combatReady = $false
    $lastInteractSend = [DateTime]::MinValue
    while ([DateTime]::UtcNow -lt $combatDeadline)
    {
        $gameProcess = Get-Process `
            -Id $gameProcessId `
            -ErrorAction SilentlyContinue
        if ($null -eq $gameProcess -or $gameProcess.HasExited)
        {
            throw (
                "Game process {0} exited before native route {1:D2} " +
                "reached combat." -f $gameProcessId, $BossIndex)
        }

        $runtime = Read-RuntimeLogSinceStart
        if ($runtime -match $combatPattern)
        {
            $combatReady = $true
            break
        }

        if ($AutoInteract -and
            ([DateTime]::UtcNow - $lastInteractSend).TotalSeconds -ge 1)
        {
            Send-Key 0x45 -HoldMilliseconds 850
            $lastInteractSend = [DateTime]::UtcNow
        }

        Start-Sleep -Milliseconds 500
    }

    if (!$combatReady)
    {
        Write-Output (
            "Boss {0:D2} did not reach an engaged player state." -f
                $BossIndex)
    }

    Start-Sleep -Seconds 3
    foreach ($delay in @(0, 10, 15))
    {
        if ($delay -gt 0)
        {
            Start-Sleep -Seconds $delay
        }
        $path = Save-WindowCapture `
            $handle `
            ("boss-{0:D2}-{1}s" -f $BossIndex, (
                [DateTime]::Now.ToString("HHmmss")))
        Write-Output "Capture: $path"
    }
}

if (Test-Path -LiteralPath $runtimeLog)
{
    $runtime = Read-RuntimeLogSinceStart
    $runtime -split "`r?`n" |
        Where-Object { $_ -match "index=$('{0:D2}' -f $BossIndex)" } |
        Select-Object -Last 80
}

if ($StopGameAfterRun -and
    $null -ne $startedProcess -and
    !$startedProcess.HasExited)
{
    Stop-Process -Id $startedProcess.Id -Force
}
