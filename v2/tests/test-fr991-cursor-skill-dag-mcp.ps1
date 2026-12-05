# FR-991: Cursor cloud seats need committed .cursor/mcp.json for skill-dag MCP registration.
# Run: powershell -NoProfile -File .\v2\tests\test-fr991-cursor-skill-dag-mcp.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$mcpPath = Join-Path $repo '.cursor\mcp.json'
$agentsPath = Join-Path $repo 'AGENTS.md'
$fail = @()

if (-not (Test-Path -LiteralPath $mcpPath)) {
    $fail += 'missing .cursor/mcp.json at repo root'
} else {
    $raw = Get-Content -LiteralPath $mcpPath -Raw -Encoding UTF8
    try {
        $doc = $raw | ConvertFrom-Json
    } catch {
        $fail += ('.cursor/mcp.json invalid JSON: ' + $_.Exception.Message)
        $doc = $null
    }
    if ($doc) {
        $servers = $doc.mcpServers
        if (-not $servers) { $fail += 'mcpServers object missing' }
        elseif (-not $servers.'skill-dag') { $fail += 'mcpServers.skill-dag missing' }
        else {
            $url = [string]$servers.'skill-dag'.url
            if ($url -ne 'https://bob-mcp.ntsa.uk/mcp') {
                $fail += ('skill-dag url must be https://bob-mcp.ntsa.uk/mcp (got ' + $url + ')')
            }
            if ($servers.'skill-dag'.command) {
                $fail += 'skill-dag must be remote HTTP only (no command/stdio)'
            }
        }
    }
    $bytes = [System.IO.File]::ReadAllBytes($mcpPath)
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $fail += '.cursor/mcp.json has UTF-8 BOM'
    }
}

if (-not (Test-Path -LiteralPath $agentsPath)) {
    $fail += 'missing Agents.md'
} else {
    $agents = Get-Content -LiteralPath $agentsPath -Raw -Encoding UTF8
    if ($agents -notmatch 'bob-mcp\.ntsa\.uk/mcp') {
        $fail += 'Agents.md missing bob-mcp.ntsa.uk/mcp Cursor registration note'
    }
    if ($agents -notmatch '\.cursor/mcp\.json') {
        $fail += 'Agents.md missing .cursor/mcp.json Cursor registration note'
    }
}

if ($fail.Count -gt 0) {
    Write-Host 'FAIL FR-991 cursor skill-dag MCP registration'
    $fail | ForEach-Object { Write-Host ("  - " + $_) }
    exit 1
}

Write-Host 'PASS FR-991 cursor skill-dag MCP registration'
exit 0