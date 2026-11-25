[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$PluginAssembly,

    [Parameter(Mandatory = $true)]
    [string]$CecilAssembly
)

$ErrorActionPreference = "Stop"
Add-Type -Path (Resolve-Path -LiteralPath $CecilAssembly)

$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Resolve-Path -LiteralPath $PluginAssembly))

function Get-TypeTree([Mono.Cecil.TypeDefinition]$type) {
    $type
    foreach ($nested in $type.NestedTypes) {
        Get-TypeTree $nested
    }
}

$types = @()
foreach ($type in $plugin.MainModule.Types) {
    $types += Get-TypeTree $type
}

$mechanic = $types |
    Where-Object {
        $_.FullName -eq
            "BloodyBattleBalance.Enemies.BarrierEyeDvdFormalMechanic"
    } |
    Select-Object -First 1
if ($null -eq $mechanic) {
    throw "Formal barrier-eye DVD mechanic is missing from the plugin."
}

$patch = $mechanic.NestedTypes |
    Where-Object Name -eq "BarrierEnemyStartPatch" |
    Select-Object -First 1
if ($null -eq $patch) {
    throw "BarrierEnemy.Start Harmony patch is missing."
}

$patchTargets = @()
foreach ($attribute in $patch.CustomAttributes) {
    if ($attribute.AttributeType.Name -match "HarmonyPatch") {
        $patchTargets += @(
            $attribute.ConstructorArguments |
                ForEach-Object { $_.Value })
    }
}

if (($patchTargets -join ",") -ne "BarrierEnemy,Start") {
    throw "Unexpected Harmony target: $($patchTargets -join ',')"
}

$mechanicTypes = @()
function Get-NestedTypeTree(
    [Mono.Cecil.TypeDefinition]$type) {
    $type
    foreach ($nested in $type.NestedTypes) {
        Get-NestedTypeTree $nested
    }
}
$mechanicTypes += Get-NestedTypeTree $mechanic

$instructions = @(
    $mechanicTypes |
        ForEach-Object { $_.Methods } |
        Where-Object HasBody |
        ForEach-Object { $_.Body.Instructions })

$messageFound = $false
foreach ($instruction in $instructions) {
    if ($instruction.OpCode.Code -eq [Mono.Cecil.Cil.Code]::Ldstr -and
        $instruction.Operand -match
            "Formal-room DVD barrier group armed") {
        $messageFound = $true
        break
    }
}

if (-not $messageFound) {
    throw "Formal-room DVD activation trace is missing."
}

$initializeCallFound = $false
foreach ($instruction in $instructions) {
    if ($instruction.Operand -is [Mono.Cecil.MethodReference] -and
        $instruction.Operand.Name -eq "Initialize" -and
        $instruction.Operand.DeclaringType.Name -eq "DvdBarrierEyeGroup") {
        $initializeCallFound = $true
        break
    }
}

if (-not $initializeCallFound) {
    throw "DvdBarrierEyeGroup.Initialize call is missing."
}

Write-Host (
    "DVD natural-group integration passed: " +
    "BarrierEnemy.Start -> DvdBarrierEyeGroup.Initialize.")
