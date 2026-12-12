[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $PlayerPath,

    [Parameter(Mandatory = $true)]
    [ValidateSet(
        'startup',
        'full-core',
        'extended-core',
        'presentation',
        'terrain-map-runtime',
        'deployment-association',
        'ordnance-debug',
        'simulation-frame-budget',
        'rwr-performance-regression',
        'performance',
        'logistics-map-performance',
        'profile-shutdown',
        'direct-flight-performance',
        'long-direct-flight-input-replay',
        'core-save',
        'named-save',
        'external-save',
        'demo'
    )]
    [string[]] $Suite,

    [ValidateRange(30, 7200)]
    [int] $TimeoutSeconds = 1800,

    [ValidateRange(1, 1)]
    [int] $ProfileSensorScanWorkers = 1,

    [ValidateRange(1, 4)]
    [int] $ProfileScale = 4,

    [ValidateRange(120, 3600)]
    [int] $ProfileFrames = 360,

    [ValidateRange(15, 60)]
    [int] $ProfileTargetFps = 15,

    [ValidateSet('large-force', 'technology-tree-user-scale', 'technology-tree-active-combat')]
    [string] $ProfileScenario = 'large-force',

    [ValidateSet('closed', 'open')]
    [string] $ProfileTechnologyResearchPanel = 'closed',

    [string] $ProfileRawOutputPath,

    [string] $ProfileTerrainId,

    [string] $LogDirectory,

    [string] $TechnologyScenarioPackagePath,

    [string] $TerrainMapPackagePath,

    [ValidateRange(1, 9)] [int] $LogisticsProfileRepetitions = 3,
    [ValidateRange(1, 60)] [int] $LogisticsProfileWarmupSeconds = 10,
    [ValidateRange(1, 600)] [int] $LogisticsProfileMeasuredSeconds = 60
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force
$currentProcess = Get-Process -Id $PID
$currentProcess.ProcessorAffinity = [IntPtr]1
if ($currentProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The headless test runner could not confirm its own single-core affinity mask 0x1.'
}
$env:DOTNET_PROCESSOR_COUNT = '1'

$resolvedPlayer = (Resolve-Path -LiteralPath $PlayerPath -ErrorAction Stop).Path
if ([IO.Path]::GetExtension($resolvedPlayer) -ine '.exe') {
    throw "PlayerPath must name a Windows Player executable: $resolvedPlayer"
}
$resolvedTechnologyScenarioPackagePath = $null
if (-not [string]::IsNullOrWhiteSpace($TechnologyScenarioPackagePath)) {
    if ($Suite.Count -ne 1 -or $Suite[0] -ne 'presentation') {
        throw 'TechnologyScenarioPackagePath is supported only with the isolated presentation suite.'
    }
    $technologyScenarioPackage = Get-Item -LiteralPath $TechnologyScenarioPackagePath -ErrorAction Stop
    if ($technologyScenarioPackage.PSIsContainer -or
        [IO.Path]::GetExtension($technologyScenarioPackage.FullName) -ine '.sasmission' -or
        ($technologyScenarioPackage.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw 'TechnologyScenarioPackagePath must name a regular, non-reparse .sasmission file.'
    }
    $resolvedTechnologyScenarioPackagePath = $technologyScenarioPackage.FullName
}
$resolvedTerrainMapPackagePath = $null
if (-not [string]::IsNullOrWhiteSpace($TerrainMapPackagePath)) {
    if ($Suite.Count -ne 1 -or $Suite[0] -notin @('presentation', 'terrain-map-runtime')) {
        throw 'TerrainMapPackagePath is supported only with the isolated presentation or terrain-map-runtime suite.'
    }
    $terrainMapPackage = Get-Item -LiteralPath $TerrainMapPackagePath -ErrorAction Stop
    if ($terrainMapPackage.PSIsContainer -or
        [IO.Path]::GetExtension($terrainMapPackage.FullName) -ine '.sasmap' -or
        ($terrainMapPackage.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw 'TerrainMapPackagePath must name a regular, non-reparse .sasmap file.'
    }
    $resolvedTerrainMapPackagePath = $terrainMapPackage.FullName
}
$playerBaseName = [IO.Path]::GetFileNameWithoutExtension($resolvedPlayer)
$playerDataDirectory = Join-Path (Split-Path -Parent $resolvedPlayer) "${playerBaseName}_Data"
if (-not (Test-Path -LiteralPath $playerDataDirectory -PathType Container)) {
    throw "Unity Player data directory is missing: $playerDataDirectory"
}
if (Get-Process -Name $playerBaseName -ErrorAction SilentlyContinue) {
    throw "A process named '$playerBaseName' is already running. The runner will not interact with or replace it."
}

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $LogDirectory) {
    $LogDirectory = Join-Path $repositoryRoot 'artifacts\headless-tests'
}
if (-not [IO.Path]::IsPathRooted($LogDirectory)) {
    $LogDirectory = Join-Path $repositoryRoot $LogDirectory
}
$LogDirectory = [IO.Path]::GetFullPath($LogDirectory)
New-Item -ItemType Directory -Path $LogDirectory -Force | Out-Null

function Quote-ProcessArgument([string] $Value) {
    return '"' + $Value.Replace('"', '\"') + '"'
}

if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    $processControlSource = Join-Path $PSScriptRoot 'StrictProcessJob.cs'
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath $processControlSource)
}

