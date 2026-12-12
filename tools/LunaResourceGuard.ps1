# GAMING-RESOURCE-PRIORITY-20261101 / NO-VISIBLE-WINDOWS-20261101
# GAMEPLAY-PHASE-PRIORITY-20261101: game presence is not a battle/queue signal.
# Read-only process/localhost inspection. Never opens a window or controls a game.
[CmdletBinding()]
param([switch]$AsJson)

$script:LunaResourceGuardCache = $null
$script:LunaResourceGuardCacheAt = [DateTime]::MinValue
$script:LunaResourceGuardIgnoreKey = ''

function Resolve-LunaGameplayDecision {
    param([object[]]$Phases = @())
    $battle = @($Phases | Where-Object { $_.Phase -eq 'Battle' })
    $matching = @($Phases | Where-Object { $_.Phase -eq 'Matching' })
    $unknown = @($Phases | Where-Object { $_.Phase -notin @('Battle', 'Matching', 'Idle') })
    if ($battle.Count) { return [PSCustomObject]@{ Allowed = $false; Reason = 'battle-active' } }
    if ($matching.Count) { return [PSCustomObject]@{ Allowed = $false; Reason = 'matchmaking-active' } }
    if ($unknown.Count) { return [PSCustomObject]@{ Allowed = $false; Reason = 'gameplay-state-unavailable' } }
    return [PSCustomObject]@{ Allowed = $true; Reason = $(if ($Phases.Count) { 'games-idle-confirmed' } else { 'no-detected-game' }) }
}

function Get-LunaDeclaredGamePhase {
    param([string]$GameKey, [int[]]$ProcessIds)
    $path = Join-Path $PSScriptRoot '..\artifacts\luna-game-phase.json'
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return $null }
    if ((Get-Item -LiteralPath $path -ErrorAction Stop).Length -gt 16384) { throw 'Game phase declaration is too large.' }
    $declarations = Get-Content -LiteralPath $path -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
    foreach ($entry in @($declarations.Games)) {
        if ($entry.GameKey -ne $GameKey -or $entry.Source -ne 'explicit-user-declaration') { continue }
        if ($entry.Phase -notin @('Battle', 'Matching', 'Idle')) { continue }
        $expiry = if ($entry.ExpiresAtUtc -is [DateTime]) { $entry.ExpiresAtUtc.ToUniversalTime() }
            else { [DateTime]::Parse([string]$entry.ExpiresAtUtc, [Globalization.CultureInfo]::InvariantCulture,
                [Globalization.DateTimeStyles]::RoundtripKind).ToUniversalTime() }
        if ([DateTime]::UtcNow -ge $expiry) { continue }
        if (@($ProcessIds | Where-Object { $entry.ProcessIds -contains $_ }).Count -eq 0) { continue }
        return [PSCustomObject]@{ Game = $GameKey; Phase = $entry.Phase; Evidence = 'explicit-user-declaration'; Detail = 'session-scoped, expires'; }
    }
    return $null
}

