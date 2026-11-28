#requires -Version 5.1
# FR #816: launcher README /gitcust client docs, UAT-LOG rows, parent digest refs.
$ErrorActionPreference = 'Stop'
$repo = if ($env:FOMPREP_MRB_ROOT) { $env:FOMPREP_MRB_ROOT } else { Split-Path -Parent $PSScriptRoot }
$failed = 0
function Gate([string]$Id, [bool]$Pass, [string]$Detail) {
    if ($Pass) { Write-Host "PASS $Id $Detail" }
    else { Write-Host "FAIL $Id $Detail"; $script:failed++ }
}
function Read([string]$rel) { [IO.File]::ReadAllText((Join-Path $repo $rel)) }

$readme = Read 'launcher\README.md'
$uat = Read 'docs\UAT-LOG.md'
$gitcust = Read 'docs\gitcust.md'

Gate 'readme-gitcust-section' ($readme -match 'Bob `/gitcust` client') 'README gitcust section'
Gate 'readme-get-post' ($readme -match 'GET https://bob\.ntsa\.uk/bob/v1/gitcust' -and $readme -match 'POST') 'GET and POST usage'
Gate 'readme-plan-mcp' ($readme -match 'plan\.ntsa\.uk/mcp') 'Plan MCP create paths'
Gate 'readme-root-no-subfolder' ($readme -match '(?i)without a subfolder') 'root without subfolder'
Gate 'readme-parent-refs' ($readme -match 'bobiverse#9980' -and $readme -match 'bobiverse#9981' -and $readme -match '#811') 'digest parent refs'

Gate 'uat-fr816-slice' ($uat -match 'FR #816') 'UAT-LOG FR #816 header'
foreach ($row in @('GC-1','GC-2','GC-3','GC-4','GC-5','GC-6')) {
    Gate ("uat-$row") ($uat -match $row) "UAT row $row"
}

Gate 'gitcust-refs' ($gitcust -match 'bobiverse#9980' -and $gitcust -match 'bobiverse#9981') 'gitcust.md parent refs'

if ($failed -gt 0) { Write-Host "Test-Fr816-GitcustDocsUat FAIL ($failed)"; exit 1 }
Write-Host 'Test-Fr816-GitcustDocsUat PASS'
exit 0