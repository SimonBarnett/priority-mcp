# FR-844: when harvest-agent-skills cites the shared thin-cli guard, the test file must exist.
# Run: powershell -NoProfile -File .\v2\tests\test-fr844-harvest-lesson-pin.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$skill = Join-Path $repo '.grok\skills\harvest-agent-skills\SKILL.md'
$guardRel = 'v2\apps\priority-saas-wcf\tests\test_fr844_shared-thin-cli-contract.test.mjs'
$guard = Join-Path $repo $guardRel
$needle = 'test_fr844_shared-thin-cli-contract'

if (-not (Test-Path -LiteralPath $skill)) { throw "missing $skill" }
$text = Get-Content -LiteralPath $skill -Raw -Encoding UTF8

if ($text -notmatch [regex]::Escape($needle)) {
    Write-Host 'PASS FR-844 harvest lesson pin (lesson needle absent; nothing to pin)'
    exit 0
}

if (-not (Test-Path -LiteralPath $guard)) {
    Write-Host "FAIL FR-844 harvest lesson pin: skill cites $needle but missing $guardRel"
    exit 1
}

Write-Host 'PASS FR-844 harvest lesson pin'
exit 0