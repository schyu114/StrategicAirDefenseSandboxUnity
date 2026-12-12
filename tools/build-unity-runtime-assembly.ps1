[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $PlayerManagedDirectory,

    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory,

    [Parameter(Mandatory = $true)]
    [string] $LogPath,

    [string] $CoreAssemblyPath,

    [ValidateRange(30, 1800)]
    [int] $TimeoutSeconds = 300
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force
$runnerProcess = Get-Process -Id $PID
$runnerProcess.ProcessorAffinity = [IntPtr]1
if ($runnerProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The Unity Runtime compiler could not confirm its own single-core affinity mask 0x1.'
}
$env:DOTNET_PROCESSOR_COUNT = '1'

$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$buildRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'build')).TrimEnd('\') + '\'
$artifactRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'artifacts')).TrimEnd('\') + '\'
$outputRoot = [IO.Path]::GetFullPath($OutputDirectory)
$resolvedLogPath = [IO.Path]::GetFullPath($LogPath)
if (-not $outputRoot.StartsWith($buildRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "OutputDirectory must be a new isolated child of $buildRoot"
}
if (-not $resolvedLogPath.StartsWith($artifactRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "LogPath must be inside $artifactRoot"
}
if (Test-Path -LiteralPath $outputRoot) {
    throw "Refusing to reuse existing Unity Runtime output: $outputRoot"
}
if (Test-Path -LiteralPath $resolvedLogPath) {
    throw "Refusing to overwrite existing build log: $resolvedLogPath"
}

$managedRoot = (Resolve-Path -LiteralPath $PlayerManagedDirectory -ErrorAction Stop).Path
$inputSystemAssembly = Join-Path $managedRoot 'Unity.InputSystem.dll'
if (-not (Test-Path -LiteralPath $inputSystemAssembly -PathType Leaf)) {
    throw "The exact Player Input System assembly is missing: $inputSystemAssembly"
}
$coreAssembly = ''
if (-not [string]::IsNullOrWhiteSpace($CoreAssemblyPath)) {
    $coreAssembly = (Resolve-Path -LiteralPath $CoreAssemblyPath -ErrorAction Stop).Path
}

$unityProject = Join-Path $repositoryRoot 'StrategicAirDefenseSandboxUnity'
$projectPath = Join-Path $unityProject 'Assembly-CSharp.csproj'
$unityTargets = Join-Path $PSScriptRoot 'UnityRuntimeReference.targets'
$projectVersion = Get-Content -LiteralPath (Join-Path $unityProject 'ProjectSettings\ProjectVersion.txt') |
    Where-Object { $_ -match '^m_EditorVersion:\s*' } |
    Select-Object -First 1
if (-not $projectVersion) {
    throw 'Unity editor version is missing from ProjectSettings/ProjectVersion.txt.'
}
$editorVersion = ($projectVersion -replace '^m_EditorVersion:\s*', '').Trim()
$unityData = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles)) "Unity\Hub\Editor\$editorVersion\Editor\Data"
$frameworkPath = Join-Path $unityData 'MonoBleedingEdge\lib\mono\4.7.1-api'
$frameworkRoot = Join-Path $unityData 'MonoBleedingEdge\lib\mono\xbuild-frameworks'
if ((-not (Test-Path -LiteralPath $projectPath -PathType Leaf)) -or
    (-not (Test-Path -LiteralPath $unityTargets -PathType Leaf)) -or
    (-not (Test-Path -LiteralPath $frameworkPath -PathType Container)) -or
    (-not (Test-Path -LiteralPath $frameworkRoot -PathType Container))) {
    throw "Unity Runtime compiler prerequisites are incomplete for Unity $editorVersion."
}

$dotnetPath = (Get-Command dotnet.exe -ErrorAction Stop).Source
$assemblyOutput = Join-Path $outputRoot 'bin'
$intermediateOutput = Join-Path $outputRoot 'obj'
$absoluteLogPath = $resolvedLogPath
function Quote-ProcessArgument([string] $Value) {
    $escapedValue = [Regex]::Replace($Value, '(\\*)(")', '$1$1\"')
    $escapedValue = [Regex]::Replace($escapedValue, '(\\+)$', '$1$1')
    return '"' + $escapedValue + '"'
}
$buildArguments = @(
    'msbuild',
    (Quote-ProcessArgument $projectPath),
    '-target:Build',
    '-nologo',
    '-m:1',
    '-verbosity:minimal',
    "-property:Configuration=Release",
    "-property:Platform=AnyCPU",
    "-property:BuildProjectReferences=false",
    "-property:BuildInParallel=false",
    "-property:UseSharedCompilation=false",
    "-property:OutputPath=$(Quote-ProcessArgument ($assemblyOutput.TrimEnd('\') + '\'))",
    "-property:IntermediateOutputPath=$(Quote-ProcessArgument ($intermediateOutput.TrimEnd('\') + '\'))",
    "-property:TargetFrameworkRootPath=$(Quote-ProcessArgument ($frameworkRoot.TrimEnd('\') + '\'))",
    "-property:FrameworkPathOverride=$(Quote-ProcessArgument $frameworkPath)",
    "-property:UnityRuntimeInputSystemAssembly=$(Quote-ProcessArgument $inputSystemAssembly)",
    "-property:UnityRuntimeCoreAssembly=$(Quote-ProcessArgument $coreAssembly)",
    "-property:CustomAfterMicrosoftCommonTargets=$(Quote-ProcessArgument $unityTargets)",
    "-flp:LogFile=$(Quote-ProcessArgument $absoluteLogPath);Verbosity=normal"
)
$argumentLine = $buildArguments -join ' '

if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'StrictProcessJob.cs'))
}
[IO.Directory]::CreateDirectory($outputRoot) | Out-Null
[IO.Directory]::CreateDirectory((Split-Path -Parent $resolvedLogPath)) | Out-Null

