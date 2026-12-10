# priority-shell.exe happy path

Issue: #1116. Depends-on: #1113 #1114 #1115.

## Goal

One command reads JSON and writes one `.sh` whose decoded text matches a golden.

## Shape

LOCKED

Primary: app

## Success

| id | metric | target | how measured | fail-when |
| --- | --- | --- | --- | --- |
| S1 | CLI golden | Exit 0, JSON stdout, FF FE file equals golden | `dotnet run --project launcher.Tests/PriorityAgent.Tests.csproj -c Release` job validate, test ShellWriterCli | Golden differs or stdout is prose |

## Stack

.NET 8 console exe priority-shell.exe.

## Architecture

The CLI calls the grammar library and writes --out. It does not install the shell.

```mermaid
flowchart LR
  json[JSON spec] --> exe[priority-shell.exe]
  exe --> sh[NN.sh]
  exe --> stdout[JSON stdout]
```
