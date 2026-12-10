# Vendor contract: Priority agent for bob-ear

Contract version: 1

Canonical URL: https://github.com/SimonBarnett/priority-mcp/blob/main/docs/vendor-contract-bob-ear.md

## BOB-50

Agents > Priority starts `PriorityAgent.exe`.

The tray must start the **newest** installed build, not a stale copy under `%InstallRoot%\vendor\priority` when a newer `D:\tools\PriorityAgent*` (or `PRIORITY_AGENT_EXE`) exists. Resolve with `PriorityAgent.exe --print-newest-install` (FR #1026) or the same rules in `InstallPathDiscovery` (`PRIORITY_AGENT_EXE`, `PRIORITY_AGENT_TOOLS_ROOT`, versioned `PriorityAgent*` folders, then the running path). The MSI/vendor pin is updated on bob-ear install; user `build.ps1 -Install` does not replace a SYSTEM-owned vendor file while the tray binary is running.

Current published build: launcher-v2.0.0

Download: https://github.com/SimonBarnett/priority-mcp/releases/download/launcher-v2.0.0/PriorityAgent.exe

Checksum: https://github.com/SimonBarnett/priority-mcp/releases/download/launcher-v2.0.0/PriorityAgent.exe.sha256

Icon path for the tray: `launcher/priority.ico`

## BOB-55

The bob-ear MSI includes that same `PriorityAgent.exe` plus the embed unit `embed/bob-ear/` (PRI-06, contract version 1). The MSI does not include the Plan agent.

Depends-on: PRI-06 (SimonBarnett/priority-mcp#737).
