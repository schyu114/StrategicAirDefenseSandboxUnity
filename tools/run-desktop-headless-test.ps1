[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Arguments,

    [Parameter(Mandatory = $true)]
    [string]$LogPath,

    [string]$ApplicationAssemblyPath,

    [ValidateRange(1, 3600)]
    [int]$TimeoutSeconds = 600,

    [ValidateRange(1, 1)]
    [int]$DotnetProcessorCount = 1
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force

# This runner must never turn a typo into Application.Run(new Form1()). Program.Main
# launches the normal window for unknown arguments, so require a known early-return
# diagnostic entry point before creating any child process.
$headlessEntryPoints = @(
    '--irst-self-test',
    '--custom-aircraft-loadouts-self-test',
    '--desktop-presentation-self-test',
    '--budget-scenario-authoring-self-test',
    '--area-patrol-esm-self-test',
    '--airport-approach-self-test',
    '--technology-research-gate-self-test',
    '--technology-air-logistics-self-test',
    '--terrain-authoring-self-test',
    '--terrain-map-document-self-test',
    '--budget-technology-self-test',
    '--logistics-aim9l-self-test',
    '--logistics-aim120d-self-test',
    '--logistics-agm65b-self-test',
    '--logistics-agm65f-self-test',
    '--logistics-aim7f-self-test',
    '--logistics-agm65h-self-test',
    '--logistics-agm65d-self-test',
    '--logistics-agm114l5-self-test',
    '--logistics-agm114k2-self-test',
    '--logistics-agm114n5-self-test',
    '--logistics-f92-stinger-self-test',
    '--mixed-command-group-logistics-self-test',
    '--self-test',
    '--helicopter-logistics-self-test',
    '--extended-core-self-test',
    '--multi-association-self-test',
    '--multi-association-remaining-stress-self-test',
    '--multi-association-intercept-self-test',
    '--multi-association-stress-self-test',
    '--aircraft-intercept-self-test',
    '--gbu54-guidance-self-test',
    '--fa18e-transonic-drag-sweep-diagnostic',
    '--minuteman-stage-profile-diagnostic',
    '--terrain-crash-lifecycle-self-test',
    '--invalid-public-input-self-test',
    '--strategic-ballistic-public-data-self-test',
    '--simulation-random-persistence-self-test',
    '--performance-self-test',
    '--sensor-scan-profile-self-test',
    '--scheduled-sensor-scan-profile-self-test',
    '--direct-flight-performance-self-test',
    '--long-direct-flight-input-replay-self-test',
    '--price-profile-multi-package-isolation-self-test',
    '--scenario-package-clean-root-closure-self-test'
)
$argumentTokens = [regex]::Split($Arguments.Trim(), '\s+')
$firstArgument = $argumentTokens[0]
if ([string]::IsNullOrWhiteSpace($firstArgument) -or $headlessEntryPoints -notcontains $firstArgument) {
    throw "Refusing to launch the desktop app without a recognized no-window test entry point. First argument must be one of: $($headlessEntryPoints -join ', ')."
}

$affinityMask = [IntPtr]((1 -shl $DotnetProcessorCount) - 1)
$currentProcess = Get-Process -Id $PID
$currentProcess.ProcessorAffinity = $affinityMask
if ($currentProcess.ProcessorAffinity.ToInt64() -ne $affinityMask.ToInt64()) {
    throw "The desktop headless test runner could not confirm its $DotnetProcessorCount-core affinity mask."
}

# Keep the runtime processor count, runner, and all child processes constrained to one
# logical processor. This runner must not expose a higher worker ceiling than its job.
$previousProcessorCount = $env:DOTNET_PROCESSOR_COUNT
$env:DOTNET_PROCESSOR_COUNT = [string]$DotnetProcessorCount

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$processControlSource = Join-Path $repositoryRoot 'tools\StrictProcessJob.cs'
if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath $processControlSource)
}