$testDefinitions = @{
    'startup' = @{ Argument = '--startup-self-test'; Marker = 'UNITY STARTUP SELF-TEST PASSED' }
    'full-core' = @{ Argument = '--full-core-self-test'; Marker = 'UNITY FULL CORE SELF-TEST PASSED' }
    'extended-core' = @{ Argument = '--extended-core-self-test'; Marker = 'UNITY EXTENDED CORE SELF-TEST PASSED' }
    'presentation' = @{ Argument = '--unity-presentation-self-test'; Marker = 'UNITY PRESENTATION SELF-TEST PASSED' }
    'terrain-map-runtime' = @{ Argument = '--unity-presentation-self-test --terrain-map-runtime-only'; Marker = 'UNITY PRESENTATION SELF-TEST PASSED' }
    'deployment-association' = @{ Argument = '--unity-presentation-self-test --deployment-association-only'; Marker = 'UNITY PRESENTATION SELF-TEST PASSED' }
    'ordnance-debug' = @{ Argument = '--unity-presentation-self-test --ordnance-debug-only'; Marker = 'UNITY PRESENTATION SELF-TEST PASSED' }
    'simulation-frame-budget' = @{ Argument = '--unity-presentation-self-test --simulation-frame-budget-only'; Marker = 'UNITY PRESENTATION SELF-TEST PASSED' }
    'rwr-performance-regression' = @{ Argument = '--rwr-performance-regression-self-test'; Marker = 'UNITY RWR PERFORMANCE REGRESSION PASSED' }
    'performance' = @{ Argument = '--performance-self-test'; Marker = 'UNITY PERFORMANCE SELF-TEST PASSED' }
    'logistics-map-performance' = @{ Argument = '--logistics-map-diagnostics-performance-self-test'; Marker = 'UNITY LOGISTICS/MAP/F9 PERFORMANCE PROFILE PASSED' }
    'profile-shutdown' = @{ Argument = ''; Marker = 'LIVE PLAYERLOOP PROFILE COMPLETED' }
    'direct-flight-performance' = @{ Argument = '--direct-flight-performance-self-test'; Marker = 'UNITY DIRECT-FLIGHT PERFORMANCE SELF-TEST PASSED' }
    'long-direct-flight-input-replay' = @{ Argument = '--long-direct-flight-input-replay-self-test'; Marker = 'UNITY LONG DIRECT-FLIGHT INPUT REPLAY PASSED' }
    'core-save' = @{ Argument = '--core-save-self-test'; Marker = 'UNITY CORE SAVE SELF-TEST PASSED' }
    'named-save' = @{ Argument = '--named-save-self-test'; Marker = 'UNITY NAMED-SAVE SELF-TEST PASSED' }
    'external-save' = @{ Argument = '--external-save-self-test'; Marker = 'UNITY EXTERNAL-SAVE SELF-TEST PASSED' }
    'demo' = @{ Argument = '--demo-self-test'; Marker = 'UNITY DEMO SELF-TEST PASSED' }
}