function Resolve-LunaWarThunderPhase {
    param($Mission, $Indicators, $Flight, $Declared)
    # A current, PID-bound human declaration is authoritative; localhost telemetry may be stale
    # or remain active outside a match. Declarations expire and are scoped to the observed process.
    if ($Declared -and $Declared.Phase -in @('Battle', 'Matching', 'Idle')) { return $Declared }
    # A terminal mission response can persist while vehicle/indicator telemetry remains valid.
    # Without an explicit user declaration this is Unknown, not proof of an active battle or Idle.
    if ($Mission -and $Mission.status -eq 'fail') {
        if ($Declared -and $Declared.Phase -eq 'Idle') { return $Declared }
        return [PSCustomObject]@{ Game = 'WarThunder'; Phase = 'Unknown'; Evidence = 'localhost:8111'; Detail = 'terminal mission telemetry; explicit user state needed' }
    }
    # Invalid flight telemetry also occurs in ground battles, while dead or spectating.
    # It cannot prove a hangar, ended match, or an empty matchmaking queue.
    if (($Mission -and $Mission.status -eq 'running' -and $null -ne $Mission.objectives -and @($Mission.objectives).Count -gt 0) -or
        ($Indicators -and $Indicators.valid -eq $true) -or
        ($Flight -and $Flight.valid -eq $true)) {
        return [PSCustomObject]@{ Game = 'WarThunder'; Phase = 'Battle'; Evidence = 'localhost:8111'; Detail = 'active mission/vehicle telemetry' }
    }
    if ($Declared -and $Declared.Phase -eq 'Idle') { return $Declared }
    return [PSCustomObject]@{ Game = 'WarThunder'; Phase = 'Unknown'; Evidence = 'phase-not-exposed'; Detail = 'queue/hangar not distinguishable from available telemetry; explicit user state needed' }
}

function Get-LunaWarThunderPhase {
    param([int[]]$ProcessIds)
    $declared = Get-LunaDeclaredGamePhase -GameKey 'WarThunder' -ProcessIds $ProcessIds
    if ($declared) { return $declared }
    $observations = @{}
    foreach ($endpoint in @('mission.json', 'indicators', 'state')) {
        try {
            # Fixed loopback GETs only. No input commands, login data or game memory access.
            $request = [Net.HttpWebRequest]::CreateHttp("http://127.0.0.1:8111/$endpoint")
            $request.Proxy = $null
            $request.Timeout = 500
            $request.ReadWriteTimeout = 500
            $request.AllowAutoRedirect = $false
            $response = $null
            $reader = $null
            try {
                $response = $request.GetResponse()
                if ($response.ContentLength -gt 65536) { throw 'Unexpectedly large telemetry response.' }
                $reader = [IO.StreamReader]::new($response.GetResponseStream())
                $buffer = New-Object char[] 65537
                $count = $reader.ReadBlock($buffer, 0, $buffer.Length)
                if ($count -gt 65536) { throw 'Telemetry response exceeds bound.' }
                $observations[$endpoint] = ([string]::new($buffer, 0, $count) | ConvertFrom-Json -ErrorAction Stop)
            }
            finally {
                if ($reader) { $reader.Dispose() }
                if ($response) { $response.Dispose() }
            }
        }
        catch { $observations[$endpoint] = $null }
    }
    return Resolve-LunaWarThunderPhase -Mission $observations['mission.json'] -Indicators $observations['indicators'] -Flight $observations['state'] -Declared $declared
}

