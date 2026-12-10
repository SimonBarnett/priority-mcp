#requires -Version 5.1
# Pin for FR priority-mcp#247: main auto-merge needs branch protection + docs.
$ErrorActionPreference = 'Stop'
$repo = if ($env:FOMPREP_MRB_ROOT) { $env:FOMPREP_MRB_ROOT } else { Split-Path -Parent $PSScriptRoot }
$failed = 0
function Gate([string]$Id, [bool]$Pass, [string]$Detail) {
    if ($Pass) { Write-Host "PASS $Id $Detail" }
    else { Write-Host "FAIL $Id $Detail"; $script:failed++ }
}
$agents = Join-Path $repo 'AGENTS.md'
$doc = Join-Path $repo 'docs\merge-on-green.md'
$tool = Join-Path $repo 'tools\Assert-FomprepMainAutoMerge.ps1'
$wait = Join-Path $repo 'tools\Wait-PrLauncherValidate.ps1'
$mergeWrap = Join-Path $repo 'tools\Merge-PriorityPr.ps1'
$ag = if (Test-Path -LiteralPath $agents) { [IO.File]::ReadAllText($agents) } else { '' }
$md = if (Test-Path -LiteralPath $doc) { [IO.File]::ReadAllText($doc) } else { '' }
$ps = if (Test-Path -LiteralPath $tool) { [IO.File]::ReadAllText($tool) } else { '' }
Gate 'agents-exists' (Test-Path -LiteralPath $agents) $agents
Gate 'doc-exists' (Test-Path -LiteralPath $doc) $doc
Gate 'tool-exists' (Test-Path -LiteralPath $tool) $tool
Gate 'agents-enablePullRequestAutoMerge' ($ag -match 'enablePullRequestAutoMerge') 'AGENTS names GraphQL error'
Gate 'agents-auto-merge' ($ag -match 'gh pr merge' -and $ag -match '--auto') 'AGENTS MRB --auto'
Gate 'agents-no-validate-required' ($ag -match 'validate' -and $ag -match 'launcher') 'do not require launcher validate'
Gate 'doc-243' ($md -match '243' -and $md -match 'Protected branch rules not configured') 'docs the #243 failure'
Gate 'doc-apply' ($md -match 'Assert-FomprepMainAutoMerge' -and $md -match '-Apply') 'docs apply path'
Gate 'doc-1143-validate-head' ($md -match '1143' -and $md -match 'Wait-PrLauncherValidate' -and $md -match 'IN_PROGRESS') 'FR #1143 validate head gate'
Gate 'agents-1143-wait' ($ag -match 'Wait-PrLauncherValidate' -and $ag -match '1143') 'AGENTS cites validate wait'
Gate 'doc-1148-bypass' ($md -match '1148' -and $md -match '1147' -and $md -match 'Bypass paths') 'FR #1148 bypass merge paths'
Gate 'agents-1148-bypass' ($ag -match '1148' -and $ag -match 'Merge-PriorityPr' -and $ag -match '#1147') 'AGENTS docs merge waits on launcher'
Gate 'merge-wrap-exists' (Test-Path -LiteralPath $mergeWrap) $mergeWrap
$mw = if (Test-Path -LiteralPath $mergeWrap) { [IO.File]::ReadAllText($mergeWrap) } else { '' }
Gate 'merge-wrap-waits' ($mw -match 'Wait-PrLauncherValidate' -and $mw -match 'gh pr merge') 'Merge-PriorityPr wraps wait'
Gate 'wait-tool-exists' (Test-Path -LiteralPath $wait) $wait
$waitPs = if (Test-Path -LiteralPath $wait) { [IO.File]::ReadAllText($wait) } else { '' }
Gate 'doc-1152-md-skip' ($md -match '1152' -and $md -match 'launcher-release\.yml') 'FR #1152 markdown skip documented'
Gate 'wait-1152-pathgate' ($waitPs -match 'PathGate' -and $waitPs -match '1152') 'wait tool FR #1152 path gate'
Gate 'tool-put' ($ps -match 'branches/.+protection' -and $ps -match 'required_approving_review_count') 'tool PUTs classic protection'
if ($failed -gt 0) { Write-Host "Test-Fr247-MainAutoMergeProtection FAIL ($failed)"; exit 1 }
Write-Host 'Test-Fr247-MainAutoMergeProtection PASS'
exit 0
