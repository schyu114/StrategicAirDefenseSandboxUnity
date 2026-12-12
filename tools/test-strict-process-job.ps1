[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
$currentProcess = Get-Process -Id $PID
$currentProcess.ProcessorAffinity = [IntPtr]1
if ($currentProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The strict process-job test could not confirm its single-core affinity mask 0x1.'
}
$env:DOTNET_PROCESSOR_COUNT = '1'
Assert-LunaHeavyWorkAllowed -Force

$processControlSource = Join-Path $PSScriptRoot 'StrictProcessJob.cs'
if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath $processControlSource)
}

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$commandProcessor = Join-Path $env:WINDIR 'System32\cmd.exe'
$processInfo = $null
$jobEmpty = $false
try {
    $processInfo = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob(
        $commandProcessor,
        '/c timeout /t 3 /nobreak >nul',
        $repositoryRoot,
        1)

    $affinityMask = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
    $jobProcessIds = [int[]][Round55.ProcessControl.NativeProcess]::GetJobProcessIds($processInfo.hJob)
    if ($jobProcessIds.Length -eq 0 -or $jobProcessIds -notcontains [int]$processInfo.processId) {
        throw 'The isolated job did not return its verified root process ID.'
    }
    $childProcessId = 0
    $childSearch = [Diagnostics.Stopwatch]::StartNew()
    while ($childProcessId -eq 0 -and $childSearch.ElapsedMilliseconds -lt 1000) {
        $childProcess = Get-CimInstance Win32_Process -Filter "ParentProcessId=$($processInfo.processId)" |
            Select-Object -First 1
        if ($childProcess) { $childProcessId = [int]$childProcess.ProcessId }
        else { Start-Sleep -Milliseconds 50 }
    }
    $jobProcessIds = [int[]][Round55.ProcessControl.NativeProcess]::GetJobProcessIds($processInfo.hJob)
    if ($childProcessId -eq 0 -or $jobProcessIds -notcontains $childProcessId) {
        throw 'A hidden child process was not retained in the caller-owned affinity job.'
    }
    $waitResult = Wait-LunaGuardedProcess -ProcessInfo $processInfo -TimeoutSeconds 10 -Verbose
    $jobWaitResult = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
    $jobEmpty = $jobWaitResult -eq 0
    $exitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($processInfo.hProcess)
    $activeProcesses = [Round55.ProcessControl.NativeProcess]::GetActiveProcessCount($processInfo.hJob)

    Write-Output ('PowerShell {0}; affinity 0x{1:X}; root {2}; child {3}; job PIDs [{4}]; process wait {5}; job empty {6}; exit {7}; active {8}' -f `
        $PSVersionTable.PSVersion, $affinityMask, $processInfo.processId, $childProcessId,
        ($jobProcessIds -join ','), $waitResult, $jobEmpty, $exitCode, $activeProcesses)

    if ($affinityMask -ne 1 -or $waitResult -ne 0 -or -not $jobEmpty -or $exitCode -ne 0 -or $activeProcesses -ne 0) {
        throw 'The strict process-job smoke test did not meet all affinity, exit and cleanup assertions.'
    }

    Write-Output 'STRICT PROCESS-JOB SMOKE TEST PASSED'
}
finally {
    if ($null -ne $processInfo) {
        if (-not $jobEmpty) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1) | Out-Null
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
        }
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hThread)
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hProcess)
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hJob)
    }
}
