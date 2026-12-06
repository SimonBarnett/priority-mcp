# FR #874: ask Cursor model from web.config (fail closed; no hard-coded model pins).
# Run: powershell -NoProfile -File .\v2\tests\test-fr874-ask-cursor-model.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$doc = Join-Path $repo 'docs\ask\cursor-model.md'
$module = Join-Path $repo 'ask\ask_ntsa\cursor_model.py'
$pytestTarget = Join-Path $repo 'tests\test_fr874_ask_cursor_model.py'
$fail = @()

if (-not (Test-Path -LiteralPath $module)) {
    $fail += 'missing ask/ask_ntsa/cursor_model.py'
}

if (-not (Test-Path -LiteralPath $doc)) {
    $fail += 'missing docs/ask/cursor-model.md'
} else {
    $d = Get-Content -LiteralPath $doc -Raw -Encoding UTF8
    if ($d -notmatch 'AskCursorModel') {
        $fail += 'cursor-model.md missing AskCursorModel'
    }
    if ($d -notmatch 'fail closed') {
        $fail += 'cursor-model.md missing fail-closed wording'
    }
}

if (-not (Test-Path -LiteralPath $pytestTarget)) {
    $fail += 'missing tests/test_fr874_ask_cursor_model.py'
} else {
    $py = Get-Command python -ErrorAction SilentlyContinue
    if (-not $py) {
        $fail += 'python not on PATH for test_fr874_ask_cursor_model.py'
    } else {
        $p = Start-Process -FilePath $py.Source -ArgumentList @('-m', 'pytest', '-q', $pytestTarget) -Wait -PassThru -NoNewWindow -WorkingDirectory $repo
        if ($p.ExitCode -ne 0) {
            $fail += ('pytest test_fr874_ask_cursor_model.py exit=' + $p.ExitCode)
        }
    }
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-874 ask cursor model'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-874 ask cursor model'