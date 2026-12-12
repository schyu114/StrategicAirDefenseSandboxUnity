[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LunaResourceGuard.ps1')
Assert-LunaHeavyWorkAllowed -Force

$current = Get-Process -Id $PID
$current.ProcessorAffinity = [IntPtr]1
$env:DOTNET_PROCESSOR_COUNT = '1'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$dotnet = (Get-Command dotnet.exe -ErrorAction Stop).Source

Write-Host "Compiling StrategicAirDefenseSandbox..."
$proj = Join-Path $repoRoot 'StrategicAirDefenseSandbox\StrategicAirDefenseSandbox.csproj'
& $dotnet build $proj -c Release -m:1 /p:UseSharedCompilation=false /p:BuildInParallel=false
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Host "Compiling StrategicAirDefenseSandboxCore..."
$coreProj = Join-Path $repoRoot 'StrategicAirDefenseSandboxCore\StrategicAirDefenseSandboxCore.csproj'
& $dotnet build $coreProj -c Release -m:1 /p:UseSharedCompilation=false /p:BuildInParallel=false
if ($LASTEXITCODE -ne 0) {
    throw "Core build failed with exit code $LASTEXITCODE"
}

Write-Host "All projects compiled successfully!"
