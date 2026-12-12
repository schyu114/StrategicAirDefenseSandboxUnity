# Record only a state explicitly supplied by the human user. Never infer it from a timeout.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$GameKey,
    [Parameter(Mandatory = $true)][ValidateSet('Battle', 'Matching', 'Idle', 'Clear')][string]$Phase,
    [ValidateRange(1, 120)][int]$ValidMinutes = 30
)
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot '..\artifacts\luna-game-phase.json'
$names = if ($GameKey -eq 'WarThunder') { @('aces', 'aces_BE') } else { @($GameKey) }
$processes = @(Get-Process -Name $names -ErrorAction SilentlyContinue)
if ($Phase -ne 'Clear' -and $processes.Count -eq 0) { throw 'The named game session is not running.' }
$entries = @()
if (Test-Path -LiteralPath $path) {
    $previous = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    $entries = @($previous.Games | Where-Object { $_.GameKey -ne $GameKey })
}
if ($Phase -ne 'Clear') {
    $entries += [PSCustomObject]@{ GameKey = $GameKey; Phase = $Phase; Source = 'explicit-user-declaration';
        ProcessIds = @($processes | ForEach-Object { $_.Id });
        ObservedAtUtc = [DateTime]::UtcNow.ToString('o'); ExpiresAtUtc = [DateTime]::UtcNow.AddMinutes($ValidMinutes).ToString('o') }
}
[IO.Directory]::CreateDirectory((Split-Path -Parent $path)) | Out-Null
[PSCustomObject]@{ SchemaVersion = 1; Games = @($entries) } | ConvertTo-Json -Depth 5 |
    Set-Content -LiteralPath $path -Encoding utf8
[PSCustomObject]@{ GameKey = $GameKey; Phase = $Phase; NoVisibleWindows = $true }
