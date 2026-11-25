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

$failures =
    New-Object System.Collections.Generic.List[string]

function Add-GameTypeTree(
    [Mono.Cecil.TypeDefinition]$type,
    [hashtable]$table) {
    $table[$type.FullName] = $type
    foreach ($nested in $type.NestedTypes) {
        Add-GameTypeTree $nested $table
    }
}

function Add-PluginTypeTree(
    [Mono.Cecil.TypeDefinition]$type,
    [System.Collections.Generic.List[Mono.Cecil.TypeDefinition]]$list) {
    $list.Add($type)
    foreach ($nested in $type.NestedTypes) {
        Add-PluginTypeTree $nested $list
    }
}

$gameTypes = @{}
foreach ($type in $game.MainModule.Types) {
    Add-GameTypeTree $type $gameTypes
}

$pluginTypes =
    New-Object System.Collections.Generic.List[Mono.Cecil.TypeDefinition]
foreach ($type in $plugin.MainModule.Types) {
    Add-PluginTypeTree $type $pluginTypes
}

$requiredGameTypes = @(
    "UIBossHUD",
    "DoubleUIBossHUD",
    "DeathCatClone",
    "EnemyBruteBoss",
    "EnemyDogMiniboss",
    "EnemyFrogBoss",
    "EnemyJellyBeholder",
    "EnemyJellySpikerMiniBoss",
    "EnemyJuicedBurrowingMiniBoss",
    "EnemyJuicedMaggotMiniBoss",
    "EnemyJuicedMortarHopperMiniboss",
    "EnemyLightningMiniboss",
    "EnemyMaggotMiniBoss",
    "EnemyMillipedePoisonerMiniboss",
    "EnemySpiderMonster",
    "EnemyTentacleMonster",
    "EnemyWolfBoss",
    "EnemyWolfGuardianMiniboss",
    "EnemyWormBoss",
    "EnemyYngyaBoss",
    "WarriorTrioManager"
)

foreach ($name in $requiredGameTypes) {
    if (-not $gameTypes.ContainsKey($name)) {
        $failures.Add("game type missing: $name")
    }
}

$requiredFields = @{
    "UIBossHUD" = @("healthBar", "bossNameText")
    "DoubleUIBossHUD" = @(
        "healthBar1",
        "healthBar2",
        "bossNameText1",
        "bossNameText2"
    )
    "EnemyFrogBoss" = @(
        "p2HealthThreshold",
        "p3HealthThreshold",
        "startingHealth"
    )
    "EnemyJellyBeholder" = @("enemyRounds")
    "EnemyTentacleMonster" = @(
        "p2HealthThreshold",
        "startingHealth"
    )
    "EnemyWormBoss" = @(
        "p2HealthThreshold",
        "p3HealthThreshold",
        "startingHealth"
    )
    "WarriorTrioManager" = @("states")
}

foreach ($entry in $requiredFields.GetEnumerator()) {
    if (-not $gameTypes.ContainsKey($entry.Key)) {
        continue
    }

    $gameType = $gameTypes[$entry.Key]
    foreach ($fieldName in $entry.Value) {
        $field = $gameType.Fields |
            Where-Object Name -eq $fieldName |
            Select-Object -First 1
        if (-not $field) {
            $failures.Add(
                "game field missing: " +
                "$($entry.Key).$fieldName")
        }
    }
}

