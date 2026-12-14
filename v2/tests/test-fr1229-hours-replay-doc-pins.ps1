# FR #1229: agent docs state open hours replay may update project/description.
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$fail = @()

function Require-Match([string]$Path, [string]$Pattern, [string]$Label) {
    if (-not (Test-Path -LiteralPath $Path)) {
        $script:fail += "missing $Path"
        return
    }
    $t = Get-Content -LiteralPath $Path -Raw -Encoding UTF8
    if ($t -notmatch $Pattern) { $script:fail += $Label }
}

$rules = Join-Path $repo 'launcher\agent-rules.md'
$logMd = Join-Path $repo 'docs\skill-sources\hours\hours-log-work-session.md'
$correctMd = Join-Path $repo 'docs\skill-sources\hours\hours-correct.md'
$skillLog = Join-Path $repo '.grok\skills\hours-log-work-session\SKILL.md'
$skillCorrect = Join-Path $repo '.grok\skills\hours-correct\SKILL.md'

foreach ($p in @($rules, $logMd, $correctMd, $skillLog, $skillCorrect)) {
    Require-Match $p 'FR #1229' "missing FR #1229 in $p"
    Require-Match $p '(?i)open' "missing open-replay note in $p"
    Require-Match $p 'project' "missing project in $p"
    Require-Match $p 'description' "missing description in $p"
}

if ($fail.Count -gt 0) {
    Write-Output ('FAIL fr1229 doc pins: ' + ($fail -join '; '))
    exit 1
}
Write-Output 'PASS fr1229 doc pins'
exit 0