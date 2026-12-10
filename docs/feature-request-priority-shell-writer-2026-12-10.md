# Priority shell writer

An agent hands a structured spec to one Windows binary and gets one install-ready Priority upgrade `.sh`.

Repo: SimonBarnett/priority-mcp. Digest: #1113.

## Shape

LOCKED

Primary: app

## Success

| id | metric | target | how measured | fail-when |
| --- | --- | --- | --- | --- |
| S1 | Install encoding | Output starts FF FE and decodes to the golden envelope | `dotnet run --project launcher.Tests/PriorityAgent.Tests.csproj -c Release` in workflow Launcher release job validate | File is UTF-8 or decoded text differs |
| S2 | Refuse bad specs | Exit non-zero and no output file | same command, ShellWriterRefuse | Exit 0 or a partial .sh remains |
| S3 | Agent contract | Stdout is one JSON object path, sha256, bytes, upgradeId | same command, ShellWriterCli | Success is only a console sentence |

## Stack

.NET 8 console exe `priority-shell.exe`, same SDK as PriorityAgent. Not a Node script and not Python: fleet seats already build the launcher with dotnet, and Install Upgrade treats the `.sh` as a binary file.

## Architecture

The writer is offline. BRING bodies are passed through. DBI text is checked for a closed EOF block only.

The agent sends a spec. The writer returns a file and a result.

```mermaid
flowchart LR
  agent --> writer
  writer --> file
  writer --> agent
```

Out of scope: UPGRADES and UPGNOTES inserts, Prepare Upgrade, Install Upgrade, generating BRING dumps, and a UI.

## Children

| issue | title |
| --- | --- |
| #1114 | Grammar library |
| #1115 | Golden fixtures |
| #1116 | CLI happy path |
| #1117 | Refusal |
