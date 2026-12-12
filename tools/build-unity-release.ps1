[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $OutputPath,

    [string] $UnityEditorPath,

    [string] $LogPath,

    [switch] $DevelopmentBuild
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force
$currentProcess = Get-Process -Id $PID
$currentProcess.ProcessorAffinity = [IntPtr]1
if ($currentProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The Unity build runner could not confirm its single-core affinity mask 0x1.'
}
$env:DOTNET_PROCESSOR_COUNT = '1'
$processControlSource = Join-Path $PSScriptRoot 'StrictProcessJob.cs'
if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath $processControlSource)
}
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$unityProject = Join-Path $repositoryRoot 'StrategicAirDefenseSandboxUnity'
$coreProject = Join-Path $repositoryRoot 'StrategicAirDefenseSandboxCore\StrategicAirDefenseSandboxCore.csproj'
$coreAssembly = Join-Path $repositoryRoot 'StrategicAirDefenseSandboxCore\bin\Release\netstandard2.1\StrategicAirDefenseSandboxCore.dll'
$pluginAssembly = Join-Path $unityProject 'Assets\Plugins\StrategicCore\StrategicAirDefenseSandboxCore.dll'
$buildEntry = 'StrategicAirDefenseSandbox.Unity.Editor.WindowsBuild.Build'

if (-not (Test-Path -LiteralPath $unityProject -PathType Container)) {
    throw "Unity project directory not found: $unityProject"
}

$projectVersionLine = Get-Content (Join-Path $unityProject 'ProjectSettings\ProjectVersion.txt') |
    Where-Object { $_ -match '^m_EditorVersion:\s*' } |
    Select-Object -First 1
if (-not $projectVersionLine) {
    throw 'Unity editor version is missing from ProjectSettings/ProjectVersion.txt.'
}
$editorVersion = ($projectVersionLine -replace '^m_EditorVersion:\s*', '').Trim()
if (-not $UnityEditorPath) {
    $programFiles = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles)
    $UnityEditorPath = Join-Path $programFiles "Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityEditorPath -PathType Leaf)) {
    throw "Unity $editorVersion editor was not found: $UnityEditorPath"
}

$artifactDirectory = Join-Path $repositoryRoot 'artifacts'
New-Item -ItemType Directory -Path $artifactDirectory -Force | Out-Null
$runId = Get-Date -Format 'yyyyMMdd-HHmmss'
$coreBuildLog = Join-Path $artifactDirectory "unity-release-core-build-$runId.log"
if (-not $LogPath) {
    $LogPath = Join-Path $artifactDirectory "unity-release-player-build-$runId.log"
}
if (-not [IO.Path]::IsPathRooted($LogPath)) {
    $LogPath = Join-Path $repositoryRoot $LogPath
}
$LogPath = [IO.Path]::GetFullPath($LogPath)
if ((Test-Path -LiteralPath $coreBuildLog) -or (Test-Path -LiteralPath $LogPath)) {
    throw 'Refusing to overwrite an existing build log.'
}

if (-not [IO.Path]::IsPathRooted($OutputPath)) {
    $OutputPath = Join-Path $repositoryRoot $OutputPath
}
$OutputPath = [IO.Path]::GetFullPath($OutputPath)
if (Test-Path -LiteralPath $OutputPath) {
    throw "Refusing to overwrite existing Player output: $OutputPath"
}
New-Item -ItemType Directory -Path (Split-Path -Parent $OutputPath) -Force | Out-Null

