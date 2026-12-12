[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $RawPath,

    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory,

    [string] $UnityEditorPath,

    [ValidateRange(30, 7200)]
    [int] $TimeoutSeconds = 1800
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force
$currentProcess = Get-Process -Id $PID
$currentProcess.ProcessorAffinity = [IntPtr]1
if ($currentProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The Profiler raw audit runner could not confirm its single-core affinity mask 0x1.'
}
$env:DOTNET_PROCESSOR_COUNT = '1'

$resolvedRaw = Get-Item -LiteralPath $RawPath -ErrorAction Stop
if ($resolvedRaw.PSIsContainer -or
    ($resolvedRaw.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or
    [IO.Path]::GetExtension($resolvedRaw.FullName) -ine '.raw' -or
    $resolvedRaw.Length -le 0) {
    throw 'RawPath must identify a non-empty regular .raw file, not a directory or reparse point.'
}
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'StrategicAirDefenseSandboxUnity'
$projectVersionFile = Join-Path $project 'ProjectSettings\ProjectVersion.txt'
$versionLine = Get-Content -LiteralPath $projectVersionFile |
    Where-Object { $_ -match '^m_EditorVersion:\s*' } |
    Select-Object -First 1
if (-not $versionLine) {
    throw 'Unity Editor version is missing from ProjectSettings/ProjectVersion.txt.'
}
$editorVersion = ($versionLine -replace '^m_EditorVersion:\s*', '').Trim()
if (-not $UnityEditorPath) {
    $programFiles = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles)
    $UnityEditorPath = Join-Path $programFiles "Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
}
$resolvedEditor = (Resolve-Path -LiteralPath $UnityEditorPath -ErrorAction Stop).Path
if ([IO.Path]::GetFileName($resolvedEditor) -ine 'Unity.exe') {
    throw "UnityEditorPath must name the version-matched Unity.exe: $resolvedEditor"
}
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) {
    throw 'A Unity Editor process is already running. The audit will not open or contend with an existing editor session.'
}

$resolvedOutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $resolvedOutputDirectory -Force | Out-Null
$stem = [IO.Path]::GetFileNameWithoutExtension($resolvedRaw.Name)
$frameCsv = Join-Path $resolvedOutputDirectory "$stem.frames.csv"
$timingCsv = Join-Path $resolvedOutputDirectory "$stem.timing.csv"
$summaryPath = Join-Path $resolvedOutputDirectory "$stem.summary.txt"
$editorLog = Join-Path $resolvedOutputDirectory "$stem.editor.log"
foreach ($outputPath in @($frameCsv, $timingCsv, $summaryPath, $editorLog)) {
    if (Test-Path -LiteralPath $outputPath) {
        throw "Refusing to overwrite an existing Profiler audit output: $outputPath"
    }
}

if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'StrictProcessJob.cs'))
}
function Quote-UnityArgument([string] $Value) {
    return '"' + $Value.Replace('"', '\"') + '"'
}

$arguments = @(
    '-batchmode',
    '-nographics',
    '-quit',
    '-projectPath', (Quote-UnityArgument $project),
    '-executeMethod', 'StrategicAirDefenseSandbox.Unity.Editor.ProfilerRawAudit.Analyze',
    '-profileInput', (Quote-UnityArgument $resolvedRaw.FullName),
    '-profileCsvOutput', (Quote-UnityArgument $frameCsv),
    '-profileSummaryOutput', (Quote-UnityArgument $summaryPath),
    '-profileTimingOutput', (Quote-UnityArgument $timingCsv),
    '-logFile', (Quote-UnityArgument $editorLog)
) -join ' '

