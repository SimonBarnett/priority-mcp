#requires -Version 5.1
<#
.SYNOPSIS
  FR #1143: block MRB merge until the Launcher release validate check on the PR head is terminal.
.DESCRIPTION
  Polls gh pr view statusCheckRollup for a check named validate (Launcher release workflow).
  Exits 0 on SUCCESS or when no validate check is expected (PR does not touch launcher paths).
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
$launcherPathPrefixes = @(
    'launcher/',
    'launcher.Tests/',
    'tests/fixtures/shell-writer/',
    '.github/workflows/launcher-release.yml'
)

function Test-PrTouchesLauncherPaths {
    $names = gh pr diff $PrNumber --repo $repoSlug --name-only 2>$null
    if (-not $names) { return $false }
    foreach ($line in ($names -split "`n")) {
        $n = $line.Trim()
        if (-not $n) { continue }
        foreach ($pfx in $launcherPathPrefixes) {
            if ($n.StartsWith($pfx, [StringComparison]::OrdinalIgnoreCase)) { return $true }
        }
    }
    return $false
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
$touchesLauncher = Test-PrTouchesLauncherPaths
if (-not $touchesLauncher) {
    Write-Host "SKIP $repoSlug PR $PrNumber (no launcher path changes; validate not required)"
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