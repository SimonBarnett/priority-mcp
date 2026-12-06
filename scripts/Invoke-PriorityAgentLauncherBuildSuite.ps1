#Requires -Version 5.1
<#
.SYNOPSIS
  BUILD suite: publish PriorityAgent + FakeCli and run launcher acceptance tests.
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = ''
)
$ErrorActionPreference = 'Stop'
if (-not $RepoRoot) {
    $RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
}
$dotnet = if (Test-Path -LiteralPath 'D:\dotnet\dotnet.exe') { 'D:\dotnet\dotnet.exe' } else { 'dotnet' }
Push-Location $RepoRoot
try {
    . (Join-Path $RepoRoot 'launcher\Get-LauncherReleaseVersion.ps1')
    $v = Get-LauncherReleaseVersion -Tag '' -Fallback '1.0.0'
    $file = Get-LauncherFileVersion -Version $v
    $sha = ''
    try { $sha = (git -C $RepoRoot rev-parse HEAD 2>$null).Trim() } catch { $sha = '' }
    $info = Get-LauncherInformationalVersion -Version $v -Sha $sha

    & $dotnet publish launcher/PriorityAgent.csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:Version=$v -p:FileVersion=$file -p:InformationalVersion=$info `
        -o launcher/out
    if ($LASTEXITCODE -ne 0) { throw "PriorityAgent publish failed: $LASTEXITCODE" }

    & $dotnet publish launcher.Tests/FakeCli/FakeCli.csproj -c Release -r win-x64 -o launcher.Tests/FakeCli/out
    if ($LASTEXITCODE -ne 0) { throw "FakeCli publish failed: $LASTEXITCODE" }

    $env:PRIORITY_AGENT_TEST_EXE = Join-Path $RepoRoot 'launcher/out/PriorityAgent.exe'
    $env:PRIORITY_AGENT_TEST_CLI_DIR = Join-Path $RepoRoot 'launcher.Tests/FakeCli/out'
    & $dotnet run --project launcher.Tests/PriorityAgent.Tests.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw "PriorityAgent.Tests failed: $LASTEXITCODE" }

    $help = & $env:PRIORITY_AGENT_TEST_EXE --help | Out-String
    if ($help -notmatch [regex]::Escape('--dry-run')) { throw 'Help does not list --dry-run' }
    foreach ($option in @('--airc', '--no-airc', '--airc-console')) {
        if ($help -match [regex]::Escape($option)) { throw "Help still lists removed option $option" }
    }
} finally {
    Pop-Location
}