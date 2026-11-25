[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$PluginAssembly,

    [Parameter(Mandatory = $true)]
    [string]$GameAssembly
)

$ErrorActionPreference = "Stop"
$managedDir = Split-Path -Parent $GameAssembly
$bepInExCore = Join-Path (
    Split-Path -Parent (
        Split-Path -Parent $managedDir
    )
) "BepInEx\core"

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
$flags = [Reflection.BindingFlags]::Static -bor
    [Reflection.BindingFlags]::NonPublic -bor
    [Reflection.BindingFlags]::Public

$catalogType = $plugin.GetType(
    "BloodyBattleBalance.TestRoom.BossRouteCatalog",
    $true)
$commandRoutes = @(
    $catalogType.GetProperty(
        "All",
        $flags
    ).GetValue($null)
)
if ($commandRoutes.Count -ne 49) {
    throw "Boss command route count is $($commandRoutes.Count); expected 49."
}

$nativeCatalogType = $plugin.GetType(
    "BloodyBattleBalance.TestRoom.BossNativeRouteCatalog",
    $true)
$nativeRoutes = @(
    $nativeCatalogType.GetProperty(
        "All",
        $flags
    ).GetValue($null)
)
if ($nativeRoutes.Count -ne 49) {
    throw "Native Boss route count is $($nativeRoutes.Count); expected 49."
}

$expectedScenes = @{
    1 = "Dungeon Boss 1"
    2 = "Dungeon Boss 2"
    3 = "Dungeon Boss 3"
    4 = "Dungeon Boss 4"
    5 = "Dungeon Boss Wolf"
    6 = "Dungeon Boss Yngya"
    7 = "Dungeon Boss 5"
    32 = "Dungeon Boss 2"
}
$expectedBossRooms = @{
    1 = @(0, 1, "Assets/_Rooms/Boss Room Dungeon 1_1.prefab")
    2 = @(0, 1, "Assets/_Rooms/Boss Room Dungeon 1_2.prefab")
    3 = @(0, 1, "Assets/_Rooms/Boss Room Dungeon 1_3.prefab")
    4 = @(0, 1, "Assets/_Rooms/Boss Room Dungeon 1_4.prefab")
    5 = @(0, 1, "Assets/_Rooms/Boss Room Wolf.prefab")
    6 = @(0, 0, "Assets/_Rooms/Boss Room Yngya.prefab")
    7 = @(0, 0, "Assets/_Rooms/Boss Room Dungeon 1_6.prefab")
    32 = @(0, 1, "Assets/_Rooms/Boss Room Dungeon 1_2.prefab")
}
$indices =
    New-Object System.Collections.Generic.HashSet[int]
$pendingIndices = New-Object System.Collections.Generic.List[int]
$instanceFlags =
    [Reflection.BindingFlags]::Instance -bor
    [Reflection.BindingFlags]::NonPublic -bor
    [Reflection.BindingFlags]::Public