function Get-LunaResourceGateState {
    [CmdletBinding()]
    param([switch]$Force, [int[]]$IgnoreProcessId = @())

    $now = [DateTime]::UtcNow
    $ignoreKey = (@($IgnoreProcessId | Sort-Object -Unique) -join ',')
    if (-not $Force -and $script:LunaResourceGuardCache -and
        $script:LunaResourceGuardIgnoreKey -eq $ignoreKey -and
        ($now - $script:LunaResourceGuardCacheAt).TotalSeconds -lt 5) {
        return $script:LunaResourceGuardCache
    }

    # Launchers, Steam, overlays and hardware monitors alone are not game evidence.
    # Keep process inspection batched: accessing Process.Path one process at a time can
    # stall the guarded build wait when Windows blocks on a protected process handle.
    # The named fallback also recognizes protected games whose path is unavailable.
    $knownGames = @('aces', 'aces_BE', 'gmod', 'hl2', 'cs2', 'csgo', 'dota2',
        'javaw', 'GTA5', 'GTA5_Enhanced', 'RDR2', 'eldenring', 'Cyberpunk2077',
        'Starfield', 'Fallout4', 'SkyrimSE', 'ForzaHorizon5', 'Zompiercer',
        'EscapeFromTarkov', 'Warframe.x64', 'WorldOfTanks', 'WorldOfWarships',
        'League of Legends', 'VALORANT-Win64-Shipping', 'RainbowSix', 'bf6',
        'Battlefield', 'cod', 'RustClient', 'RobloxPlayerBeta', 'Minecraft.Windows',
        'Terraria', 'Stardew Valley', 'Factorio', 'RimWorldWin64', 'Satisfactory',
        'FactoryGame-Win64-Shipping', 'BaldursGate3', 'bg3', 'bg3_dx11',
        '战略防空沙盒')
    $games = @()
    $inspectionError = $null
    try {
        foreach ($process in @(Get-CimInstance -ClassName Win32_Process `
            -Property ProcessId, Name, ExecutablePath -ErrorAction Stop)) {
            $processId = [int]$process.ProcessId
            if ($IgnoreProcessId -contains $processId -or $processId -eq $PID) { continue }
            $name = [IO.Path]::GetFileNameWithoutExtension([string]$process.Name)
            if ($knownGames -contains $name -or $name -like 'StrategicAirDefenseSandboxUnity*') {
                $games += [PSCustomObject]@{ Id = $processId; Name = $name; Source = 'game-process' }
                continue
            }
            $executable = [string]$process.ExecutablePath
            if ($executable -and $executable -match '(?i)[\\/]steamapps[\\/]common[\\/]' -and
                $name -notmatch '(?i)^(crash|report|unins|setup|launcher|easyanticheat|battleye)') {
                $games += [PSCustomObject]@{ Id = $processId; Name = $name; Source = 'steam-library-process' }
            }
        }
        # Steam RunningAppID and a launcher alone do not establish a gameplay phase.
    }
    catch { $inspectionError = $_.Exception.Message }

    $statePath = Join-Path $PSScriptRoot '..\artifacts\luna-resource-guard-state.json'
    $phases = @()
    try {
        $warThunder = @($games | Where-Object { $_.Name -in @('aces', 'aces_BE') })
        if ($warThunder.Count) {
            $phases += Get-LunaWarThunderPhase -ProcessIds @($warThunder | ForEach-Object { $_.Id })
        }
        foreach ($game in @($games | Where-Object { $_.Name -notin @('aces', 'aces_BE') } | Group-Object Name)) {
            $declared = Get-LunaDeclaredGamePhase -GameKey $game.Name -ProcessIds @($game.Group | ForEach-Object { $_.Id })
            if ($declared) { $phases += $declared }
            else { $phases += [PSCustomObject]@{ Game = $game.Name; Phase = 'Unknown'; Evidence = 'adapter-unavailable'; Detail = 'game presence alone is not battle evidence' } }
        }
    }
    catch { $inspectionError = "Game phase inspection unavailable: $($_.Exception.Message)" }

    $decision = Resolve-LunaGameplayDecision -Phases $phases
    $allowed = -not $inspectionError -and $decision.Allowed
    $reason = if ($inspectionError) { 'inspection-unavailable' } else { $decision.Reason }
    $result = [PSCustomObject]@{
        CheckedAtUtc = $now.ToString('o')
        HeavyWorkAllowed = $allowed
        Reason = $reason
        Games = @($games)
        GameplayPhases = @($phases)
        Policy = 'GAMEPLAY-PHASE-PRIORITY-20261101'
        NoVisibleWindows = $true
        CooldownUntilUtc = $null
        InspectionError = $inspectionError
    }
    # Ignore the legacy process-exit cooldown. Match end/confirmed Idle needs no game exit.
    try {
        [IO.Directory]::CreateDirectory((Split-Path -Parent $statePath)) | Out-Null
        [PSCustomObject]@{ Policy = $result.Policy; LastCheckedAtUtc = $now.ToString('o');
            Reason = $reason; Phases = @($phases); CooldownUntilUtc = $null } |
            ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $statePath -Encoding UTF8 -ErrorAction Stop
    }
    catch {
        $result.HeavyWorkAllowed = $false
        $result.Reason = 'inspection-unavailable'
        $result.InspectionError = "Resource state unavailable: $($_.Exception.Message)"
    }
    $script:LunaResourceGuardCache = $result
    $script:LunaResourceGuardCacheAt = $now
    $script:LunaResourceGuardIgnoreKey = $ignoreKey
    return $result
}

function Assert-LunaHeavyWorkAllowed {
    [CmdletBinding()]
    param([switch]$Force, [int[]]$IgnoreProcessId = @())
    $gate = Get-LunaResourceGateState -Force:$Force -IgnoreProcessId $IgnoreProcessId
    if (-not $gate.HeavyWorkAllowed) {
        $names = (@($gate.Games | ForEach-Object { $_.Name }) -join ', ')
        throw "[LUNA-WORK-DEFERRED] Heavy work is prohibited: $($gate.Reason); games=$names. Preserve checkpoint; do not retry in foreground/background or reduce cores to bypass."
    }
}

function Wait-LunaGuardedProcess {
    [CmdletBinding()]
    param([Parameter(Mandatory = $true)]$ProcessInfo, [int]$TimeoutSeconds = 600)
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $guardPollCount = 0
    $nextGuardProgressAtSeconds = 0.0
    while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        $wait = [Round55.ProcessControl.NativeProcess]::WaitForSingleObject($ProcessInfo.hProcess, 1000)
        if ($wait -eq 0) { return 0 }
        if ($wait -ne 258) { return $wait }
        # Only a verified, caller-owned diagnostic process may be ignored.
        # The caller's finally block closes/terminates its own isolated Job on defer.
        $guardPollCount++
        $elapsedSeconds = $timer.Elapsed.TotalSeconds
        $reportGuardPoll = $guardPollCount -eq 1 -or $elapsedSeconds -ge $nextGuardProgressAtSeconds
        if ($reportGuardPoll) {
            Write-Verbose ("LUNA GUARDED WAIT: resource check #{0} starting at {1:0.0}s; processId={2}." `
                -f $guardPollCount, $elapsedSeconds, $ProcessInfo.processId)
            $nextGuardProgressAtSeconds = $elapsedSeconds + 15.0
        }
        $jobProcessIds = [int[]][Round55.ProcessControl.NativeProcess]::GetJobProcessIds($ProcessInfo.hJob)
        if ($jobProcessIds.Length -eq 0 -or $jobProcessIds -notcontains [int]$ProcessInfo.processId) {
            # The root process may exit after the timed wait but before the job PID snapshot.
            # Confirm completion once more before treating a transient exit race as an identity failure;
            # callers still verify that the isolated job is empty before accepting the result.
            if ([Round55.ProcessControl.NativeProcess]::WaitForSingleObject($ProcessInfo.hProcess, 0) -eq 0) {
                return 0
            }
            throw 'The isolated job process identity could not be verified for the resource check.'
        }
        if ($reportGuardPoll) {
            Write-Verbose ("LUNA GUARDED WAIT: isolated job PID list read; count={0}; ids=[{1}]." `
                -f $jobProcessIds.Length, ($jobProcessIds -join ','))
            Write-Verbose ("LUNA GUARDED WAIT: resource check #{0} querying remaining processes." -f $guardPollCount)
        }
        Assert-LunaHeavyWorkAllowed -IgnoreProcessId $jobProcessIds
        if ($reportGuardPoll) {
            Write-Verbose ("LUNA GUARDED WAIT: resource check #{0} returned allowed at {1:0.0}s." `
                -f $guardPollCount, $timer.Elapsed.TotalSeconds)
        }
    }
    return 258
}

if ($MyInvocation.InvocationName -ne '.') {
    $gate = Get-LunaResourceGateState -Force
    if ($AsJson) { $gate | ConvertTo-Json -Depth 6 } else { $gate }
}
