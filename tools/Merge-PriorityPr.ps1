#requires -Version 5.1
<#
.SYNOPSIS
  FR #1148: merge a priority-mcp PR only after Wait-PrLauncherValidate (all merge paths).
.DESCRIPTION
  Wraps tools/Wait-PrLauncherValidate.ps1 then gh pr merge. Use instead of bare
  gh pr merge when bypassing MRB (docs-only --merge, owner merge, or MRB --auto).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [int]$PrNumber,
    [switch]$AutoMerge,
    [string]$Owner = 'SimonBarnett',
    [string]$Repo = 'priority-mcp'
)
$ErrorActionPreference = 'Stop'
$wait = Join-Path $PSScriptRoot 'Wait-PrLauncherValidate.ps1'
& $wait -PrNumber $PrNumber -Owner $Owner -Repo $Repo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$slug = "$Owner/$Repo"
$args = @('pr', 'merge', $PrNumber, '--repo', $slug, '--merge')
if ($AutoMerge) { $args += '--auto' }
& gh @args
exit $LASTEXITCODE