#Requires -Version 5.1
<#
.SYNOPSIS
  FR priority-mcp#999: pack Priority Agent release artifacts only (exe + sidecars).
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = '',
    [Parameter(Mandatory)]
    [string]$OutDir,
    [Parameter(Mandatory)]
    [string]$Version
)
$ErrorActionPreference = 'Stop'
if (-not $RepoRoot) {
    $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
}
$proj = Join-Path $RepoRoot 'launcher\PriorityAgent.csproj'
$agents = Join-Path $RepoRoot 'AGENTS.md'
$verHelper = Join-Path $RepoRoot 'launcher\Get-LauncherReleaseVersion.ps1'
if (-not (Test-Path -LiteralPath $proj)) { throw "missing $proj" }
if (-not (Test-Path -LiteralPath $agents)) { throw "missing AGENTS.md" }

$msiVersion = $Version.Trim().TrimStart('v', 'V')
if ($msiVersion -notmatch '^\d+\.\d+\.\d+$') {
    throw "VERSION '$Version' is not major.minor.patch for Priority Agent pack"
}

. $verHelper
$fileVer = Get-LauncherFileVersion -Version $msiVersion
$sha = ''
try { $sha = (git -C $RepoRoot rev-parse HEAD 2>$null).Trim() } catch { $sha = '' }
$info = Get-LauncherInformationalVersion -Version $msiVersion -Sha $sha

$stage = Join-Path $RepoRoot 'release-pack-staging'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$dotnet = if (Test-Path -LiteralPath 'D:\dotnet\dotnet.exe') { 'D:\dotnet\dotnet.exe' } else { 'dotnet' }
& $dotnet publish $proj --configuration Release --runtime win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:Version=$msiVersion -p:FileVersion=$fileVer -p:InformationalVersion=$info `
    --output $stage
if ($LASTEXITCODE -ne 0) { throw "dotnet publish exit $LASTEXITCODE" }

$exe = Join-Path $stage 'PriorityAgent.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'PriorityAgent.exe missing after publish' }

$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
$sidecarName = 'PriorityAgent.exe.sha256'
$sidecar = Join-Path $stage $sidecarName
"$hash  PriorityAgent.exe" | Set-Content -Path $sidecar -Encoding ascii -NoNewline
Add-Content -Path $sidecar -Value ''
$sidecarHash = ((Get-Content -LiteralPath $sidecar -Raw) -split '\s+')[0]
if ($sidecarHash -ne (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()) {
    throw 'PriorityAgent.exe SHA-256 sidecar verification failed'
}

Copy-Item -LiteralPath $agents -Destination (Join-Path $stage 'priority-agent-AGENTS.md') -Force

$forbidden = @('jeeves-', 'bob-', 'airc-', 'JeevesAgent', '.msi')
Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object {
    foreach ($needle in $forbidden) {
        if ($_.Name -like "*$needle*") {
            throw "priority-mcp pack must not emit $($_.Name) (FR #999)"
        }
    }
}

foreach ($name in @('PriorityAgent.exe', 'PriorityAgent.exe.sha256', 'priority-agent-AGENTS.md')) {
    Copy-Item -LiteralPath (Join-Path $stage $name) -Destination (Join-Path $OutDir $name) -Force
}

$commit = ''
try {
    $commit = (git -C $RepoRoot rev-parse HEAD).Trim()
} catch {
    $commit = 'unknown'
}
$manifest = @{
    repo          = 'SimonBarnett/priority-mcp'
    tag           = "v$msiVersion"
    source_commit = $commit
    exe_sha256    = $hash
    pack_time_utc = [DateTime]::UtcNow.ToString('o')
}
$manifestPath = Join-Path $OutDir 'PriorityAgent.MANIFEST.json'
$manifest | ConvertTo-Json -Compress | Set-Content -LiteralPath $manifestPath -Encoding utf8

Write-Host "INFO Priority Agent release pack at $OutDir (v$msiVersion)"