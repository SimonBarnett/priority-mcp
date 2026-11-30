# MRB #978 pin: harvest-agent-skills procSmokeReply whitelist / dump files lesson (FR-851 smoke).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$skill = Join-Path $root '.grok\skills\harvest-agent-skills\SKILL.md'
$raw = [System.IO.File]::ReadAllBytes($skill)
if ($raw.Length -ge 3 -and $raw[0] -eq 0xEF -and $raw[1] -eq 0xBB -and $raw[2] -eq 0xBF) {
    Write-Error 'SKILL.md has UTF-8 BOM'
}
$text = [System.Text.Encoding]::UTF8.GetString($raw)
$needle = 'procSmokeReply whitelist keeps walkSteps off agent stdout; dump files hold full walk'
if (-not $text.Contains($needle)) { Write-Error 'harvest-agent-skills missing procSmokeReply stdout whitelist lesson' }
$lines = @($text -split "`n" | Where-Object { $_ -like '*procSmokeReply whitelist*walkSteps off agent stdout*' })
if ($lines.Count -ne 1) { Write-Error ("expected one contiguous lesson line, got {0}" -f $lines.Count) }
$line = ([string]$lines[0]).TrimStart()
if (-not $line.StartsWith('- ')) { Write-Error ("orphan/splice: {0}" -f $line) }
if ($text -notmatch 'harvest-tip:intake-in_5c4c43867377476f') {
    Write-Error 'missing harvest-tip marker for in_5c4c43867377476f'
}
Write-Host 'PASS Test-Mrb978-ProcSmokeReplyHarvest'