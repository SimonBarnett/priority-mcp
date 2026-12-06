# FR #878: SDK docs search allowlist accepts prioritysoftware.github.io; rejects other hosts.
# Run: powershell -NoProfile -File .\v2\tests\test-fr878-ask-sdk-search.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$module = Join-Path $repo 'ask\ask_ntsa\sdk_search.py'
$doc = Join-Path $repo 'docs\ask\priority-sdk-docs-search.md'
$pytestTarget = Join-Path $repo 'tests\test_fr878_ask_sdk_search.py'
$skill = Join-Path $repo 'v2\apps\mcp-catalog\catalog\priority-sdk-docs-search\SKILL.md'
$fail = @()

if (-not (Test-Path -LiteralPath $module)) {
    $fail += 'missing ask/ask_ntsa/sdk_search.py'
}

if (-not (Test-Path -LiteralPath $doc)) {
    $fail += 'missing docs/ask/priority-sdk-docs-search.md'
} else {
    $d = Get-Content -LiteralPath $doc -Raw -Encoding UTF8
    if ($d -notmatch 'prioritysoftware\.github\.io') {
        $fail += 'priority-sdk-docs-search.md missing allowlisted origin'
    }
}

if (-not (Test-Path -LiteralPath $skill)) {
    $fail += 'missing catalog skill priority-sdk-docs-search'
}

if (-not (Test-Path -LiteralPath $pytestTarget)) {
    $fail += 'missing tests/test_fr878_ask_sdk_search.py'
} else {
    $py = Get-Command python -ErrorAction SilentlyContinue
    if (-not $py) {
        $fail += 'python not on PATH for test_fr878_ask_sdk_search.py'
    } else {
        $p = Start-Process -FilePath $py.Source -ArgumentList @('-m', 'pytest', '-q', $pytestTarget) -Wait -PassThru -NoNewWindow -WorkingDirectory $repo
        if ($p.ExitCode -ne 0) {
            $fail += ('pytest test_fr878_ask_sdk_search.py exit=' + $p.ExitCode)
        }
    }
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-878 ask SDK docs search'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-878 ask SDK docs search'