foreach ($route in $nativeRoutes) {
    $routeType = $route.GetType()
    $index = [int]$routeType.GetProperty(
        "CommandIndex",
        $instanceFlags
    ).GetValue($route)
    $kind = [string]$routeType.GetProperty(
        "Kind",
        $instanceFlags
    ).GetValue($route)
    $sceneName = [string]$routeType.GetProperty(
        "SceneName",
        $instanceFlags
    ).GetValue($route)
    $pendingReason = [string]$routeType.GetProperty(
        "PendingReason",
        $instanceFlags
    ).GetValue($route)
    $bossRoomX = [int]$routeType.GetProperty(
        "BossRoomX",
        $instanceFlags
    ).GetValue($route)
    $bossRoomY = [int]$routeType.GetProperty(
        "BossRoomY",
        $instanceFlags
    ).GetValue($route)
    $bossRoomPath = [string]$routeType.GetProperty(
        "BossRoomPath",
        $instanceFlags
    ).GetValue($route)

    if (-not $indices.Add($index)) {
        throw "Duplicate native Boss route index: $index"
    }

    if ($expectedScenes.ContainsKey($index)) {
        if ($kind -ne "Scene") {
            throw "Boss $index must use a native scene; found $kind."
        }
        if ($sceneName -ne $expectedScenes[$index]) {
            throw "Boss $index scene is $sceneName; expected $($expectedScenes[$index])."
        }
        $expectedRoom = $expectedBossRooms[$index]
        if ($bossRoomX -ne $expectedRoom[0] -or
            $bossRoomY -ne $expectedRoom[1] -or
            $bossRoomPath -ne $expectedRoom[2]) {
            throw (
                "Boss $index room is " +
                "($bossRoomX,$bossRoomY) '$bossRoomPath'; expected " +
                "($($expectedRoom[0]),$($expectedRoom[1])) " +
                "'$($expectedRoom[2])'.")
        }
        if ($index -eq 32) {
            $expectedClassName = [string]$routeType.GetProperty(
                "ExpectedClassName",
                $instanceFlags
            ).GetValue($route)
            if ($expectedClassName -ne "EnemyHopperMortarMiniboss") {
                throw (
                    "Boss 32 must resolve the exact native " +
                    "EnemyHopperMortarMiniboss class; found " +
                    "'$expectedClassName'.")
            }
        }
    }
    elseif ($kind -eq "MiniBossRoom") {
        $miniBossIndex = [int]$routeType.GetProperty(
            "MiniBossIndex",
            $instanceFlags
        ).GetValue($route)
        $expectedRootName = [string]$routeType.GetProperty(
            "ExpectedRootName",
            $instanceFlags
        ).GetValue($route)
        $expectedClassName = [string]$routeType.GetProperty(
            "ExpectedClassName",
            $instanceFlags
        ).GetValue($route)
        if ($miniBossIndex -lt 0 -or
            $bossRoomPath -notlike "Assets/_Rooms/MiniBoss Room Dungeon *.prefab") {
            throw "Boss $index has an invalid native MiniBoss room mapping."
        }
        if ([string]::IsNullOrWhiteSpace($expectedRootName) -or
            [string]::IsNullOrWhiteSpace($expectedClassName)) {
            throw "Boss $index MiniBoss route lacks exact identity metadata."
        }
    }
    elseif ($kind -in @("SpecialRoom", "LeaderRoom")) {
        $expectedClassName = [string]$routeType.GetProperty(
            "ExpectedClassName",
            $instanceFlags
        ).GetValue($route)
        if ([string]::IsNullOrWhiteSpace($bossRoomPath) -or
            [string]::IsNullOrWhiteSpace($expectedClassName)) {
            throw "Boss $index special-room route lacks exact room/class metadata."
        }
    }
    elseif ($kind -ne "Pending") {
        throw "Boss $index has unknown native route kind $kind."
    }
    elseif ([string]::IsNullOrWhiteSpace($pendingReason)) {
        throw "Boss $index is pending without an explicit reason."
    }
    if ($kind -eq "Pending") {
        $pendingIndices.Add($index)
    }
}

for ($index = 1; $index -le 49; $index++) {
    if (-not $indices.Contains($index)) {
        throw "Missing native Boss route index: $index"
    }
}

$cecilPath = Join-Path $bepInExCore "Mono.Cecil.dll"
if (-not (Test-Path -LiteralPath $cecilPath)) {
    throw "Mono.Cecil was not found: $cecilPath"
}

