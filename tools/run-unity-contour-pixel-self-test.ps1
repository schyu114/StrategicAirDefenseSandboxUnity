[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $PlayerPath,

    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory,

    [ValidateSet('russia_ukraine_theater', 'caucasus_mountains', 'english_channel')]
    [string] $PresetId = 'caucasus_mountains',

    [ValidateRange(30, 900)]
    [int] $TimeoutSeconds = 180,

    [switch] $ProfileMeshBuilds
)

$ErrorActionPreference = 'Stop'
# This graphics-backed path has not established a no-visible-window guarantee.
# Preserve the implementation, but do not launch it under the user's hard policy.
throw '[LUNA-NO-VISIBLE-WINDOWS] Graphics pixel test deferred: no visible/foreground windows are authorized. Record NOT RUN; do not show then hide.'
$runnerProcess = Get-Process -Id $PID
$runnerProcess.ProcessorAffinity = [IntPtr]1
if ($runnerProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The contour pixel runner could not confirm its own single-core affinity mask 0x1.'
}
$env:DOTNET_PROCESSOR_COUNT = '1'

$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$artifactRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'artifacts\headless-tests')).TrimEnd('\') + '\'
$outputRoot = [IO.Path]::GetFullPath($OutputDirectory)
if (-not $outputRoot.StartsWith($artifactRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "OutputDirectory must be an isolated child of $artifactRoot"
}
if (Test-Path -LiteralPath $outputRoot) {
    throw "Refusing to reuse an existing test output directory: $outputRoot"
}

$resolvedPlayer = (Resolve-Path -LiteralPath $PlayerPath -ErrorAction Stop).Path
if ([IO.Path]::GetExtension($resolvedPlayer) -ine '.exe') {
    throw "PlayerPath must name a Windows Player executable: $resolvedPlayer"
}
$playerBaseName = [IO.Path]::GetFileNameWithoutExtension($resolvedPlayer)
$playerDataDirectory = Join-Path (Split-Path -Parent $resolvedPlayer) "${playerBaseName}_Data"
if (-not (Test-Path -LiteralPath $playerDataDirectory -PathType Container)) {
    throw "Unity Player data directory is missing: $playerDataDirectory"
}
if (Get-Process -Name $playerBaseName -ErrorAction SilentlyContinue) {
    throw "A process named '$playerBaseName' is already running. The runner will not interact with it."
}

if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
    Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'StrictProcessJob.cs'))
}

$logPath = Join-Path $outputRoot 'contour-offscreen-player.log'
$pngPath = Join-Path $outputRoot 'contour-offscreen.png'
function Quote-ProcessArgument([string] $Value) {
    return '"' + $Value.Replace('"', '\"') + '"'
}
$profileArguments = if ($ProfileMeshBuilds) { ' --contour-profile-builds' } else { '' }
$arguments = '-batchmode -job-worker-count 1 --contour-offscreen-pixel-self-test --contour-output=' +
    (Quote-ProcessArgument $pngPath) + ' --contour-preset=' + (Quote-ProcessArgument $PresetId) +
    $profileArguments + ' -logFile ' + (Quote-ProcessArgument $logPath)

[IO.Directory]::CreateDirectory($outputRoot) | Out-Null
$processInfo = $null
$completed = $false
$exitCode = $null
$lastAffinity = $null
$peakWorkingSet = [long]0
$peakPrivateBytes = [long]0
$peakThreadCount = 0
$resourceSampleCount = 0
$timer = [Diagnostics.Stopwatch]::StartNew()
try {
    Write-Host "Starting a hidden Unity batch Player with a real graphics device, hard affinity 0x1, and no screen capture. Output: $outputRoot"
    $processInfo = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob($resolvedPlayer, $arguments, $repositoryRoot, 1)
    if ([Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess) -ne 1) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
        [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
        throw 'Unity Player did not inherit the required single-core affinity mask 0x1.'
    }

    while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        if ([Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 0) -eq 0) {
            $completed = $true
            break
        }
        $lastAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
        if ($lastAffinity -ne 1) {
            [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
            [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) | Out-Null
            throw "Unity Player affinity changed to 0x$('{0:X}' -f $lastAffinity); isolated job stopped."
        }
        try {
            $observed = Get-Process -Id $processInfo.processId -ErrorAction Stop
            $observed.Refresh()
            $peakWorkingSet = [Math]::Max($peakWorkingSet, [long]$observed.WorkingSet64)
            $peakPrivateBytes = [Math]::Max($peakPrivateBytes, [long]$observed.PrivateMemorySize64)
            $peakThreadCount = [Math]::Max($peakThreadCount, $observed.Threads.Count)
            $resourceSampleCount++
        }
        catch {
            # Resource sampling is diagnostic only and must not alter a valid result.
        }
        [void][Round55.ProcessControl.NativeProcess]::WaitForSingleObject($processInfo.hProcess, 100)
    }
    if (-not $completed) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
        $empty = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000)
        if ($empty -ne 0) {
            throw "Timed out and isolated Player job did not empty (wait=$empty). Log: $logPath"
        }
        throw "Contour pixel test exceeded $TimeoutSeconds seconds. Log: $logPath"
    }
    if ([Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 5000) -ne 0) {
        [Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1)
        throw "Unity Player exited but its isolated job did not empty. Log: $logPath"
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

$logText = if (Test-Path -LiteralPath $logPath) { Get-Content -Raw -LiteralPath $logPath } else { '' }
$pixelPass = $logText.Contains('CONTOUR OFFSCREEN PIXEL SELF-TEST PASSED:')
$graphicsDevice = [regex]::Match($logText, 'Direct3D:\s+Version:([^\r\n]+)\s+Renderer:([^\r\n]+)')
$imageExists = Test-Path -LiteralPath $pngPath -PathType Leaf
$imageLength = if ($imageExists) { (Get-Item -LiteralPath $pngPath).Length } else { 0 }
Write-Host "Player exit=$exitCode; contourPixels=$pixelPass; imageBytes=$imageLength; affinity=0x1; resourceSamples=$resourceSampleCount; peakWS=$([Math]::Round($peakWorkingSet / 1MB, 2)) MiB; peakPrivate=$([Math]::Round($peakPrivateBytes / 1MB, 2)) MiB; peakThreads=$peakThreadCount; elapsed=$([Math]::Round($timer.Elapsed.TotalSeconds, 2)) s"
if ($graphicsDevice.Success) {
    Write-Host "Graphics device: $($graphicsDevice.Groups[1].Value.Trim()); renderer=$($graphicsDevice.Groups[2].Value.Trim())"
}
Write-Host "Log: $logPath"
if ($pixelPass -and $exitCode -eq 0 -and $imageExists -and $imageLength -gt 0) {
    exit 0
}
Write-Error "Contour offscreen pixel validation did not pass. Inspect the retained log and image in: $outputRoot"
