#requires -Version 5.1
<#
.SYNOPSIS
  Create a private Priority customer GitHub repo (agent tool, FR #930).

.DESCRIPTION
  Wraps CustomerRepoSeed via PriorityAgent.exe. The interactive New customer flow
  also creates the repo after /gitcust POST; this script remains for agents.
#>
[CmdletBinding()]
param(
    [string]$Owner = 'SimonBarnett',
    [string]$Topic = 'priority-customer',
    [Parameter(Mandatory = $true)][string]$CustomerKey,
    [Parameter(Mandatory = $true)][string]$Folder,
    [string]$Title,
    [string]$MedatechCustNo = '',
    [string]$Company = 'live'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$launcherDir = Join-Path $repoRoot 'launcher'
$proj = Join-Path $launcherDir 'PriorityAgent.csproj'
if (-not (Test-Path -LiteralPath $proj)) {
    Write-Error "PriorityAgent project not found at $proj"
}

$exe = Join-Path $launcherDir 'bin\Release\net8.0\PriorityAgent.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    dotnet build $proj -c Release --nologo -v q | Out-Null
}

$key = $CustomerKey.Trim().ToLowerInvariant()
$fold = $Folder.Trim()
if (-not $Title) { $Title = $fold }

$argList = @(
    '--tool', 'new-customer-repo',
    '--owner', $Owner,
    '--topic', $Topic,
    '--customer-key', $key,
    '--folder', $fold,
    '--title', $Title,
    '--medatech-cust-no', $MedatechCustNo,
    '--company', $Company
)
& $exe @argList
exit $LASTEXITCODE