Add-Type -Path $cecilPath
$assemblyDefinition = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Resolve-Path -LiteralPath $PluginAssembly).Path)
try {
    $bossLabType = $assemblyDefinition.MainModule.GetType(
        "BloodyBattleBalance.TestRoom.BossLabController")
    if ($bossLabType -eq $null) {
        throw "BossLabController was not found in the plugin."
    }

    $sceneBossTimeout = $bossLabType.Fields |
        Where-Object { $_.Name -eq "SceneBossTimeout" } |
        Select-Object -First 1
    if ($sceneBossTimeout -eq $null -or
        !$sceneBossTimeout.HasConstant -or
        [single]$sceneBossTimeout.Constant -ne [single]90) {
        throw "Native Boss scene timeout must remain 90 seconds for manual tests."
    }

    $bossLabTypes = @(
        $assemblyDefinition.MainModule.GetTypes() |
            Where-Object {
                $_.FullName -like
                    "BloodyBattleBalance.TestRoom.BossLabController*"
            })
    $bossLabLogStrings = @(
        $bossLabTypes |
            ForEach-Object { $_.Methods } |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object { $_.Operand -is [string] } |
            ForEach-Object { $_.Operand })
    if (!($bossLabLogStrings | Where-Object {
                $_ -like "*catalogKind=*"
            })) {
        throw "Boss Lab must distinguish legacy catalogKind metadata."
    }
    if (!($bossLabLogStrings | Where-Object {
                $_ -like "*native route resolved*"
            })) {
        throw "Boss Lab must log the resolved native route."
    }

    $deathCatStateType = $bossLabType.NestedTypes |
        Where-Object {
            $_.Name -like "<PrepareDeathCatFirstPhase>*"
        } |
        Select-Object -First 1
    if ($deathCatStateType -eq $null) {
        throw "The DeathCat first-phase iterator state machine was not found."
    }
    $deathCatFieldReferences = @(
        $deathCatStateType.Methods |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object {
                $_.Operand -is [Mono.Cecil.FieldReference] -and
                $_.Operand.DeclaringType.FullName -eq
                    "Interaction_FinalBossAltar" -and
                $_.Operand.Name -eq "RefuseCallback"
            })
    if ($deathCatFieldReferences.Count -eq 0) {
        throw "Boss 07 must enter phase one through the native RefuseCallback."
    }

    $bossLabInstructions = @(
        $bossLabTypes |
            ForEach-Object { $_.Methods } |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions })
    $deathCatPhaseField = $bossLabType.Fields |
        Where-Object { $_.Name -eq "deathCatTestPhase" } |
        Select-Object -First 1
    $deathCatSecondPhase = $bossLabType.Fields |
        Where-Object { $_.Name -eq "DeathCatSecondPhase" } |
        Select-Object -First 1
    if ($deathCatPhaseField -eq $null -or
        $deathCatSecondPhase -eq $null -or
        !$deathCatSecondPhase.HasConstant -or
        [int]$deathCatSecondPhase.Constant -ne 2) {
        throw "Boss 07 must expose explicit phase-one and phase-two test paths."
    }
    $phase2Calls = @(
        $bossLabInstructions |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.DeclaringType.FullName -eq
                    "DeathCatController" -and
                $_.Operand.Name -eq "StartPhase2"
            })
    if ($phase2Calls.Count -eq 0) {
        throw "Boss 07 phase-two testing must retain the StartPhase2 shortcut."
    }

    $guardianOneReferences = @(
        $bossLabInstructions |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MemberReference] -and
                $_.Operand.FullName -like "*EnemyGuardian1*"
            })
    if ($guardianOneReferences.Count -eq 0) {
        throw "Boss 07 phase-one success must resolve EnemyGuardian1."
    }

    $routeStateType = $bossLabType.NestedTypes |
        Where-Object {
            $_.Name -like "<LoadRouteRoutine>*"
        } |
        Select-Object -First 1
    if ($routeStateType -eq $null) {
        throw "The LoadRouteRoutine iterator state machine was not found."
    }

    $routeCalls = @(
        $routeStateType.Methods |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference]
            })
    $hasNativeLookup = @(
        $routeCalls |
            Where-Object {
                $_.Operand.DeclaringType.FullName -eq
                    "BloodyBattleBalance.TestRoom.BossNativeRouteCatalog" -and
                $_.Operand.Name -eq "TryGet"
            }).Count -gt 0
    if (-not $hasNativeLookup) {
        throw "LoadRouteRoutine must resolve BossNativeRouteCatalog.TryGet."
    }

    $legacyCalls = @(
        $routeCalls |
            Where-Object {
                $_.Operand.Name -in @(
                    "LoadPrefabRoute",
                    "LoadNormalDungeonBossRoom"
                )
            })
    if ($legacyCalls.Count -gt 0) {
        throw (
            "BOSS3.0 must not dispatch the deprecated generic Dungeon 1 " +
            "boss-room path.")
    }

    $sceneStateType = $bossLabType.NestedTypes |
        Where-Object {
            $_.Name -like "<LoadNativeSceneRoute>*"
        } |
        Select-Object -First 1
    if ($sceneStateType -eq $null) {
        throw "The LoadNativeSceneRoute iterator state machine was not found."
    }
    $hasTransition = @(
        $sceneStateType.Methods |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.DeclaringType.FullName -eq
                    "MMTools.MMTransition" -and
                $_.Operand.Name -eq "Play"
            }).Count -gt 0
    if (-not $hasTransition) {
        throw "Native scene routes must use MMTransition.Play."
    }
if ($pendingIndices.Count -gt 0) {
    throw (
        "BOSS3.9 still has pending native routes: " +
        ($pendingIndices -join ", "))
}
}
finally {
    $assemblyDefinition.Dispose()
}

Write-Host (
    "Boss native route catalog passed: 49 routes, 01-07 native scenes, " +
    "all routes resolved, exact root/class metadata, " +
    "no generic Dungeon 1 Boss-room dispatch.")
