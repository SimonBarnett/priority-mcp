#requires -Version 5.1
# FR #1080: column CHOOSE two columns + FORMCLTRIGTEXT + FILL_CHOOSE relabel.
$ErrorActionPreference = 'Stop'
$repo = if ($env:FOMPREP_MRB_ROOT) { $env:FOMPREP_MRB_ROOT } else { Split-Path -Parent $PSScriptRoot }
$failed = 0
function Gate([string]$Id, [bool]$Pass, [string]$Detail) {
    if ($Pass) { Write-Host "PASS $Id $Detail" }
    else { Write-Host "FAIL $Id $Detail"; $script:failed++ }
}

$onprem = [IO.File]::ReadAllText((Join-Path $repo '.grok\skills\priority-wcf-onprem\SKILL.md'))
$formprep = [IO.File]::ReadAllText((Join-Path $repo '.grok\skills\priority-formprep\SKILL.md'))
$hint = [IO.File]::ReadAllText((Join-Path $repo 'v2\lib\form-prep-errmsg-hint.mjs'))
$doc = Join-Path $repo 'docs\skill-sources\programming\FORM_PREP_CHOOSE_FIELD.md'

Gate 'doc' (Test-Path -LiteralPath $doc) 'FORM_PREP_CHOOSE_FIELD.md exists'
Gate 'onprem-formcltrig' ($onprem -match 'FORMCLTRIGTEXT' -and $onprem -match 'FILL_CHOOSE') 'wcf-onprem documents column CHOOSE'
Gate 'onprem-two-col' ($onprem -match 'two' -and $onprem -match 'third sort') 'wcf-onprem documents two-column CHOOSE'
Gate 'formprep-fr1080' ($formprep -match 'FR #1080' -and $formprep -match 'FORM_PREP_CHOOSE_FIELD') 'formprep links playbook'
Gate 'hint-relabel' ($hint -match 'appendChooseFieldParseHint' -and $hint -match 'CHOOSE-FIELD') 'hint module relabels INSERT'
Gate 'prepare-import' (([IO.File]::ReadAllText((Join-Path $repo 'v2\apps\priority-saas-wcf\lib\prepare.mjs'))) -match 'buildFormPrepHintContext') 'prepare.mjs passes hint context'

foreach ($s in @('priority-wcf-onprem', 'priority-formprep')) {
    $a = [IO.File]::ReadAllText((Join-Path $repo ".grok\skills\$s\SKILL.md"))
    $b = [IO.File]::ReadAllText((Join-Path $repo "v2\apps\mcp-catalog\catalog\$s\SKILL.md"))
    Gate "mirror-$s" ($a -eq $b) ".grok and catalog SKILL.md match for $s"
}

if ($failed -gt 0) { Write-Host "Test-Fr1080-ChooseFieldFormPrep FAIL ($failed)"; exit 1 }
Write-Host 'Test-Fr1080-ChooseFieldFormPrep PASS'
exit 0