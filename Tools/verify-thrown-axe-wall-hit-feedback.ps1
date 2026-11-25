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

$failures = New-Object System.Collections.Generic.List[string]

$gameProjectile = $game.MainModule.GetType("Projectile")
if ($gameProjectile -eq $null) {
    $failures.Add("Game assembly does not contain Projectile.")
}
else {
    $destroy = $gameProjectile.Methods |
        Where-Object { $_.Name -eq "DestroyProjectile" } |
        Select-Object -First 1
    if ($destroy -eq $null -or
        $destroy.IsVirtual -or
        $destroy.Parameters.Count -ne 1 -or
        $destroy.Parameters[0].ParameterType.FullName -ne "System.Boolean") {
        $failures.Add(
            "Projectile.DestroyProjectile(bool) must exist and remain non-virtual.")
    }

    foreach ($methodName in @("EmitParticle", "SpawnChunks")) {
        $method = $gameProjectile.Methods |
            Where-Object { $_.Name -eq $methodName } |
            Select-Object -First 1
        if ($method -eq $null -or $method.IsPublic) {
            $failures.Add(
                "Projectile.$methodName must remain an accessible non-public method.")
        }
    }

    foreach ($fieldName in @("hitPrefab", "hitParticleObj")) {
        $field = $gameProjectile.Fields |
            Where-Object { $_.Name -eq $fieldName } |
            Select-Object -First 1
        if ($field -eq $null -or
            $field.FieldType.FullName -ne "UnityEngine.GameObject") {
            $failures.Add(
                "Projectile.$fieldName GameObject field is missing.")
        }
    }
}

$destroyer = $plugin.MainModule.GetType(
    "BloodyBattleBalance.Weapons.ThrownAxeEnemyBulletDestroyer")
if ($destroyer -eq $null) {
    $failures.Add("ThrownAxeEnemyBulletDestroyer type is missing.")
}
else {
    $methods = @($destroyer.Methods | Where-Object { $_.HasBody })
    foreach ($methodName in @(
            "NextWallHitScaleMultiplier",
            "ResetWallHitStreak")) {
        $method = $destroyer.Methods |
            Where-Object { $_.Name -eq $methodName } |
            Select-Object -First 1
        if ($method -eq $null) {
            $failures.Add(
                "Thrown-axe wall-hit streak method missing: $methodName")
        }
    }

    foreach ($fieldName in @("wallHitStreak", "lastWallHitTime")) {
        $field = $destroyer.Fields |
            Where-Object { $_.Name -eq $fieldName } |
            Select-Object -First 1
        if ($field -eq $null) {
            $failures.Add(
                "Thrown-axe wall-hit streak field missing: $fieldName")
        }
    }

    $instructions = @(
        foreach ($method in $methods) {
            foreach ($instruction in $method.Body.Instructions) {
                $instruction
            }
        })

    $feedbackCalls = @(
        $instructions | Where-Object {
            $_.Operand -is [Mono.Cecil.MethodReference] -and
            $_.Operand.Name -eq "DestroyProjectileWithWallHitFeedback"
        })
    if ($feedbackCalls.Count -ne 2) {
        $failures.Add(
            "Expected two wall-feedback destroy call sites; found " +
            "$($feedbackCalls.Count).")
    }

    $destroyCalls = @(
        $instructions | Where-Object {
            $_.Operand -is [Mono.Cecil.MethodReference] -and
            $_.Operand.DeclaringType.FullName -eq "Projectile" -and
            $_.Operand.Name -eq "DestroyProjectile"
        })
    if ($destroyCalls.Count -ne 1) {
        $failures.Add(
            "Expected one Projectile.DestroyProjectile call; found " +
            "$($destroyCalls.Count).")
    }

    $requiredText = @(
        "event:/player/Curses/arrow_hitwall",
        "EmitParticle",
        "SpawnChunks",
        "hitPrefab",
        "hitParticleObj")
    foreach ($required in $requiredText) {
        $found = @(
            $instructions | Where-Object {
                $_.Operand -ne $null -and
                $_.Operand.ToString() -eq $required
            })
        if ($found.Count -eq 0) {
            $failures.Add("Required wall-hit instruction operand missing: $required")
        }
    }

    $requiredCalls = @(
        "ObjectPool::Spawn",
        "CameraManager::shakeCamera",
        "AudioManager::PlayOneShot",
        "NextWallHitScaleMultiplier",
        "Transform::set_localScale",
        "UnityEngine.Vector3::op_Multiply")
    foreach ($required in $requiredCalls) {
        $found = @(
            $instructions | Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.FullName -match $required
            })
        if ($found.Count -eq 0) {
            $failures.Add("Required wall-hit call missing: $required")
        }
    }

    $forbidden = @(
        "EndOfLife",
        "ProjectileSplit",
        "OnRayEnter2D",
        "CreateExplosion")
    foreach ($name in $forbidden) {
        $found = @(
            $instructions | Where-Object {
                $_.Operand -is [Mono.Cecil.MethodReference] -and
                $_.Operand.FullName -match "\b$name\b"
            })
        if ($found.Count -gt 0) {
            $failures.Add(
                "Forbidden projectile-destruction path referenced: $name")
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host "Thrown-axe wall-hit feedback check failed:" -ForegroundColor Red
    foreach ($failure in $failures) {
        Write-Host "  $failure" -ForegroundColor Red
    }

    exit 1
}

Write-Host (
    "Thrown-axe wall-hit feedback passed: native sound/particle/hit prefab, " +
    "streak scaling, chunks, shake, forced recycle, and no split/explosion.")
