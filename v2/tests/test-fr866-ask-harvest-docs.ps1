# FR #866 / #885: ask README + sc-harvest doc pin harvest-every-iteration wording.
# Run: powershell -NoProfile -File .\v2\tests\test-fr866-ask-harvest-docs.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$readme = Join-Path $repo 'ask\README.md'
$doc = Join-Path $repo 'docs\ask\sc-harvest.md'
$pytestTarget = Join-Path $repo 'tests\test_fr866_ask_d5.py'
$fail = @()

if (-not (Test-Path -LiteralPath $readme)) {
    $fail += 'missing ask/README.md'
} else {
    $text = Get-Content -LiteralPath $readme -Raw -Encoding UTF8
    if ($text -notmatch '(?i)harvest every ask iteration') {
        $fail += 'ask/README.md missing harvest every ask iteration'
    }
    if ($text -notmatch 'harvest-priority-skills') {
        $fail += 'ask/README.md missing harvest-priority-skills link'
    }
    if ($text -notmatch '(?i)CAST IRON') {
        $fail += 'ask/README.md missing CAST IRON'
    }
    if ($text -notmatch 'complete_iteration') {
        $fail += 'ask/README.md missing complete_iteration CLI'
    }
}

if (-not (Test-Path -LiteralPath $doc)) {
    $fail += 'missing docs/ask/sc-harvest.md'
} else {
    $d = Get-Content -LiteralPath $doc -Raw -Encoding UTF8
    if ($d -notmatch '(?i)harvest every ask iteration') {
        $fail += 'sc-harvest.md missing harvest every ask iteration'
    }
    if ($d -notmatch 'harvest-priority-skills') {
        $fail += 'sc-harvest.md missing harvest-priority-skills'
    }
}

if (-not (Test-Path -LiteralPath $pytestTarget)) {
    $fail += 'missing tests/test_fr866_ask_d5.py'
} else {
    $py = Get-Command python -ErrorAction SilentlyContinue
    if (-not $py) {
        $fail += 'python not on PATH for test_fr866_ask_d5.py'
    } else {
        $p = Start-Process -FilePath $py.Source -ArgumentList @('-m', 'pytest', '-q', $pytestTarget) -Wait -PassThru -NoNewWindow -WorkingDirectory $repo
        if ($p.ExitCode -ne 0) {
            $fail += ('pytest test_fr866_ask_d5.py exit=' + $p.ExitCode)
        }
    }
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-866 ask harvest docs + tests'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-866 ask harvest docs + tests'
exit 0