if ($ProfileTerrainId -and $ProfileTerrainId -notmatch '^[a-zA-Z0-9_]+$') {
    throw 'ProfileTerrainId must contain only letters, digits, and underscores.'
}
$profileOnlyOptionsUsed = [bool]$ProfileTerrainId -or
    $ProfileSensorScanWorkers -ne 1 -or
    $ProfileScenario -ne 'large-force' -or
    $ProfileTechnologyResearchPanel -ne 'closed' -or
    -not [string]::IsNullOrWhiteSpace($ProfileRawOutputPath)
if ($profileOnlyOptionsUsed -and $Suite -notcontains 'profile-shutdown') {
    throw 'ProfileScenario, ProfileTechnologyResearchPanel, ProfileRawOutputPath, ProfileTerrainId and ProfileSensorScanWorkers are only valid with Suite profile-shutdown.'
}
if ($ProfileTechnologyResearchPanel -eq 'open' -and $ProfileScenario -ne 'technology-tree-user-scale') {
    throw 'The technology research panel can only be profiled with ProfileScenario technology-tree-user-scale.'
}
$resolvedProfileRawOutputPath = $null
if (-not [string]::IsNullOrWhiteSpace($ProfileRawOutputPath)) {
    if ($Suite -notcontains 'profile-shutdown') {
        throw 'ProfileRawOutputPath is only valid with Suite profile-shutdown.'
    }
    if ([IO.Path]::GetExtension($ProfileRawOutputPath) -ine '.raw') {
        throw 'ProfileRawOutputPath must use a .raw extension.'
    }
    $resolvedProfileRawOutputPath = [IO.Path]::GetFullPath($ProfileRawOutputPath)
    $rawDirectory = [IO.Path]::GetDirectoryName($resolvedProfileRawOutputPath)
    if ([string]::IsNullOrWhiteSpace($rawDirectory)) {
        throw 'ProfileRawOutputPath must have a parent directory.'
    }
    New-Item -ItemType Directory -Path $rawDirectory -Force | Out-Null
    if ((Test-Path -LiteralPath $resolvedProfileRawOutputPath) -or
        (Test-Path -LiteralPath $resolvedProfileRawOutputPath -PathType Container)) {
        throw "Refusing to overwrite existing Profiler raw output: $resolvedProfileRawOutputPath"
    }
}
if ($Suite -contains 'profile-shutdown') {
    $profileArguments = @(
        '--live-playerloop-profile-self-test',
        "--live-profile-scale=$ProfileScale",
        "--live-profile-frames=$ProfileFrames",
        "--live-profile-target-fps=$ProfileTargetFps",
        "--profile-sensor-scan-workers=$ProfileSensorScanWorkers"
    )
    if ($ProfileTerrainId) {
        $profileArguments += "--profile-terrain-id=$ProfileTerrainId"
    }
    if ($ProfileScenario -eq 'technology-tree-user-scale') {
        $profileArguments += '--live-profile-technology-tree'
    }
    elseif ($ProfileScenario -eq 'technology-tree-active-combat') {
        $profileArguments += '--live-profile-tech-tree-active-combat'
    }
    if ($ProfileTechnologyResearchPanel -eq 'open') {
        $profileArguments += '--live-profile-tech-tree-panel-open'
    }
    if ($resolvedProfileRawOutputPath) {
        $profileArguments += '--profile-raw-file=' + (Quote-ProcessArgument $resolvedProfileRawOutputPath)
    }
    $testDefinitions['profile-shutdown'].Argument = $profileArguments -join ' '
}