Write-Host "Auditing Unity Profiler raw data with hidden Unity $editorVersion Editor; affinity=0x1; no callstack capture; raw=$($resolvedRaw.FullName)"
$editorProcess = $null
$timer = $null
$exitObserved = $false
try {
    Assert-LunaHeavyWorkAllowed -Force
    $editorProcess = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob($resolvedEditor, $arguments, $project, 1)
    $actualAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($editorProcess.hProcess)
    if ($actualAffinity -ne 1) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($editorProcess.hJob, 1)
        [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 5000) | Out-Null
        throw "Unity Profiler audit process did not inherit required affinity 0x1 (actual 0x$('{0:X}' -f $actualAffinity))."
    }
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $nextHeartbeatSeconds = 30
    $nextGuardCheckSeconds = 15
    while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        $actualAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($editorProcess.hProcess)
        if ($actualAffinity -ne 1) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($editorProcess.hJob, 1)
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 5000) | Out-Null
            throw "Unity Profiler audit affinity changed to 0x$('{0:X}' -f $actualAffinity); its isolated job was terminated."
        }
        if ($timer.Elapsed.TotalSeconds -ge $nextGuardCheckSeconds) {
            $jobPids = [int[]][Round55.ProcessControl.NativeProcess]::GetJobProcessIds($editorProcess.hJob)
            if ($jobPids.Length -eq 0 -or $jobPids -notcontains [int]$editorProcess.processId) {
                throw 'The isolated Unity Profiler audit process identity could not be verified.'
            }
            Assert-LunaHeavyWorkAllowed -IgnoreProcessId $jobPids
            $nextGuardCheckSeconds = $timer.Elapsed.TotalSeconds + 15
        }
        $wait = [Round55.ProcessControl.NativeProcess]::WaitForSingleObject($editorProcess.hProcess, 1000)
        if ($wait -eq 0) {
            $exitObserved = $true
            break
        }
        if ($wait -ne 258) {
            throw "Could not wait for the isolated Unity Profiler audit process (wait=$wait)."
        }
        if ($timer.Elapsed.TotalSeconds -ge $nextHeartbeatSeconds) {
            Write-Host ("Profiler raw audit heartbeat: pid={0}; elapsed={1:N0}s; affinity=0x1" -f $editorProcess.processId, $timer.Elapsed.TotalSeconds)
            $nextHeartbeatSeconds += 30
        }
    }
    if (-not $exitObserved) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($editorProcess.hJob, 1)
        $cleanup = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 5000)
        throw "Unity Profiler raw audit exceeded $TimeoutSeconds seconds; its isolated job was terminated (wait=$cleanup)."
    }
    $jobWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 5000)
    if ($jobWait -ne 0) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($editorProcess.hJob, 1)
        $cleanup = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 5000)
        throw "Unity Editor exited while child processes remained (wait=$jobWait; cleanup=$cleanup); audit is not verified."
    }
    $exitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($editorProcess.hProcess)
    if ($exitCode -ne 0) {
        throw "Unity Profiler raw audit failed with exit code $exitCode; see $editorLog"
    }
}
finally {
    if ($editorProcess) {
        $cleanupWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 0)
        if ($cleanupWait -eq 258) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($editorProcess.hJob, 1)
            $cleanupWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($editorProcess.hJob, 5000)
        }
        [Round55.ProcessControl.NativeProcess]::Close($editorProcess.hThread)
        [Round55.ProcessControl.NativeProcess]::Close($editorProcess.hProcess)
        [Round55.ProcessControl.NativeProcess]::Close($editorProcess.hJob)
        if ($cleanupWait -ne 0) {
            throw "Unity Profiler audit job did not fully stop (wait=$cleanupWait)."
        }
    }
}

if (-not (Test-Path -LiteralPath $editorLog -PathType Leaf) -or
    -not (Test-Path -LiteralPath $summaryPath -PathType Leaf) -or
    -not (Test-Path -LiteralPath $frameCsv -PathType Leaf) -or
    -not (Test-Path -LiteralPath $timingCsv -PathType Leaf)) {
    throw 'Unity Profiler raw audit did not produce all required log, summary and CSV outputs.'
}
$summaryText = Get-Content -Raw -LiteralPath $summaryPath
if ($summaryText -notmatch 'UNITY PROFILER RAW AUDIT PASSED') {
    throw "Profiler raw audit summary lacks its success marker: $summaryPath"
}
if ((Get-Item -LiteralPath $frameCsv).Length -le 0 -or (Get-Item -LiteralPath $timingCsv).Length -le 0) {
    throw 'Unity Profiler raw audit produced an empty frame or timing CSV.'
}
Write-Host "PASS Unity Profiler raw audit; elapsedSeconds=$('{0:N1}' -f $timer.Elapsed.TotalSeconds); affinity=0x1; summary=$summaryPath"
Write-Host $summaryText
