# FR #875: Cursor Cloud context bundle from D1 JSON (no secrets in bundle).
# Run: powershell -NoProfile -File .\v2\tests\test-fr875-ask-context-bundle.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$doc = Join-Path $repo 'docs\ask\cursor-context-bundle.md'
$module = Join-Path $repo 'ask\ask_ntsa\context_bundle.py'
$pytestTarget = Join-Path $repo 'tests\test_fr875_ask_context_bundle.py'
$fail = @()

if (-not (Test-Path -LiteralPath $module)) {
    $fail += 'missing ask/ask_ntsa/context_bundle.py'
}

if (-not (Test-Path -LiteralPath $doc)) {
    $fail += 'missing docs/ask/cursor-context-bundle.md'
} else {
    $d = Get-Content -LiteralPath $doc -Raw -Encoding UTF8
    if ($d -notmatch 'build_cursor_context_bundle') {
        $fail += 'cursor-context-bundle.md missing build_cursor_context_bundle'
    }
    if ($d -notmatch 'no secrets') {
        $fail += 'cursor-context-bundle.md missing no-secrets wording'
    }
}

if (-not (Test-Path -LiteralPath $pytestTarget)) {
    $fail += 'missing tests/test_fr875_ask_context_bundle.py'
} else {
    $py = Get-Command python -ErrorAction SilentlyContinue
    if (-not $py) {
        $fail += 'python not on PATH for test_fr875_ask_context_bundle.py'
    } else {
        $p = Start-Process -FilePath $py.Source -ArgumentList @('-m', 'pytest', '-q', $pytestTarget) -Wait -PassThru -NoNewWindow -WorkingDirectory $repo
        if ($p.ExitCode -ne 0) {
            $fail += ('pytest test_fr875_ask_context_bundle.py exit=' + $p.ExitCode)
        }
    }
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-875 ask context bundle'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-875 ask context bundle'