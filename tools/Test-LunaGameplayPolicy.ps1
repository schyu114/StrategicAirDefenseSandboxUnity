# Offline policy assertions only: no compiler, game, workload, GUI, or process launch.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
$checks = 0
function Assert-Decision([string[]]$Phases, [bool]$Expected, [string]$Reason) {
    $objects = @($Phases | ForEach-Object { [PSCustomObject]@{ Phase = $_ } })
    $actual = Resolve-LunaGameplayDecision -Phases $objects
    if ($actual.Allowed -ne $Expected -or $actual.Reason -ne $Reason) { throw "Policy mismatch: $Phases -> $($actual.Reason)" }
    $script:checks++
}
Assert-Decision @() $true 'no-detected-game'
Assert-Decision @('Battle') $false 'battle-active'
Assert-Decision @('Matching') $false 'matchmaking-active'
Assert-Decision @('Idle') $true 'games-idle-confirmed'
Assert-Decision @('Idle','Matching') $false 'matchmaking-active'
Assert-Decision @('Idle','Battle') $false 'battle-active'
Assert-Decision @('Unknown') $false 'gameplay-state-unavailable'
Assert-Decision @('Idle','Unknown') $false 'gameplay-state-unavailable'
Assert-Decision @('unsupported-value') $false 'gameplay-state-unavailable'
$falseTelemetry = [PSCustomObject]@{ valid = $false }
$trueTelemetry = [PSCustomObject]@{ valid = $true }
$mission = [PSCustomObject]@{ status = 'running'; objectives = @([PSCustomObject]@{ primary = $true; status = 'in_progress' }) }
$failedMission = [PSCustomObject]@{ status = 'fail'; objectives = @() }
$nullObjectives = [PSCustomObject]@{ status = 'running'; objectives = $null }
$idle = [PSCustomObject]@{ Phase = 'Idle'; Evidence = 'offline-fixture-only' }
$matching = [PSCustomObject]@{ Phase = 'Matching'; Evidence = 'offline-fixture-only' }
foreach ($case in @(
    @{ Mission=$mission; Indicators=$falseTelemetry; Flight=$falseTelemetry; Declared=$null; Expected='Battle' },
    @{ Mission=$null; Indicators=$trueTelemetry; Flight=$falseTelemetry; Declared=$null; Expected='Battle' },
    @{ Mission=$null; Indicators=$falseTelemetry; Flight=$trueTelemetry; Declared=$null; Expected='Battle' },
    @{ Mission=$nullObjectives; Indicators=$falseTelemetry; Flight=$falseTelemetry; Declared=$null; Expected='Unknown' },
    @{ Mission=$null; Indicators=$null; Flight=$null; Declared=$null; Expected='Unknown' },
    @{ Mission=$nullObjectives; Indicators=$falseTelemetry; Flight=$falseTelemetry; Declared=$idle; Expected='Idle' },
    @{ Mission=$mission; Indicators=$trueTelemetry; Flight=$trueTelemetry; Declared=$idle; Expected='Idle' },
    @{ Mission=$failedMission; Indicators=$trueTelemetry; Flight=$trueTelemetry; Declared=$null; Expected='Unknown' },
    @{ Mission=$failedMission; Indicators=$trueTelemetry; Flight=$trueTelemetry; Declared=$idle; Expected='Idle' },
    @{ Mission=$null; Indicators=$null; Flight=$null; Declared=$matching; Expected='Matching' }
)) {
    $actual = Resolve-LunaWarThunderPhase -Mission $case.Mission -Indicators $case.Indicators -Flight $case.Flight -Declared $case.Declared
    if ($actual.Phase -ne $case.Expected) { throw "War Thunder classifier mismatch: expected $($case.Expected), got $($actual.Phase)" }
    $checks++
}
"PASS: $checks offline gameplay policy assertions. Live matchmaking/hangar transitions and workload cancellation NOT RUN."