$applicationDll = if ([string]::IsNullOrWhiteSpace($ApplicationAssemblyPath)) {
    $desktopOutputDirectory = Join-Path $repositoryRoot 'StrategicAirDefenseSandbox\bin\Release\net10.0-windows'
    if (-not (Test-Path -LiteralPath $desktopOutputDirectory -PathType Container)) {
        throw "The default Desktop output directory is missing: $desktopOutputDirectory"
    }

    $assemblyCandidates = @(
        foreach ($runtimeConfig in Get-ChildItem -LiteralPath $desktopOutputDirectory -Filter '*.runtimeconfig.json' -File) {
            $runtimeConfigSuffix = '.runtimeconfig.json'
            $assemblyPath = $runtimeConfig.FullName.Substring(0, $runtimeConfig.FullName.Length - $runtimeConfigSuffix.Length) + '.dll'
            if (Test-Path -LiteralPath $assemblyPath -PathType Leaf) {
                $assemblyPath
            }
        }
    )
    if ($assemblyCandidates.Count -ne 1) {
        throw "Expected one Desktop app DLL paired with a runtimeconfig file in $desktopOutputDirectory; found $($assemblyCandidates.Count). Pass -ApplicationAssemblyPath explicitly if this output is intentional."
    }
    $assemblyCandidates[0]
}
elseif ([IO.Path]::IsPathRooted($ApplicationAssemblyPath)) {
    [IO.Path]::GetFullPath($ApplicationAssemblyPath)
}
else {
    [IO.Path]::GetFullPath((Join-Path $repositoryRoot $ApplicationAssemblyPath))
}
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
$commandProcessor = Join-Path $env:WINDIR 'System32\cmd.exe'
if (-not (Test-Path -LiteralPath $applicationDll -PathType Leaf)) {
    throw "The current Desktop application assembly is missing: $applicationDll"
}
if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    throw "The .NET host is missing: $dotnet"
}

$resolvedLogPath = if ([IO.Path]::IsPathRooted($LogPath)) {
    [IO.Path]::GetFullPath($LogPath)
}
else {
    [IO.Path]::GetFullPath((Join-Path $repositoryRoot $LogPath))
}
$logDirectory = Split-Path -Parent $resolvedLogPath
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null

$redirectedCommand = 'chcp 65001 >nul & "' + $dotnet + '" "' + $applicationDll + '" ' + $Arguments + ' > "' + $resolvedLogPath + '" 2>&1'
$commandArguments = '/d /s /c "' + $redirectedCommand + '"'
$processInfo = $null
$jobEmpty = $false

try {
    Assert-LunaHeavyWorkAllowed -Force
    $processInfo = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob(
        $commandProcessor,
        $commandArguments,
        $repositoryRoot,
        [System.UInt64]$affinityMask.ToInt64())

    $actualAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
    if ($actualAffinity -ne [System.UInt64]$affinityMask.ToInt64()) {
        throw "Desktop test affinity mismatch: expected 0x$('{0:X}' -f $affinityMask.ToInt64()), received 0x$('{0:X}' -f $actualAffinity)."
    }

    $waitResult = Wait-LunaGuardedProcess -ProcessInfo $processInfo -TimeoutSeconds $TimeoutSeconds
    if ($waitResult -eq 258) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1) | Out-Null
        [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) | Out-Null
        $jobEmpty = $true
        throw "Desktop test exceeded its $TimeoutSeconds-second bound: $Arguments"
    }
    if ($waitResult -ne 0) {
        throw "Desktop test wait returned unexpected status $waitResult."
    }

    $jobEmpty = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) -eq 0
    $exitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($processInfo.hProcess)
    if (-not $jobEmpty) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1) | Out-Null
        [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) | Out-Null
        throw 'The desktop test Job Object did not empty after the parent process exited.'
    }
    if ($exitCode -ne 0) {
        $failureOutput = Get-Content -LiteralPath $resolvedLogPath -Encoding UTF8 -Tail 80 -ErrorAction SilentlyContinue
        throw "Desktop test failed with exit=${exitCode}: $Arguments`n$failureOutput"
    }

    Write-Output ("DESKTOP HEADLESS TEST PASSED: args={0}; affinity=0x{1:X}; log={2}" -f $Arguments, $actualAffinity, $resolvedLogPath)
}
finally {
    if ($null -ne $processInfo) {
        if (-not $jobEmpty) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1) | Out-Null
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) | Out-Null
        }
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hThread)
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hProcess)
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hJob)
    }

    if ($null -eq $previousProcessorCount) {
        Remove-Item Env:\DOTNET_PROCESSOR_COUNT -ErrorAction SilentlyContinue
    }
    else {
        $env:DOTNET_PROCESSOR_COUNT = $previousProcessorCount
    }
}
