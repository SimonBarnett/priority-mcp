# FR #876: Cursor Cloud dispatch — MCP priority-mcp.ntsa.uk pin + model from web.config.
# Run: powershell -NoProfile -File .\v2\tests\test-fr876-ask-cursor-dispatch.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$doc = Join-Path $repo 'docs\ask\cursor-dispatch.md'
$module = Join-Path $repo 'ask\ask_ntsa\cursor_dispatch.py'
$pytestTarget = Join-Path $repo 'tests\test_fr876_ask_cursor_dispatch.py'
$fail = @()

if (-not (Test-Path -LiteralPath $module)) {
    $fail += 'missing ask/ask_ntsa/cursor_dispatch.py'
} else {
    $m = Get-Content -LiteralPath $module -Raw -Encoding UTF8
    if ($m -notmatch 'https://mcp\.ntsa\.uk') {
        $fail += 'cursor_dispatch.py missing priority-mcp.ntsa.uk pin'
    }
    if ($m -notmatch 'build_cursor_session_request') {
        $fail += 'cursor_dispatch.py missing build_cursor_session_request'
    }
}

if (-not (Test-Path -LiteralPath $doc)) {
    $fail += 'missing docs/ask/cursor-dispatch.md'
} else {
    $d = Get-Content -LiteralPath $doc -Raw -Encoding UTF8
    if ($d -notmatch 'mcp\.ntsa\.uk') {
        $fail += 'cursor-dispatch.md missing priority-mcp.ntsa.uk'
    }
    if ($d -notmatch 'AskCursorModel') {
        $fail += 'cursor-dispatch.md missing AskCursorModel'
    }
}

if (-not (Test-Path -LiteralPath $pytestTarget)) {
    $fail += 'missing tests/test_fr876_ask_cursor_dispatch.py'
} else {
    $py = Get-Command python -ErrorAction SilentlyContinue
    if (-not $py) {
        $fail += 'python not on PATH for test_fr876_ask_cursor_dispatch.py'
    } else {
        $p = Start-Process -FilePath $py.Source -ArgumentList @('-m', 'pytest', '-q', $pytestTarget) -Wait -PassThru -NoNewWindow -WorkingDirectory $repo
        if ($p.ExitCode -ne 0) {
            $fail += ('pytest test_fr876_ask_cursor_dispatch.py exit=' + $p.ExitCode)
        }
    }
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-876 ask cursor dispatch'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-876 ask cursor dispatch'