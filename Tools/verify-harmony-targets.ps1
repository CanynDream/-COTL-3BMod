[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$PluginAssembly,

    [Parameter(Mandatory = $true)]
    [string]$GameAssembly,

    [Parameter(Mandatory = $true)]
    [string]$CecilAssembly
)

$ErrorActionPreference = "Stop"
Add-Type -Path (Resolve-Path -LiteralPath $CecilAssembly)

$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Resolve-Path -LiteralPath $PluginAssembly))
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Resolve-Path -LiteralPath $GameAssembly))

$gameTypes = @{}
function Add-GameTypeTree([Mono.Cecil.TypeDefinition]$type) {
    $gameTypes[$type.FullName] = $type
    foreach ($nested in $type.NestedTypes) {
        Add-GameTypeTree $nested
    }
}

foreach ($type in $game.MainModule.Types) {
    Add-GameTypeTree $type
}

$failures = New-Object System.Collections.Generic.List[string]
$checked = 0

function Test-PatchType([Mono.Cecil.TypeDefinition]$type) {
    foreach ($attribute in $type.CustomAttributes) {
        if ($attribute.AttributeType.Name -notin @(
                "HarmonyPatch",
                "HarmonyPatchAttribute")) {
            continue
        }

        $arguments = $attribute.ConstructorArguments
        if ($arguments.Count -lt 2) {
            continue
        }

        $targetReference = $arguments[0].Value
        $methodName = $arguments[1].Value
        if ($targetReference -isnot [Mono.Cecil.TypeReference] -or
            $methodName -isnot [string]) {
            continue
        }

        $script:checked++
        $targetName = $targetReference.FullName
        if (-not $gameTypes.ContainsKey($targetName)) {
            $failures.Add(
                "$($type.FullName): target type '$targetName' not found")
            continue
        }

        $targetType = $gameTypes[$targetName]
        $declared = @(
            $targetType.Methods |
                Where-Object { $_.Name -eq $methodName })
        if ($declared.Count -eq 0) {
            $failures.Add(
                "$($type.FullName): '$targetName.$methodName()' " +
                "is inherited or missing; Harmony requires the declaring type")
        }
    }

    foreach ($nested in $type.NestedTypes) {
        Test-PatchType $nested
    }
}

foreach ($type in $plugin.MainModule.Types) {
    Test-PatchType $type
}

if ($failures.Count -gt 0) {
    Write-Host "Harmony target preflight failed:" -ForegroundColor Red
    foreach ($failure in $failures) {
        Write-Host "  $failure" -ForegroundColor Red
    }
    exit 1
}

Write-Host "Harmony target preflight passed: $checked explicit type/method targets."
