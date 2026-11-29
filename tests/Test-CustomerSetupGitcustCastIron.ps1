#requires -Version 5.1
# FR #815: priority-customer-setup CAST IRON POST /gitcust, Plan MCP, CredMan, passwords-dir rules.
$ErrorActionPreference = 'Stop'
$repo = if ($env:FOMPREP_MRB_ROOT) { $env:FOMPREP_MRB_ROOT } else { Split-Path -Parent $PSScriptRoot }
$failed = 0
function Gate([string]$Id, [bool]$Pass, [string]$Detail) {
    if ($Pass) { Write-Host "PASS $Id $Detail" }
    else { Write-Host "FAIL $Id $Detail"; $script:failed++ }
}
function Read([string]$rel) { [IO.File]::ReadAllText((Join-Path $repo $rel)) }

$skill = Read '.grok\skills\priority-customer-setup\SKILL.md'
$catalog = Read 'v2\apps\mcp-catalog\catalog\priority-customer-setup\SKILL.md'

Gate 'cast-iron-heading' ($skill -match 'CAST IRON - POST `/gitcust` before done') 'skill CAST IRON gitcust section'
Gate 'post-before-done' ($skill -match '(?i)POST before completion' -and $skill -match 'bob/v1/gitcust') 'POST before completion'
Gate 'dual-post-subfolder' ($skill -match '(?i)first subfolder') 'customer then subfolder POST'
Gate 'plan-mcp' ($skill -match 'plan\.ntsa\.uk/mcp') 'Plan MCP URL'
Gate 'credman-enter' ($skill -match '(?i)Enter alone') 'CredMan Enter reuse'
Gate 'odata-allowlist' ($skill -match 'ODataAllowlist') 'OData allowlist pin'
Gate 'hours-credman' ($skill -match 'credmanUserLogin') 'session CredMan hours identity'
Gate 'passwords-active-only' ($skill -match '(?i)active.*flag' -and $skill -match 'C:\\passwords') 'passwords dir active rows'
Gate 'session-append' ($skill -match '(?i)append.*airc') 'session passwords append'
Gate 'deliver-gitcust' ($skill -match '(?i)Deliver verified state[\s\S]*POST confirmation') 'deliver cites gitcust POST'

$meta = Read '.grok\skills\priority-customer-setup\meta.json' | ConvertFrom-Json
Gate 'skill-version-120' ([version]$meta.version -ge [version]'1.2.0') ("version " + $meta.version)

Gate 'catalog-sync' ($catalog -eq $skill) 'catalog SKILL matches .grok skill'

if ($failed -gt 0) { Write-Host "Test-CustomerSetupGitcustCastIron FAIL ($failed)"; exit 1 }
Write-Host 'Test-CustomerSetupGitcustCastIron PASS'
exit 0