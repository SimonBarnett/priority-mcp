# FR #1110: no-findings-only harvest must not delegate to lesson PR path (MRB #1109 class).
# Run: powershell -NoProfile -File .\v2\tests\test-fr1110-harvest-no-findings-no-pr.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$harvest = Join-Path $repo 'tools\Invoke-FomprepHarvest.ps1'
$fail = @()

if (-not (Test-Path -LiteralPath $harvest)) { throw "missing $harvest" }

$text = Get-Content -LiteralPath $harvest -Raw -Encoding UTF8
if ($text -notmatch 'FR #1110') { $fail += 'Invoke-FomprepHarvest.ps1 missing FR #1110 noop/no-findings guard' }
if ($text -notmatch 'Test-FomprepHarvestLessonLineIsNoop') {
    $fail += 'Invoke-FomprepHarvest.ps1 missing Test-FomprepHarvestLessonLineIsNoop'
}

$lesson = 'No findings. Customer work stayed in the customer repo. Nothing to add to the generic catalog.'
$summary = 'No findings. Session did not change the WCF client or a generic Priority skill.'
$result = & $harvest -Summary $summary -Lesson $lesson -NoDelegate
if (-not $result -or -not $result.skipped -or $result.reason -ne 'noop_harvest_lesson') {
    $fail += 'expected skipped receipt with reason=noop_harvest_lesson'
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-1110 harvest no-findings no PR'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-1110 harvest no-findings no PR'
exit 0