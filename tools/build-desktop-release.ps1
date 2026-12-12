[CmdletBinding()]
param(
	[Parameter(Mandatory = $true)]
	[string] $OutputDirectory,

	[Parameter(Mandatory = $true)]
	[string] $LogPath,

	[string] $ProjectPath = 'StrategicAirDefenseSandbox\StrategicAirDefenseSandbox.csproj',

	[ValidateRange(30, 1800)]
	[int] $TimeoutSeconds = 300,
	[switch] $RestoreFirst
)

$ErrorActionPreference = 'Stop'
Write-Output 'DESKTOP BUILD PREFLIGHT: resource-gate-initial-check'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force
Write-Output 'DESKTOP BUILD PREFLIGHT: resource-gate-initial-pass'

$runnerProcess = Get-Process -Id $PID
$runnerProcess.ProcessorAffinity = [IntPtr]1
if ($runnerProcess.ProcessorAffinity.ToInt64() -ne 1) {
	throw 'The Desktop build runner could not confirm its single-core affinity mask 0x1.'
}
Write-Output 'DESKTOP BUILD PREFLIGHT: affinity-verified-0x1'

$previousProcessorCount = $env:DOTNET_PROCESSOR_COUNT

$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$repositoryRootPrefix = $repositoryRoot.TrimEnd('\') + '\'
$buildRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'build')).TrimEnd('\') + '\'
$artifactRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'artifacts')).TrimEnd('\') + '\'
$resolvedProjectPath = if ([IO.Path]::IsPathRooted($ProjectPath)) {
	[IO.Path]::GetFullPath($ProjectPath)
}
else {
	[IO.Path]::GetFullPath((Join-Path $repositoryRoot $ProjectPath))
}
$outputRoot = if ([IO.Path]::IsPathRooted($OutputDirectory)) {
	[IO.Path]::GetFullPath($OutputDirectory)
}
else {
	[IO.Path]::GetFullPath((Join-Path $repositoryRoot $OutputDirectory))
}
$resolvedLogPath = if ([IO.Path]::IsPathRooted($LogPath)) {
	[IO.Path]::GetFullPath($LogPath)
}
else {
	[IO.Path]::GetFullPath((Join-Path $repositoryRoot $LogPath))
}
if (-not $outputRoot.StartsWith($buildRoot, [StringComparison]::OrdinalIgnoreCase)) {
	throw "OutputDirectory must be a new isolated child of $buildRoot"
}
if (-not $resolvedLogPath.StartsWith($artifactRoot, [StringComparison]::OrdinalIgnoreCase)) {
	throw "LogPath must be inside $artifactRoot"
}
if (Test-Path -LiteralPath $outputRoot) {
	throw "Refusing to reuse existing Desktop output: $outputRoot"
}
if (Test-Path -LiteralPath $resolvedLogPath) {
	throw "Refusing to overwrite existing build log: $resolvedLogPath"
}

$projectPath = $resolvedProjectPath
$dotnetPath = (Get-Command dotnet.exe -ErrorAction Stop).Source
$commandProcessor = Join-Path $env:WINDIR 'System32\cmd.exe'
if (-not $projectPath.StartsWith($repositoryRootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
	throw "ProjectPath must be inside the workspace: $repositoryRoot"
}
if (-not (Test-Path -LiteralPath $projectPath -PathType Leaf)) {
	throw "Desktop project not found: $projectPath"
}
if (-not (Test-Path -LiteralPath $dotnetPath -PathType Leaf)) {
	throw ".NET host not found: $dotnetPath"
}
Write-Output 'DESKTOP BUILD PREFLIGHT: paths-verified'

$processControlSource = Join-Path $PSScriptRoot 'StrictProcessJob.cs'
if (-not ('Round55.ProcessControl.NativeProcess' -as [type])) {
	Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath $processControlSource)
}
Write-Output 'DESKTOP BUILD PREFLIGHT: process-control-ready'

function Quote-ProcessArgument([string] $Value) {
	$escapedValue = [Regex]::Replace($Value, '(\\*)(")', '$1$1\"')
	$escapedValue = [Regex]::Replace($escapedValue, '(\\+)$', '$1$1')
	return '"' + $escapedValue + '"'
}

New-Item -ItemType Directory -Path (Split-Path -Parent $outputRoot) -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path -Parent $resolvedLogPath) -Force | Out-Null
$outputArgument = Quote-ProcessArgument ($outputRoot.TrimEnd('\') + '\')

$projectArgument = Quote-ProcessArgument $projectPath
$logArgument = Quote-ProcessArgument $resolvedLogPath
$buildAction = '"' + $dotnetPath + '" build ' + $projectArgument + ' -c Release --no-restore -m:1' `
	+ ' --verbosity normal' `
	+ ' /p:UseSharedCompilation=false /p:BuildInParallel=false /p:AppendTargetFrameworkToOutputPath=false' `
	+ ' /p:OutputPath=' + $outputArgument
$redirectedCommand = if ($RestoreFirst) {
	$restoreAction = '"' + $dotnetPath + '" restore ' + $projectArgument + ' --disable-parallel -m:1'
	$restoreAction + ' > ' + $logArgument + ' 2>&1 && ' + $buildAction + ' >> ' + $logArgument + ' 2>&1'
}
else {
	$buildAction + ' > ' + $logArgument + ' 2>&1'
}
$commandArguments = '/d /s /c "' + $redirectedCommand + '"'
$processInfo = $null
$jobEmpty = $false

try {
	$env:DOTNET_PROCESSOR_COUNT = '1'
	Write-Output 'DESKTOP BUILD PREFLIGHT: resource-gate-launch-check'
	Assert-LunaHeavyWorkAllowed -Force
	Write-Output 'DESKTOP BUILD PREFLIGHT: resource-gate-launch-pass'
	$processInfo = [Round55.ProcessControl.NativeProcess]::LaunchInAffinityJob(
		$commandProcessor, $commandArguments, $repositoryRoot, [System.UInt64]1)
	Write-Output 'DESKTOP BUILD: isolated-job-launched'
	$actualAffinity = [Round55.ProcessControl.NativeProcess]::GetAffinityMask($processInfo.hProcess)
	if ($actualAffinity -ne [System.UInt64]1) {
		throw "Desktop build affinity mismatch: expected 0x1, received 0x$('{0:X}' -f $actualAffinity)."
	}
	Write-Output 'DESKTOP BUILD: child-affinity-verified-0x1'

	$waitResult = Wait-LunaGuardedProcess -ProcessInfo $processInfo -TimeoutSeconds $TimeoutSeconds -Verbose
	if ($waitResult -eq 258) {
		[Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1) | Out-Null
		$jobEmpty = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) -eq 0
		if (-not $jobEmpty) {
			throw 'The timed-out Desktop build Job Object did not empty after cancellation.'
		}
		throw "Desktop build exceeded its $TimeoutSeconds-second bound. See $resolvedLogPath"
	}
	if ($waitResult -ne 0) {
		throw "Desktop build wait returned unexpected status $waitResult. See $resolvedLogPath"
	}
	Write-Output 'DESKTOP BUILD: child-exited'

	$jobEmpty = [Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) -eq 0
	$exitCode = [Round55.ProcessControl.NativeProcess]::GetExitCode($processInfo.hProcess)
	if (-not $jobEmpty) {
		[Round55.ProcessControl.NativeProcess]::TerminateJobObject($processInfo.hJob, 1) | Out-Null
		[Round55.ProcessControl.NativeProcess]::WaitForJobEmpty($processInfo.hJob, 10000) | Out-Null
		throw 'The Desktop build Job Object did not empty after the build process exited.'
	}
	if ($exitCode -ne 0) {
		$failureOutput = Get-Content -LiteralPath $resolvedLogPath -Encoding UTF8 -Tail 80 -ErrorAction SilentlyContinue
		throw "Desktop Release build failed with exit code $exitCode.`n$failureOutput"
	}

	$assemblyCandidates = @(
		foreach ($runtimeConfig in Get-ChildItem -LiteralPath $outputRoot -Filter '*.runtimeconfig.json' -File) {
			$runtimeConfigSuffix = '.runtimeconfig.json'
			$candidateAssembly = $runtimeConfig.FullName.Substring(0,
				$runtimeConfig.FullName.Length - $runtimeConfigSuffix.Length) + '.dll'
			if (Test-Path -LiteralPath $candidateAssembly -PathType Leaf) {
				$candidateAssembly
			}
		}
	)
	if ($assemblyCandidates.Count -ne 1) {
		throw "Expected one Desktop app DLL paired with a runtimeconfig file in $outputRoot; found $($assemblyCandidates.Count)."
	}
	$restoreSummary = if ($RestoreFirst) { '; restore=passed' } else { '' }
	$buildLabel = if ([IO.Path]::GetFileName($projectPath) -eq 'StrategicAirDefenseSandbox.csproj') {
		'DESKTOP RELEASE BUILD PASSED'
	}
	else {
		'ISOLATED RELEASE BUILD PASSED'
	}
	Write-Output ('{0}: project={1}; output={2}; affinity=0x{3:X}{4}; log={5}' `
		-f $buildLabel, $projectPath, $assemblyCandidates[0], $actualAffinity, $restoreSummary, $resolvedLogPath)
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
