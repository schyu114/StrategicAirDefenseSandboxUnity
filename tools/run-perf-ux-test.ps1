Set-Location "C:\Users\nelso\Documents\Codex\2026-09-12\zhi\work\StrategicAirDefenseSandbox"
$p = Start-Process -FilePath ".\bin\Release\net10.0-windows\战略防空沙盒.exe" -ArgumentList "--perf-ux-self-test" -Wait -PassThru -NoNewWindow -RedirectStandardOutput "test_output.log" -RedirectStandardError "test_err.log"
Write-Host "ExitCode: $($p.ExitCode)"
Get-Content "test_output.log" -Tail 25
if (Test-Path "test_err.log") {
    $err = Get-Content "test_err.log" -Raw
    if (![string]::IsNullOrWhiteSpace($err)) {
        Write-Host "STDERR: $err"
    }
}