$requiredMethods = @{
    "UIBossHUD" = @("Play")
    "DoubleUIBossHUD" = @("Play")
    "DeathCatClone" = @("Update")
    "EnemyBruteBoss" = @("Update")
    "EnemyDogMiniboss" = @("IsReadyForNextBossPhase")
    "EnemyFrogBoss" = @("OnHit")
    "EnemyJellyBeholder" = @("ShouldStartSpawnEnemies")
    "EnemyJellySpikerMiniBoss" = @("Update")
    "EnemyJuicedBurrowingMiniBoss" = @("MoveRoutine")
    "EnemyJuicedMaggotMiniBoss" = @("Update")
    "EnemyJuicedMortarHopperMiniboss" = @("Update")
    "EnemyLightningMiniboss" = @("Update")
    "EnemyMaggotMiniBoss" = @("Update")
    "EnemyMillipedePoisonerMiniboss" = @("Update")
    "EnemySpiderMonster" = @("OnHit")
    "EnemyTentacleMonster" = @("OnHit")
    "EnemyWolfBoss" = @("OnHit")
    "EnemyWolfGuardianMiniboss" = @("IsReadyForNextBossPhase")
    "EnemyWormBoss" = @("OnHit")
    "EnemyYngyaBoss" = @("Phase1IE")
    "WarriorTrioManager" = @("CombatRoutine")
}

foreach ($entry in $requiredMethods.GetEnumerator()) {
    if (-not $gameTypes.ContainsKey($entry.Key)) {
        continue
    }

    $gameType = $gameTypes[$entry.Key]
    foreach ($methodName in $entry.Value) {
        $method = $gameType.Methods |
            Where-Object Name -eq $methodName |
            Select-Object -First 1
        if (-not $method) {
            $failures.Add(
                "game method missing: " +
                "$($entry.Key).$methodName")
        }
    }
}

$expectedPatchTargets = @{
    "BossHealthPhaseSingleHudPatch" =
        "UIBossHUD.Play"
    "BossHealthPhaseDoubleHudPatch" =
        "DoubleUIBossHUD.Play"
}

$foundPatchTargets = @{}
foreach ($type in $pluginTypes) {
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

        $targetType = $arguments[0].Value
        $methodName = $arguments[1].Value
        if ($targetType -is [Mono.Cecil.TypeReference] -and
            $methodName -is [string]) {
            $foundPatchTargets[$type.Name] =
                "$($targetType.Name).$methodName"
        }
    }
}

foreach ($entry in $expectedPatchTargets.GetEnumerator()) {
    if (-not $foundPatchTargets.ContainsKey($entry.Key)) {
        $failures.Add(
            "plugin patch missing: $($entry.Key)")
        continue
    }

    if ($foundPatchTargets[$entry.Key] -ne $entry.Value) {
        $failures.Add(
            "plugin patch mismatch: " +
            "$($entry.Key) -> " +
            "$($foundPatchTargets[$entry.Key]); " +
            "expected $($entry.Value)")
    }
}

$strings = New-Object System.Collections.Generic.HashSet[string]
foreach ($type in $pluginTypes) {
    foreach ($method in $type.Methods) {
        if (-not $method.HasBody) {
            continue
        }

        foreach ($instruction in $method.Body.Instructions) {
            if ($instruction.OpCode.Code -eq
                [Mono.Cecil.Cil.Code]::Ldstr -and
                $instruction.Operand -is [string]) {
                [void]$strings.Add(
                    [string]$instruction.Operand)
            }
        }
    }
}

foreach ($requiredString in @(
        "p2HealthThreshold",
        "p3HealthThreshold",
        "startingHealth",
        "enemyRounds",
        "beholderHealthThresholdToTriggerRound",
        "states",
        "hpPercentage",
        "bossNameText",
        "bossNameText1",
        "bossNameText2",
        "3BMod Boss Phase Boundaries")) {
    if (-not $strings.Contains($requiredString)) {
        $failures.Add(
            "plugin string missing: $requiredString")
    }
}

if ($failures.Count -gt 0) {
    Write-Host "Boss health phase HUD check failed:" -ForegroundColor Red
    foreach ($failure in $failures) {
        Write-Host "  $failure" -ForegroundColor Red
    }

    exit 1
}

Write-Host (
    "Boss health phase HUD check passed: " +
    "$($requiredGameTypes.Count) boss/HUD types, " +
    "$($expectedPatchTargets.Count) Harmony patches, " +
    "dynamic threshold fields verified.")
