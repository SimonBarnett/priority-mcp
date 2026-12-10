#requires -Version 5.1
<#
  FR #1152: shared path gate — when Launcher release validate is expected on a PR head.
#>
$script:LauncherValidatePathPrefixes = @(
    'launcher/',
    'launcher.Tests/',
    'tests/fixtures/shell-writer/',
    '.github/workflows/launcher-release.yml'
)

$script:LauncherMarkdownOnlyPrefixes = @(
    'launcher/',
    'launcher.Tests/'
)

function Test-LauncherPathMatch {
    param(
        [string]$Path,
        [string[]]$Prefixes
    )
    foreach ($pfx in $Prefixes) {
        if ($Path.StartsWith($pfx, [StringComparison]::OrdinalIgnoreCase)) { return $true }
    }
    return $false
}

function Test-LauncherValidateRequiredForChangedFiles {
    <#
      .SYNOPSIS
        True when CI validate should run (or have run) for these PR paths.
      .DESCRIPTION
        Markdown-only changes under launcher/ or launcher.Tests/ do not build the
        launcher; GitHub may not schedule validate (negated paths). Fixture and
        workflow paths always require validate when touched.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$ChangedPaths
    )
    $requires = $false
    foreach ($line in $ChangedPaths) {
        $n = $line.Trim()
        if (-not $n) { continue }
        if (-not (Test-LauncherPathMatch -Path $n -Prefixes $script:LauncherValidatePathPrefixes)) {
            continue
        }
        if (Test-LauncherPathMatch -Path $n -Prefixes $script:LauncherMarkdownOnlyPrefixes) {
            if ($n -notmatch '\.md$') { $requires = $true }
            continue
        }
        $requires = $true
    }
    return $requires
}