[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$Path
)

if ([string]::IsNullOrWhiteSpace($Path)) {
    $Path = Join-Path $PSScriptRoot '..\VALIDATION_MATRIX.md'
}

$resolvedPath = (Resolve-Path -LiteralPath $Path).Path
$lines = Get-Content -LiteralPath $resolvedPath -Encoding UTF8
if ($lines.Count -eq 0) {
    throw "Validation matrix is empty: $resolvedPath"
}

$header = $lines[0]
if ($header -notmatch '(?<Count>\d+)\s*项' -and $header -notmatch '(?<Count>\d+)\s+\S+\p{Pe}$') {
    throw "Could not read the criterion count from the first heading: $header"
}
$headerCount = [int]$Matches['Count']

$summaryPattern = '(?<Count>\d+)\s*=\s*PASS(?<Pass>\d+)\s*/\s*PARTIAL(?<Partial>\d+)\s*/\s*FAIL(?<Fail>\d+)\s*/\s*NOT RUN(?<NotRun>\d+)'
$summaryLine = $lines | Select-Object -Skip 1 | Where-Object { $_ -match $summaryPattern } | Select-Object -First 1
if (-not $summaryLine) {
    throw 'Could not find the current count/status summary near the top of the validation matrix.'
}
$null = $summaryLine -match $summaryPattern
$summaryCount = [int]$Matches['Count']
$expected = @{
    PASS = [int]$Matches['Pass']
    PARTIAL = [int]$Matches['Partial']
    FAIL = [int]$Matches['Fail']
    'NOT RUN' = [int]$Matches['NotRun']
}

$rows = [System.Collections.Generic.List[object]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$actual = @{ PASS = 0; PARTIAL = 0; FAIL = 0; 'NOT RUN' = 0 }
foreach ($line in $lines) {
    if ($line -match '^\|\s*(?<Criterion>[^|]+?)\s*\|\s*(?<Status>PASS|PARTIAL|FAIL|NOT RUN)\s*\|') {
        $criterion = $Matches['Criterion'].Trim()
        $status = $Matches['Status']
        if (-not $seen.Add($criterion)) {
            throw "Duplicate criterion name in matrix: $criterion"
        }
        $actual[$status]++
        $rows.Add([pscustomobject]@{ Criterion = $criterion; Status = $status })
    }
}

if ($rows.Count -ne $headerCount -or $rows.Count -ne $summaryCount) {
    throw "Criterion count mismatch: rows=$($rows.Count), heading=$headerCount, summary=$summaryCount"
}
foreach ($status in @('PASS', 'PARTIAL', 'FAIL', 'NOT RUN')) {
    if ($actual[$status] -ne $expected[$status]) {
        throw "Status count mismatch for $status`: rows=$($actual[$status]), summary=$($expected[$status])"
    }
}
if (($expected.Values | Measure-Object -Sum).Sum -ne $summaryCount) {
    throw "Status totals do not sum to the summary count: summary=$summaryCount"
}

Write-Output "VALIDATION_MATRIX_COUNT_PASS criteria=$($rows.Count) PASS=$($actual['PASS']) PARTIAL=$($actual['PARTIAL']) FAIL=$($actual['FAIL']) NOT_RUN=$($actual['NOT RUN'])"