Write-Host "Building shared Core before Unity: $coreProject"
# Keep Core compilation in the same no-console, game-aware isolated-job policy.
$dotnetExecutable = (Get-Command dotnet.exe -ErrorAction Stop).Source
$coreCommand = '"' + $dotnetExecutable + '" build "' + $coreProject + '" -c Release --no-restore --no-incremental -m:1 /p:UseSharedCompilation=false /p:BuildInParallel=false > "' + $coreBuildLog + '" 2>&1'
$coreRun = $null
try {
    Assert-LunaHeavyWorkAllowed -Force
    $coreRun = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob(
        $env:ComSpec, ('/d /s /c "' + $coreCommand + '"'), $repositoryRoot, 1)
    $coreWait = Wait-LunaGuardedProcess -ProcessInfo $coreRun -TimeoutSeconds 600
    if ($coreWait -ne 0) { throw "Core build wait ended with status $coreWait. See $coreBuildLog" }
    $coreExitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($coreRun.hProcess)
    if ($coreExitCode -ne 0) { throw "Shared Core build failed with exit code $coreExitCode. See $coreBuildLog" }
}
finally {
    if ($coreRun) {
        if ([Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($coreRun.hJob, 0) -ne 0) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($coreRun.hJob, 1) | Out-Null
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($coreRun.hJob, 5000) | Out-Null
        }
        [Round55.ProcessControl.NativeProcess]::Close($coreRun.hThread)
        [Round55.ProcessControl.NativeProcess]::Close($coreRun.hProcess)
        [Round55.ProcessControl.NativeProcess]::Close($coreRun.hJob)
    }
}
Get-Content -LiteralPath $coreBuildLog | Write-Output
if (-not (Test-Path -LiteralPath $coreAssembly -PathType Leaf)) {
    throw "Shared Core output is missing: $coreAssembly"
}

Copy-Item -LiteralPath $coreAssembly -Destination $pluginAssembly -Force
# Prevent legacy/accidental duplicate core assembly at Plugins root from hijacking assembly references
$strayRootAssembly = Join-Path $unityProject 'Assets\Plugins\StrategicAirDefenseSandboxCore.dll'
if (Test-Path -LiteralPath $strayRootAssembly) {
    Remove-Item -LiteralPath $strayRootAssembly -Force -ErrorAction SilentlyContinue
    $strayMeta = "$strayRootAssembly.meta"
    if (Test-Path -LiteralPath $strayMeta) { Remove-Item -LiteralPath $strayMeta -Force -ErrorAction SilentlyContinue }
}
$coreHash = (Get-FileHash -LiteralPath $coreAssembly -Algorithm SHA256).Hash
$pluginHash = (Get-FileHash -LiteralPath $pluginAssembly -Algorithm SHA256).Hash
if ($coreHash -ne $pluginHash) {
    throw "Shared Core and Unity plugin hashes differ: $coreHash != $pluginHash"
}
Write-Host "Synchronized Core/plugin SHA-256: $coreHash"

function Quote-UnityArgument([string] $Value) {
    return '"' + $Value.Replace('"', '\"') + '"'
}

