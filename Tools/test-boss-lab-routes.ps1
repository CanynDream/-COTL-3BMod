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
$catalogType = $plugin.GetType(
    "BloodyBattleBalance.TestRoom.BossRouteCatalog",
    $true)
$flags = [Reflection.BindingFlags]::Static -bor
    [Reflection.BindingFlags]::NonPublic -bor
    [Reflection.BindingFlags]::Public
$count = [int]$catalogType.GetProperty(
    "Count",
    $flags
).GetValue($null)
if ($count -ne 49) {
    throw "Boss route count is $count; expected 49."
}

$routes = @(
    $catalogType.GetProperty(
        "All",
        $flags
    ).GetValue($null)
)
if ($routes.Count -ne 49) {
    throw "Boss route enumeration is $($routes.Count); expected 49."
}

$indices =
    New-Object System.Collections.Generic.HashSet[int]
$keys =
    New-Object System.Collections.Generic.HashSet[string]
$addressKeyByIndex = @{}
foreach ($route in $routes) {
    $routeType = $route.GetType()
    $instanceFlags =
        [Reflection.BindingFlags]::Instance -bor
        [Reflection.BindingFlags]::NonPublic -bor
        [Reflection.BindingFlags]::Public
    $index = [int]$routeType.GetProperty(
        "CommandIndex",
        $instanceFlags
    ).GetValue($route)
    $commandText = [string]$routeType.GetProperty(
        "CommandText",
        $instanceFlags
    ).GetValue($route)
    $addressKey = [string]$routeType.GetProperty(
        "AddressKey",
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

    if (-not $indices.Add($index)) {
        throw "Duplicate Boss command index: $index"
    }
    if ($commandText -ne $index.ToString("D2")) {
        throw "Bad Boss command text: $commandText for $index"
    }
    if ([string]::IsNullOrWhiteSpace($addressKey) -or
        $addressKey.Length -ne 32) {
        throw "Bad Addressable key for Boss ${index}: $addressKey"
    }
    if ($keys.Add($addressKey) -eq $false) {
        throw "Duplicate Boss Addressable key: $addressKey"
    }
    $addressKeyByIndex[$index] = $addressKey
    if ($kind -eq "Scene" -and
        $index -notin @(5, 6, 7)) {
        throw "Unexpected scene route for Boss $index"
    }
    if ($index -eq 5 -and
        $sceneName -ne "Dungeon Boss Wolf") {
        throw "Boss 05 has wrong scene: $sceneName"
    }
    if ($index -eq 6 -and
        $sceneName -ne "Dungeon Boss Yngya") {
        throw "Boss 06 has wrong scene: $sceneName"
    }
    if ($index -eq 7 -and
        $sceneName -ne "Dungeon Boss 5") {
        throw "Boss 07 has wrong scene: $sceneName"
    }
}

$removedKeys = @(
    "9ad9f21be1f54424d94ac8e462b94a42",
    "4ea288d975333a54eb755e7d75677e00",
    "526b46b3e982e5e4997e369f31d31b97",
    "f704ccadfc97b624fad20ecda8ee12cb",
    "d48cb555b82b3fb4295aa44d056896eb",
    "4ee5a4ee76fdf2047a227c57697bfe60",
    "022e29b0dbca337458feb7f6997c3881",
    "ba6c63307d3c55d4196db395afef1d4f",
    "b652fe5412ddc42468f208bc0fec304c")
foreach ($removedKey in $removedKeys) {
    if ($keys.Contains($removedKey)) {
        throw "Removed unused Boss key is still routable: $removedKey"
    }
}
if ($addressKeyByIndex[19] -ne
    "8a996d6de67a84eb3ba6ccef8755e42c") {
    throw "Boss 19 must be the active Barbatos prefab."
}
if ($addressKeyByIndex[20] -ne
    "af9b42b53cc52ba4d998fbf938f3d418") {
    throw "Boss 20 must be the active Barbatos Juiced prefab."
}
if ($addressKeyByIndex[23] -ne
    "f17a3ec2f2b0e46deac4755b2aa8085b") {
    throw "Boss 23 must be the active Amdusias prefab."
}
if ($addressKeyByIndex[24] -ne
    "1ced43bf6289a48428c6c14ac994dce6") {
    throw "Boss 24 must be the active Amdusias Juiced prefab."
}

for ($index = 1; $index -le 49; $index++) {
    if (-not $indices.Contains($index)) {
        throw "Missing Boss command index: $index"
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
    function Get-AllCecilTypes([Mono.Cecil.TypeDefinition]$type) {
        Write-Output $type
        foreach ($nested in $type.NestedTypes) {
            Get-AllCecilTypes $nested
        }
    }

    $bossLabType = $assemblyDefinition.MainModule.GetType(
        "BloodyBattleBalance.TestRoom.BossLabController")
    if ($bossLabType -eq $null) {
        throw "BossLabController was not found in the plugin."
    }

    $bindMethod = $bossLabType.Methods |
        Where-Object { $_.Name -eq "BindLoadedBosses" } |
        Select-Object -First 1
    if ($bindMethod -eq $null -or -not $bindMethod.HasBody) {
        throw "BossLabController.BindLoadedBosses was not found."
    }

    $closeAllCalls = @(
        $bindMethod.Body.Instructions |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.DeclaringType.FullName -eq
                    "RoomLockController" -and
                $_.Operand.Name -eq "CloseAll"
            })
    if ($closeAllCalls.Count -gt 0) {
        throw (
            "Boss Lab harness must not call RoomLockController.CloseAll; " +
            "the native method dereferences BiomeGenerator/HUD instances " +
            "that do not exist in the test room.")
    }

    $bossLabTypes = @(Get-AllCecilTypes $bossLabType)
    $allBossLabCalls = @(
        $bossLabTypes |
            ForEach-Object { $_.Methods } |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference]
            })
    $leshyRitualLookups = @(
        $allBossLabCalls |
            Where-Object {
                $_.Operand -is [Mono.Cecil.GenericInstanceMethod] -and
                $_.Operand.Name -eq "GetComponentsInChildren" -and
                @(
                    $_.Operand.GenericArguments |
                        Where-Object {
                            $_.FullName -eq "WormBossIntroRitual"
                        }
                ).Count -gt 0
            })
    if ($leshyRitualLookups.Count -eq 0) {
        throw (
            "BOSS2.2 must locate the native WormBossIntroRitual " +
            "hierarchy by exact type.")
    }

    $leshyBossLookups = @(
        $allBossLabCalls |
            Where-Object {
                $_.Operand -is [Mono.Cecil.GenericInstanceMethod] -and
                $_.Operand.Name -eq "GetComponentsInChildren" -and
                @(
                    $_.Operand.GenericArguments |
                        Where-Object {
                            $_.FullName -eq "EnemyWormBoss"
                        }
                ).Count -gt 0
            })
    if ($leshyBossLookups.Count -eq 0) {
        throw (
            "BOSS2.2 must locate native EnemyWormBoss entities by " +
            "exact type before spawning the selected test boss.")
    }

    $isolationType = $assemblyDefinition.MainModule.GetType(
        "BloodyBattleBalance.TestRoom.BossLabEnemyIsolation")
    if ($isolationType -eq $null) {
        throw "BossLabEnemyIsolation was not found."
    }

    $isolationAdds = @(
        $bindMethod.Body.Instructions |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand -is [Mono.Cecil.GenericInstanceMethod] -and
                $_.Operand.Name -eq "AddComponent" -and
                @(
                    $_.Operand.GenericArguments |
                        Where-Object {
                            $_.FullName -eq $isolationType.FullName
                        }
                ).Count -gt 0
            })
    if ($isolationAdds.Count -eq 0) {
        throw (
            "BindLoadedBosses must attach BossLabEnemyIsolation for the " +
            "test-boss session.")
    }

    $startLeshyWithoutIntro = $bossLabType.Methods |
        Where-Object {
            $_.Name -eq "StartLeshyWithoutIntro" -and
            $_.HasBody
        } |
        Select-Object -First 1
    if ($startLeshyWithoutIntro -eq $null) {
        throw "BossLabController.StartLeshyWithoutIntro was not found."
    }

    $hasWormPreload = @(
        $allBossLabCalls |
            Where-Object {
                $_.Operand.DeclaringType.FullName -eq
                    "EnemyWormBoss" -and
                $_.Operand.Name -eq "Preload"
            }).Count -gt 0
    $hasWormBeginPhase1 = @(
        $allBossLabCalls |
            Where-Object {
                $_.Operand.DeclaringType.FullName -eq
                    "EnemyWormBoss" -and
                $_.Operand.Name -eq "BeginPhase1"
            }).Count -gt 0
    if (-not $hasWormPreload -or
        -not $hasWormBeginPhase1) {
        throw (
            "BOSS2.2 must preload EnemyWormBoss and call " +
            "BeginPhase1 directly.")
    }

    $playerPlacementMethod = $bossLabType.Methods |
        Where-Object {
            $_.Name -eq "PlacePlayersInsideBossArena" -and
            $_.HasBody
        } |
        Select-Object -First 1
    if ($playerPlacementMethod -eq $null) {
        throw "BossLabController.PlacePlayersInsideBossArena was not found."
    }

    $placementCalls = @(
        $playerPlacementMethod.Body.Instructions |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference]
            })
    $hasRoomBoundaryCheck = @(
        $placementCalls |
            Where-Object {
                $_.Operand.DeclaringType.FullName -eq
                    "RoomLockController" -and
                $_.Operand.Name -eq "IsPositionOutOfRoom"
            }).Count -gt 0
    $hasPhysicsSync = @(
        $placementCalls |
            Where-Object {
                $_.Operand.DeclaringType.FullName -eq
                    "UnityEngine.Physics2D" -and
                $_.Operand.Name -eq "SyncTransforms"
            }).Count -gt 0
    if (-not $hasRoomBoundaryCheck -or -not $hasPhysicsSync) {
        throw (
            "BOSS2.2 must place players inside the arena without deleting " +
            "room boundary colliders.")
    }

    $defaultSwordMethod = $bossLabType.Methods |
        Where-Object {
            $_.Name -eq "GiveBossLabDefaultSword" -and
            $_.HasBody
        } |
        Select-Object -First 1
    if ($defaultSwordMethod -eq $null) {
        throw "BossLabController.GiveBossLabDefaultSword was not found."
    }

    $defaultSwordCalls = @(
        $defaultSwordMethod.Body.Instructions |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -or
                $_.Operand -is [Mono.Cecil.FieldReference]
            })
    $hasSetWeapon = @(
        $defaultSwordCalls |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.DeclaringType.FullName -eq "PlayerWeapon" -and
                $_.Operand.Name -eq "SetWeapon"
            }).Count -gt 0
    $hasForceWeapons = @(
        $defaultSwordCalls |
            Where-Object {
                $_.Operand -is [Mono.Cecil.FieldReference] -and
                $_.Operand.DeclaringType.FullName -eq "PlayerWeapon" -and
                $_.Operand.Name -eq "ForceWeapons"
            }).Count -gt 0
    $instructions = @($defaultSwordMethod.Body.Instructions)
    $hasLevelOneSword = $false
    for ($offset = 2; $offset -lt $instructions.Count; $offset++) {
        $call = $instructions[$offset]
        if ($call.Operand -is [Mono.Cecil.MethodReference] -and
            $call.Operand.DeclaringType.FullName -eq "PlayerWeapon" -and
            $call.Operand.Name -eq "SetWeapon" -and
            $instructions[$offset - 1].OpCode.Value -eq
                [Mono.Cecil.Cil.Code]::Ldc_I4_1 -and
            $instructions[$offset - 2].OpCode.Value -eq
                [Mono.Cecil.Cil.Code]::Ldc_I4_0) {
            $hasLevelOneSword = $true
            break
        }
    }
    if (-not $hasSetWeapon -or
        -not $hasForceWeapons -or
        -not $hasLevelOneSword) {
        throw (
            "BOSS2.2 must equip the Level 1 default sword through " +
            "PlayerWeapon.SetWeapon with ForceWeapons enabled.")
    }

    $hasDungeonFloorCall = $allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "Inteaction_DoorRoomDoor" -and
            $_.Operand.Name -eq "GetFloor"
        }
    $hasMapBossNodeCall = $allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "Map.Map" -and
            $_.Operand.Name -eq "GetBossNode"
        }
    $hasMapAddPathCall = $allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "Map.MapManager" -and
            $_.Operand.Name -eq "AddNodeToPath"
        }
    $hasMapGenerateCall = $allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "Map.MapManager" -and
            $_.Operand.Name -eq "GenerateNewMap"
        }
    $hasBiomeRegenerateCall = $allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "MMBiomeGeneration.BiomeGenerator" -and
            $_.Operand.Name -eq "Regenerate"
        }
    if (-not $hasDungeonFloorCall -or
        -not $hasMapBossNodeCall -or
        -not $hasMapAddPathCall -or
        -not $hasMapGenerateCall -or
        -not $hasBiomeRegenerateCall) {
        throw (
            "BOSS2.1 must enter a native dungeon run and load its " +
            "Mini Boss room through an override room.")
    }

    if ($allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "CheatConsole" -and
            $_.Operand.Name -eq "BossRoom"
        }) {
        throw "BOSS2.1 must not depend on CheatConsole.BossRoom."
    }

    $allBossLabStrings = @(
        $bossLabTypes |
            ForEach-Object { $_.Methods } |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            ForEach-Object { [string]$_.Operand })
    if ($allBossLabStrings -notcontains "Dungeon1") {
        throw "BOSS2.1 must load the native Dungeon1 scene."
    }
    if ($allBossLabStrings -contains "Base Biome 1") {
        throw "BOSS2.1 must not load the Base as the dungeon host."
    }

    if ($allBossLabCalls |
        Where-Object {
            $_.Operand.DeclaringType.FullName -eq
                "BloodyBattleBalance.TestRoom.TestRoomSpawnPlacementGuard"
        }) {
        throw "BOSS2.1 Bosses must not use test-room placement guards."
    }

    $completionType = $assemblyDefinition.MainModule.GetType(
        "BloodyBattleBalance.TestRoom.BossNormalRoomCompletion")
    if ($completionType -eq $null) {
        throw "BossNormalRoomCompletion was not found in the plugin."
    }

    $openAllCalls = @(
        $completionType.Methods |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.DeclaringType.FullName -eq
                    "RoomLockController" -and
                $_.Operand.Name -eq "OpenAll"
            })
    if ($openAllCalls.Count -eq 0) {
        throw "Normal Boss room completion must open room exits."
    }
}
finally {
    $assemblyDefinition.Dispose()
}

Write-Host (
    "Boss Lab route catalog passed: 49 unique indices, " +
    "49 unique Addressable keys, scene routes 05/06/07, " +
    "native dungeon Boss-room routing, no test placement guard, " +
    "Leshy ritual removal by exact type, direct EnemyWormBoss " +
    "phase start, test-only non-target Team2 isolation, player arena " +
    "placement with boundary validation, Level 1 default sword, and " +
    "room completion.")
