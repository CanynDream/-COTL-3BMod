[CmdletBinding()]
param(
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$toolsRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$downloadRoot = Join-Path $toolsRoot "_downloads"

New-Item -ItemType Directory -Path $downloadRoot -Force | Out-Null

function Assert-UnderToolsRoot {
    param([string]$Path)

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $rootPrefix = $toolsRoot.TrimEnd(
        [System.IO.Path]::DirectorySeparatorChar,
        [System.IO.Path]::AltDirectorySeparatorChar) +
        [System.IO.Path]::DirectorySeparatorChar

    if (-not $fullPath.StartsWith(
        $rootPrefix,
        [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to modify a path outside Tools: $fullPath"
    }
}

function Install-ZipTool {
    param(
        [string]$Name,
        [string]$Url,
        [string]$ArchiveName,
        [string]$Sha256,
        [string]$TargetName
    )

    $target = Join-Path $toolsRoot $TargetName
    if ((Test-Path -LiteralPath $target) -and -not $Force) {
        Write-Host "$Name is already installed. Use -Force to reinstall."
        return
    }

    Assert-UnderToolsRoot -Path $target
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }

    $archive = Join-Path $downloadRoot $ArchiveName
    if (-not (Test-Path -LiteralPath $archive)) {
        Write-Host "Downloading $Name..."
        Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $archive
    }

    $actualHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $archive).Hash
    if ($actualHash -ne $Sha256) {
        throw "$Name archive checksum failed. Delete $archive and retry."
    }

    Write-Host "Installing $Name..."
    Expand-Archive -LiteralPath $archive -DestinationPath $target -Force
}

function Install-UnityPy {
    $target = Join-Path $toolsRoot "python-unitypy"
    if ((Test-Path -LiteralPath $target) -and -not $Force) {
        Write-Host "UnityPy is already installed. Use -Force to reinstall."
        return
    }

    Assert-UnderToolsRoot -Path $target
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }

    $pythonArchive = Join-Path $downloadRoot "python-3.12.10-embed-amd64.zip"
    if (-not (Test-Path -LiteralPath $pythonArchive)) {
        Write-Host "Downloading Python 3.12.10..."
        Invoke-WebRequest `
            -UseBasicParsing `
            -Uri "https://www.python.org/ftp/python/3.12.10/python-3.12.10-embed-amd64.zip" `
            -OutFile $pythonArchive
    }

    $expectedPythonHash =
        "4ACBED6DD1C744B0376E3B1CF57CE906F9DC9E95E68824584C8099A63025A3C3"
    $actualPythonHash =
        (Get-FileHash -Algorithm SHA256 -LiteralPath $pythonArchive).Hash
    if ($actualPythonHash -ne $expectedPythonHash) {
        throw "Python archive checksum failed. Delete $pythonArchive and retry."
    }

    Expand-Archive `
        -LiteralPath $pythonArchive `
        -DestinationPath $target `
        -Force

    $pth = Join-Path $target "python312._pth"
    $pthContent = Get-Content -LiteralPath $pth -Raw
    if ($pthContent.Contains("#import site")) {
        $pthContent = $pthContent.Replace("#import site", "import site")
        Set-Content -LiteralPath $pth -Value $pthContent -NoNewline
    }

    $python = Join-Path $target "python.exe"
    $getPip = Join-Path $downloadRoot "get-pip.py"
    if (-not (Test-Path -LiteralPath $getPip)) {
        Write-Host "Downloading pip bootstrap..."
        Invoke-WebRequest `
            -UseBasicParsing `
            -Uri "https://bootstrap.pypa.io/get-pip.py" `
            -OutFile $getPip
    }

    & $python $getPip
    if ($LASTEXITCODE -ne 0) {
        throw "pip bootstrap failed with exit code $LASTEXITCODE."
    }

    & $python -m pip install --disable-pip-version-check setuptools
    if ($LASTEXITCODE -ne 0) {
        throw "setuptools installation failed with exit code $LASTEXITCODE."
    }

    & $python -m pip install --disable-pip-version-check UnityPy==1.25.4
    if ($LASTEXITCODE -ne 0) {
        throw "UnityPy installation failed with exit code $LASTEXITCODE."
    }

    Write-Host "UnityPy installed in $target"
}

Install-ZipTool `
    -Name "dnSpyEx 6.6.0" `
    -Url "https://github.com/dnSpyEx/dnSpy/releases/download/v6.6.0/dnSpy-net-win64.zip" `
    -ArchiveName "dnSpy-net-win64-6.6.0.zip" `
    -Sha256 "8ED48F165DC355E869F3A0037AD4F9216147F995A5AE0258B296EEEF1F73AAB0" `
    -TargetName "dnSpyEx"

Install-ZipTool `
    -Name "ILSpy 11.2" `
    -Url "https://github.com/icsharpcode/ILSpy/releases/download/v11.2/ILSpy_windows_selfcontained_11.2.0.10050-x64.zip" `
    -ArchiveName "ILSpy-windows-selfcontained-11.2.zip" `
    -Sha256 "C30CDA0E5A22435DF5013EEFFA515594ABF144E2D06C9BB5DDCC9FCCDEFD69C8" `
    -TargetName "ILSpy"

Install-ZipTool `
    -Name "AssetRipper 2.0.0" `
    -Url "https://github.com/AssetRipper/AssetRipper/releases/download/2.0.0/AssetRipper_win_x64.zip" `
    -ArchiveName "AssetRipper-win-x64-2.0.0.zip" `
    -Sha256 "9A7EF0E7C5C3EA5B90B4E6D855E2D98D5F7EC8C3F9E26FCCBC194C6A7B01BAF7" `
    -TargetName "AssetRipper"

Install-UnityPy

Write-Host "Tool setup complete: $toolsRoot"