if ($Suite -contains 'logistics-map-performance') {
    $testDefinitions['logistics-map-performance'].Argument += " --logistics-profile-repetitions=$LogisticsProfileRepetitions --logistics-profile-warmup=$LogisticsProfileWarmupSeconds --logistics-profile-seconds=$LogisticsProfileMeasuredSeconds"
}

foreach ($suiteName in $Suite) {
    $definition = $testDefinitions[$suiteName]
    $suiteArgument = $definition.Argument
    if ($resolvedTechnologyScenarioPackagePath) {
        $suiteArgument += ' --technology-scenario-package ' + (Quote-ProcessArgument $resolvedTechnologyScenarioPackagePath)
    }
    if ($resolvedTerrainMapPackagePath) {
        $suiteArgument += ' --terrain-map-package ' + (Quote-ProcessArgument $resolvedTerrainMapPackagePath)
    }
    $runId = '{0}-{1}-{2}' -f (Get-Date -Format 'yyyyMMdd-HHmmss'), $suiteName, ([Guid]::NewGuid().ToString('N').Substring(0, 8))
    $logPath = Join-Path $LogDirectory "$runId.log"
    if (Test-Path -LiteralPath $logPath) {
        throw "Refusing to overwrite an existing headless test log: $logPath"
    }

    $arguments = @(
        '-batchmode',
        '-nographics',
        '-job-worker-count',
        '1',
        $suiteArgument,
        '-logFile',
        (Quote-ProcessArgument $logPath)
    ) -join ' '

    Write-Host "Running $suiteName with -batchmode -nographics and suspended startup affinity 0x1; log: $logPath"
    $processInfo = $null
    $suiteTimer = $null
    $lastObservedAffinity = $null
    $lastWaitResult = $null
    $exitObservedByNativeHandle = $false
    $resourceSampleCount = 0
    $sampledPeakWorkingSetBytes = [long]0
    $sampledPeakPrivateBytes = [long]0
    $sampledPeakThreadCount = 0
    $lastSampledCpuSeconds = $null
    $resourceSampleIntervalSeconds = 0.5
    $nextResourceSampleSeconds = 0.0
    try {
        Assert-LunaHeavyWorkAllowed -Force
        $processInfo = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob($resolvedPlayer, $arguments, $repositoryRoot, 1)
        $initialAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
        if ($initialAffinity -ne 1) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
            throw "Player did not inherit required startup affinity 0x1 (actual 0x$('{0:X}' -f $initialAffinity)). Log: $logPath"
        }

        $suiteTimer = [Diagnostics.Stopwatch]::StartNew()
        $exited = $false
        $nextHeartbeatSeconds = 5
        while ($suiteTimer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
            Assert-LunaHeavyWorkAllowed -IgnoreProcessId @($processInfo.processId)
            $waitResult = [Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 0)
            $lastWaitResult = $waitResult
            if ($waitResult -eq 0) {
                $exited = $true
                $exitObservedByNativeHandle = $true
                break
            }
            if ($waitResult -ne 258) {
                throw "WaitForSingleObject failed with result $waitResult. Log: $logPath"
            }

            try {
                $currentAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
            }
            catch {
                $affinityReadError = $_.Exception.Message
                $waitAfterAffinityRead = [Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 0)
                $lastWaitResult = $waitAfterAffinityRead
                if ($waitAfterAffinityRead -eq 0) {
                    $exited = $true
                    $exitObservedByNativeHandle = $true
                    break
                }
                throw "Could not audit the live Player affinity (native wait=$waitAfterAffinityRead): $affinityReadError. Log: $logPath"
            }
            $lastObservedAffinity = $currentAffinity
            if ($currentAffinity -ne 1) {
                [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
                [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
                throw "Player affinity changed from 0x1 to 0x$('{0:X}' -f $currentAffinity); the test was stopped. Log: $logPath"
            }
            if ($suiteTimer.Elapsed.TotalSeconds -ge $nextResourceSampleSeconds) {
                try {
                    $observedPlayer = Get-Process -Id $processInfo.processId -ErrorAction Stop
                    $observedPlayer.Refresh()
                    $workingSetBytes = [long]$observedPlayer.WorkingSet64
                    $privateBytes = [long]$observedPlayer.PrivateMemorySize64
                    $threadCount = $observedPlayer.Threads.Count
                    if ($workingSetBytes -gt $sampledPeakWorkingSetBytes) {
                        $sampledPeakWorkingSetBytes = $workingSetBytes
                    }
                    if ($privateBytes -gt $sampledPeakPrivateBytes) {
                        $sampledPeakPrivateBytes = $privateBytes
                    }
                    if ($threadCount -gt $sampledPeakThreadCount) {
                        $sampledPeakThreadCount = $threadCount
                    }
                    $lastSampledCpuSeconds = $observedPlayer.TotalProcessorTime.TotalSeconds
                    $resourceSampleCount++
                }
                catch {
                    # Resource sampling is diagnostic only; a sampling miss must not
                    # turn a valid test into a failure or be represented as zero.
                }
                $nextResourceSampleSeconds = $suiteTimer.Elapsed.TotalSeconds + $resourceSampleIntervalSeconds
            }
            $waitResult = [Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 100)
            $lastWaitResult = $waitResult
            if ($suiteTimer.Elapsed.TotalSeconds -ge $nextHeartbeatSeconds) {
                Write-Host ("Player heartbeat: suite={0}; pid={1}; elapsed={2:N1}s; affinity=0x{3:X}; wait={4}" -f $suiteName, $processInfo.processId, $suiteTimer.Elapsed.TotalSeconds, $currentAffinity, $waitResult)
                $nextHeartbeatSeconds += 5
            }
            if ($waitResult -eq 0) {
                $exited = $true
                $exitObservedByNativeHandle = $true
                break
            }
            if ($waitResult -ne 258) {
                throw "WaitForSingleObject failed with result $waitResult. Log: $logPath"
            }
        }
        if (-not $exited) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
            $timeoutCleanup = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
            if ($timeoutCleanup -ne 0) {
                throw "Timed-out headless suite '$suiteName' job did not stop within 5 seconds (wait=$timeoutCleanup). Log: $logPath"
            }
            throw "Headless suite '$suiteName' exceeded $TimeoutSeconds seconds; its own Player process was stopped. Log: $logPath"
        }
        $jobWaitResult = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
        if ($jobWaitResult -ne 0) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
            $jobCleanupWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
            throw "Headless Player exited but its process job remained active (wait=$jobWaitResult; cleanup=$jobCleanupWait). The job was terminated; this suite is not a pass. Log: $logPath"
        }
        $exitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($processInfo.hProcess)
        if ($exitCode -ne 0) {
            throw "Headless suite '$suiteName' failed with exit code $exitCode. Log: $logPath"
        }
    }
    catch {
        $elapsed = if ($suiteTimer) { $suiteTimer.Elapsed.TotalSeconds } else { 0.0 }
        $affinityText = if ($null -eq $lastObservedAffinity) { 'not-sampled' } else { '0x{0:X}' -f $lastObservedAffinity }
        $waitText = if ($null -eq $lastWaitResult) { 'not-sampled' } else { [string]$lastWaitResult }
        Write-Host ("Player supervision exception: suite={0}; elapsed={1:N1}s; affinity={2}; lastWait={3}; exception={4}" -f $suiteName, $elapsed, $affinityText, $waitText, $_.Exception.ToString())
        throw
    }
    finally {
        if ($processInfo) {
            $cleanupWaitResult = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 0)
            Write-Host ("Player cleanup state: suite={0}; pid={1}; jobCleanupWait={2}; affinity=0x1" -f $suiteName, $processInfo.processId, $cleanupWaitResult)
            if ($cleanupWaitResult -eq 258) {
                if ($exitObservedByNativeHandle) {
                    [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
                    $jobCleanupWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
                    throw "The native Player handle was signaled but its job was not empty (cleanup=$jobCleanupWait); its own job was terminated, and the suite is not a verified pass. Log: $logPath"
                }
                try {
                    [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
                    $terminateWaitResult = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
                    if ($terminateWaitResult -ne 0) {
                        throw "Termination did not empty the dedicated Player job within 5 seconds (wait=$terminateWaitResult)."
                    }
                }
                catch {
                    $postTerminateWaitResult = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
                    Write-Host ("Player cleanup termination diagnostic: suite={0}; pid={1}; waitAfterAttempt={2}; exception={3}" -f $suiteName, $processInfo.processId, $postTerminateWaitResult, $_.Exception.ToString())
                    if ($postTerminateWaitResult -ne 0) {
                        throw
                    }
                    Write-Warning "The dedicated Player job emptied during the termination race; the primary suite result is retained."
                }
            }
            elseif ($cleanupWaitResult -ne 0) {
                throw "Could not inspect the dedicated Player during cleanup (wait=$cleanupWaitResult)."
            }
            [Round55.ProcessControl.NativeProcess]::Close($processInfo.hThread)
            [Round55.ProcessControl.NativeProcess]::Close($processInfo.hProcess)
            [Round55.ProcessControl.NativeProcess]::Close($processInfo.hJob)
        }
    }

    if ($resourceSampleCount -gt 0) {
        Write-Host ("PLAYER RESOURCE SAMPLE: samples={0}; intervalSeconds={1:0.###}; sampledPeakWorkingSetMiB={2:0.##}; sampledPeakPrivateMiB={3:0.##}; sampledPeakThreads={4}; lastSampledCpuSeconds={5:0.###}; affinity=0x1" -f $resourceSampleCount, $resourceSampleIntervalSeconds, ($sampledPeakWorkingSetBytes / 1MB), ($sampledPeakPrivateBytes / 1MB), $sampledPeakThreadCount, $lastSampledCpuSeconds)
    }
    else {
        Write-Host ("PLAYER RESOURCE SAMPLE: unavailable; no external samples were obtained; affinity=0x1")
    }

    if (-not (Test-Path -LiteralPath $logPath -PathType Leaf)) {
        throw "Headless suite '$suiteName' produced no Unity log: $logPath"
    }
    $logText = Get-Content -Raw -LiteralPath $logPath
    if ($logText -notmatch 'NullGfxDevice') {
        throw "Headless suite '$suiteName' did not confirm NullGfxDevice. Treat it as NOT RUN; log: $logPath"
    }
    if ($logText -notmatch [regex]::Escape($definition.Marker)) {
        throw "Headless suite '$suiteName' lacks its success marker '$($definition.Marker)'. Log: $logPath"
    }
    if ($suiteName -eq 'profile-shutdown' -and $resolvedProfileRawOutputPath) {
        $rawFile = Get-Item -LiteralPath $resolvedProfileRawOutputPath -ErrorAction Stop
        if ($rawFile.Length -le 0) {
            throw "Profiler raw capture is empty: $resolvedProfileRawOutputPath"
        }
        Write-Host ("PROFILER RAW CAPTURE: path={0}; bytes={1}; sha256={2}" -f $rawFile.FullName, $rawFile.Length, (Get-FileHash -LiteralPath $rawFile.FullName -Algorithm SHA256).Hash)
    }
    Write-Host "PASS $suiteName (NullGfxDevice, exit 0): $logPath"
}
