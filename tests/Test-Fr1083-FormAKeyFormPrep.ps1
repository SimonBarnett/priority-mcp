#requires -Version 5.1
# FR #1083: TYPE A PRIO 1 form key = one INDCLMNS column; SELECT MAX parse on multi-column A key.
$ErrorActionPreference = 'Stop'
$repo = if ($env:FOMPREP_MRB_ROOT) { $env:FOMPREP_MRB_ROOT } else { Split-Path -Parent $PSScriptRoot }
$failed = 0
function Gate([string]$Id, [bool]$Pass, [string]$Detail) {
    if ($Pass) { Write-Host "PASS $Id $Detail" }
    else { Write-Host "FAIL $Id $Detail"; $script:failed++ }
}

$doc = Join-Path $repo 'docs\skill-sources\programming\FORM_PREP_FORM_A_KEY.md'
$onprem = [IO.File]::ReadAllText((Join-Path $repo '.grok\skills\priority-wcf-onprem\SKILL.md'))
$formprep = [IO.File]::ReadAllText((Join-Path $repo '.grok\skills\priority-formprep\SKILL.md'))

Gate 'doc' (Test-Path -LiteralPath $doc) 'FORM_PREP_FORM_A_KEY.md exists'
Gate 'doc-fr1083' (([IO.File]::ReadAllText($doc)) -match 'FR #1083' -and ([IO.File]::ReadAllText($doc)) -match 'SELECT MAX') 'playbook documents MAX symptom'
Gate 'onprem-fr1083' ($onprem -match 'FR #1083' -and $onprem -match 'FORM_PREP_FORM_A_KEY') 'wcf-onprem tags FR #1083 playbook'
Gate 'formprep-fr1083' ($formprep -match 'FR #1083' -and $formprep -match 'FORM_PREP_FORM_A_KEY') 'formprep links playbook'

foreach ($s in @('priority-wcf-onprem', 'priority-formprep')) {
    $a = [IO.File]::ReadAllText((Join-Path $repo ".grok\skills\$s\SKILL.md"))
    $b = [IO.File]::ReadAllText((Join-Path $repo "v2\apps\mcp-catalog\catalog\$s\SKILL.md"))
    Gate "mirror-$s" ($a -eq $b) ".grok and catalog SKILL.md match for $s"
}

if ($failed -gt 0) { Write-Host "Test-Fr1083-FormAKeyFormPrep FAIL ($failed)"; exit 1 }
Write-Host 'Test-Fr1083-FormAKeyFormPrep PASS'
exit 0