$processInfo = $null
$timer = [Diagnostics.Stopwatch]::StartNew()
$completed = $false
try {
    Write-Host "Compiling Unity Runtime assembly from the existing project sources; Core override: $(if ($coreAssembly) { $coreAssembly } else { 'project plugin' }); output: $assemblyOutput"
    Assert-LunaHeavyWorkAllowed -Force
    $processInfo = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob($dotnetPath, $argumentLine, $repositoryRoot, 1)
    if ([Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess) -ne 1) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
        [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
        throw 'dotnet MSBuild did not inherit the required single-core affinity mask 0x1.'
    }
    while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        Assert-LunaHeavyWorkAllowed -IgnoreProcessId @($processInfo.processId)
        if ([Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 0) -eq 0) {
            $completed = $true
            break
        }
        $affinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
        if ($affinity -ne 1) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
            throw "dotnet MSBuild affinity changed to 0x$('{0:X}' -f $affinity); isolated job stopped."
        }
        [void][Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 100)
    }
    if (-not $completed) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
        $empty = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
        if ($empty -ne 0) {
            throw "Runtime compiler timed out and its isolated job did not empty (wait=$empty)."
        }
        throw "Unity Runtime compilation exceeded $TimeoutSeconds seconds."
    }
    if ([Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) -ne 0) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
        throw 'dotnet MSBuild exited but its isolated process job did not empty.'
    }
    $exitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($processInfo.hProcess)
}
finally {
    if ($processInfo) {
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hThread)
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hProcess)
        [Round55.ProcessControl.NativeProcess]::Close($processInfo.hJob)
    }
}

$assemblyPath = Join-Path $assemblyOutput 'Assembly-CSharp.dll'
if ($exitCode -ne 0 -or -not (Test-Path -LiteralPath $assemblyPath -PathType Leaf)) {
    throw "Unity Runtime assembly build failed (exit=$exitCode). Inspect log: $resolvedLogPath"
}
$assemblyHash = (Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash
$logText = Get-Content -Raw -LiteralPath $resolvedLogPath
if ($logText -match 'Build FAILED|\b[1-9][0-9]* Error\(s\)') {
    throw "Unity Runtime build log contains an error marker despite exit code ${exitCode}: $resolvedLogPath"
}
Write-Host "Unity Runtime assembly build passed; exit=$exitCode; elapsed=$([Math]::Round($timer.Elapsed.TotalSeconds, 2)) s; SHA-256=$assemblyHash; output=$assemblyPath; log=$resolvedLogPath"
