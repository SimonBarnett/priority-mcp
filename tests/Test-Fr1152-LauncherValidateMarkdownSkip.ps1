#requires -Version 5.1
# FR #1152: markdown-only launcher paths do not require validate wait.
$ErrorActionPreference = 'Stop'
$repo = if ($env:FOMPREP_MRB_ROOT) { $env:FOMPREP_MRB_ROOT } else { Split-Path -Parent $PSScriptRoot }
$pathGate = Join-Path $repo 'tools\Wait-PrLauncherValidate.PathGate.ps1'
$workflow = Join-Path $repo '.github\workflows\launcher-release.yml'
$wait = Join-Path $repo 'tools\Wait-PrLauncherValidate.ps1'
$failed = 0
function Gate([string]$Id, [bool]$Pass, [string]$Detail) {
    if ($Pass) { Write-Host "PASS $Id $Detail" }
    else { Write-Host "FAIL $Id $Detail"; $script:failed++ }
}

. $pathGate

Gate 'md-agent-rules' (-not (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('launcher/agent-rules.md'))) 'single md'
Gate 'md-readme' (-not (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('launcher/README.md'))) 'readme md'
Gate 'cs-required' (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('launcher/Program.cs')) 'cs file'
Gate 'md-plus-cs' (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('launcher/agent-rules.md', 'launcher/Program.cs')) 'md and cs'
Gate 'fixture-txt' (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('tests/fixtures/shell-writer/dbi-min.txt')) 'fixture'
Gate 'workflow-yml' (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('.github/workflows/launcher-release.yml')) 'workflow'
Gate 'unrelated' (-not (Test-LauncherValidateRequiredForChangedFiles -ChangedPaths @('docs/merge-on-green.md'))) 'no launcher'

$wf = if (Test-Path -LiteralPath $workflow) { [IO.File]::ReadAllText($workflow) } else { '' }
$ws = if (Test-Path -LiteralPath $wait) { [IO.File]::ReadAllText($wait) } else { '' }
Gate 'workflow-md-negated' ($wf -notmatch 'paths-ignore' -and $wf -match '!launcher/\*\*/\*\.md' -and $wf -match '!launcher\.Tests/\*\*/\*\.md') 'workflow negates launcher md'
Gate 'wait-cites-1152' ($ws -match '1152' -and $ws -match 'PathGate') 'wait script uses path gate'

if ($failed -gt 0) { Write-Host "Test-Fr1152-LauncherValidateMarkdownSkip FAIL ($failed)"; exit 1 }
Write-Host 'Test-Fr1152-LauncherValidateMarkdownSkip PASS'
exit 0