$arguments = @(
    '-batchmode',
    '-nographics',
    '-quit',
    '-projectPath', (Quote-UnityArgument $unityProject),
    '-buildTarget', 'StandaloneWindows64',
    '-executeMethod', $buildEntry,
    '-buildOutput', (Quote-UnityArgument $OutputPath),
    '-logFile', (Quote-UnityArgument ([IO.Path]::GetFullPath($LogPath)))
)
if ($DevelopmentBuild) {
    $arguments += '-developmentBuild'
}
$buildKind = if ($DevelopmentBuild) { 'Development' } else { 'Release' }
Write-Host "Building hidden Unity $editorVersion $buildKind Player: $OutputPath"
$unityCommandLine = $arguments -join ' '
$unityProcess = $null
try {
    Assert-LunaHeavyWorkAllowed -Force
    $unityProcess = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob(
        $UnityEditorPath, $unityCommandLine, $unityProject, 1)
    $buildTimer = [Diagnostics.Stopwatch]::StartNew()
    $nextHeartbeatSeconds = 30
    while ($true) {
        Assert-LunaHeavyWorkAllowed -IgnoreProcessId @($unityProcess.processId)
        $waitResult = [Round55.ProcessControl.NativeProcess]::WaitForSingleObject($unityProcess.hProcess, 1000)
        if ($waitResult -eq 0) {
            break
        }
        if ($waitResult -ne 258) {
            throw "Could not wait for the isolated Unity build process (wait=$waitResult). See $LogPath"
        }
        $actualAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($unityProcess.hProcess)
        if ($actualAffinity -ne 1) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($unityProcess.hJob, 1)
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($unityProcess.hJob, 5000) | Out-Null
            throw "Unity build affinity changed to 0x$('{0:X}' -f $actualAffinity); the isolated build job was terminated. See $LogPath"
        }
        if ($buildTimer.Elapsed.TotalSeconds -ge $nextHeartbeatSeconds) {
            Write-Host ("Unity batch build heartbeat: pid={0}; elapsed={1:N0}s; affinity=0x{2:X}" -f $unityProcess.processId, $buildTimer.Elapsed.TotalSeconds, $actualAffinity)
            $nextHeartbeatSeconds += 30
        }
    }
    $unityJobWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($unityProcess.hJob, 5000)
    if ($unityJobWait -ne 0) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($unityProcess.hJob, 1)
        $cleanupWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($unityProcess.hJob, 5000)
        if ($cleanupWait -ne 0) {
            throw "Unity editor exited but build child processes remained (wait=$unityJobWait; cleanup=$cleanupWait). The isolated job could not be terminated. See $LogPath"
        }
        Write-Warning "Unity editor exited cleanly, but background child workers required Job termination. Cleanup completed."
    }
    $unityExitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($unityProcess.hProcess)
    if ($unityExitCode -ne 0) {
        throw "Unity build failed with exit code $unityExitCode. See $LogPath"
    }
}
finally {
    if ($unityProcess) {
        $finalJobWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($unityProcess.hJob, 0)
        if ($finalJobWait -eq 258) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($unityProcess.hJob, 1)
            $finalJobWait = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($unityProcess.hJob, 5000)
            if ($finalJobWait -ne 0) {
                throw "Could not clean up the dedicated single-core Unity build job (wait=$finalJobWait). See $LogPath"
            }
        }
        elseif ($finalJobWait -ne 0) {
            throw "Could not inspect the dedicated Unity build job (wait=$finalJobWait). See $LogPath"
        }
        [Round55.ProcessControl.NativeProcess]::Close($unityProcess.hThread)
        [Round55.ProcessControl.NativeProcess]::Close($unityProcess.hProcess)
        [Round55.ProcessControl.NativeProcess]::Close($unityProcess.hJob)
    }
}
if (-not (Test-Path -LiteralPath $OutputPath -PathType Leaf)) {
    throw "Unity reported success but the Player executable is missing: $OutputPath"
}
if (-not (Select-String -LiteralPath $LogPath -Pattern 'Build Finished, Result: Success' -Quiet)) {
    throw "Unity exited 0 without a successful Player-build marker. See $LogPath"
}

$managedDirectory = Join-Path (Split-Path $OutputPath -Parent) "$([IO.Path]::GetFileNameWithoutExtension($OutputPath))_Data\Managed"
$packagedCore = Join-Path $managedDirectory 'StrategicAirDefenseSandboxCore.dll'
$playerScripts = Join-Path $managedDirectory 'Assembly-CSharp.dll'
if (-not (Test-Path -LiteralPath $packagedCore -PathType Leaf)) {
    throw "Packaged Core assembly is missing: $packagedCore"
}
$packagedCoreHash = (Get-FileHash -LiteralPath $packagedCore -Algorithm SHA256).Hash
if ($coreHash -ne $packagedCoreHash) {
    throw "Player contains a stale/mismatched Core assembly: $coreHash != $packagedCoreHash"
}

Write-Host "Unity Player build succeeded."
Write-Host "Core/plugin/Player Core SHA-256: $coreHash"
if (Test-Path -LiteralPath $playerScripts -PathType Leaf) {
    Write-Host "Player Assembly-CSharp SHA-256: $((Get-FileHash -LiteralPath $playerScripts -Algorithm SHA256).Hash)"
}
Write-Host "Player: $OutputPath"
Write-Host "Core build log: $coreBuildLog"
Write-Host "Unity build log: $LogPath"
