#requires -Version 5.1
<#
.SYNOPSIS
  FR #1143: block MRB merge until the Launcher release validate check on the PR head is terminal.
.DESCRIPTION
  Polls gh pr view statusCheckRollup for a check named validate (Launcher release workflow).
  Exits 0 on SUCCESS or when validate is not expected (no launcher build paths, or
  markdown-only under launcher/ / launcher.Tests/ — FR #1152).
  Exits 1 when validate completed with FAILURE or another non-success conclusion.
  Exits 2 on timeout while validate is still queued or in progress.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [int]$PrNumber,
    [string]$Owner = 'SimonBarnett',
    [string]$Repo = 'priority-mcp',
    [int]$TimeoutMinutes = 50,
    [int]$PollSeconds = 25
)
$ErrorActionPreference = 'Stop'
$repoSlug = "$Owner/$Repo"
$pathGate = Join-Path $PSScriptRoot 'Wait-PrLauncherValidate.PathGate.ps1'
. $pathGate

function Get-PrChangedPaths {
    $names = gh pr diff $PrNumber --repo $repoSlug --name-only 2>$null
    if (-not $names) { return @() }
    return @(($names -split "`n") | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

function Test-PrRequiresLauncherValidate {
    $paths = Get-PrChangedPaths
    if ($paths.Count -eq 0) { return $false }
    return Test-LauncherValidateRequiredForChangedFiles -ChangedPaths $paths
}

function Get-ValidateRollupEntry {
    param($Rollup)
    if (-not $Rollup) { return $null }
    foreach ($item in $Rollup) {
        $name = [string]$item.name
        if ($name -eq 'validate') { return $item }
    }
    return $null
}

$deadline = [DateTime]::UtcNow.AddMinutes($TimeoutMinutes)
$requiresValidate = Test-PrRequiresLauncherValidate
if (-not $requiresValidate) {
    Write-Host "SKIP $repoSlug PR $PrNumber (validate not scheduled for these launcher paths; FR #1152 md-only or no launcher build paths)"
    exit 0
}

while ($true) {
    $json = gh pr view $PrNumber --repo $repoSlug --json statusCheckRollup,headRefOid | ConvertFrom-Json
    $sha = [string]$json.headRefOid
    $entry = Get-ValidateRollupEntry -Rollup $json.statusCheckRollup
    if (-not $entry) {
        Write-Host "WAIT $repoSlug PR $PrNumber head $sha validate check not listed yet"
    }
    else {
        $status = [string]$entry.status
        $conclusion = [string]$entry.conclusion
        if ($status -in @('QUEUED', 'IN_PROGRESS', 'WAITING', 'PENDING')) {
            Write-Host "WAIT $repoSlug PR $PrNumber head $sha validate status=$status"
        }
        elseif ($status -eq 'COMPLETED') {
            if ($conclusion -eq 'SUCCESS') {
                Write-Host "OK $repoSlug PR $PrNumber head $sha validate SUCCESS"
                exit 0
            }
            Write-Error "FAIL $repoSlug PR $PrNumber head $sha validate conclusion=$conclusion"
            exit 1
        }
        else {
            Write-Host "WAIT $repoSlug PR $PrNumber head $sha validate status=$status conclusion=$conclusion"
        }
    }
    if ([DateTime]::UtcNow -ge $deadline) {
        Write-Error "TIMEOUT $repoSlug PR $PrNumber waiting for validate on head $sha"
        exit 2
    }
    Start-Sleep -Seconds $PollSeconds
}