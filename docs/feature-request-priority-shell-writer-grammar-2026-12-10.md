# Shell writer grammar library

Issue: #1114. Depends-on: #1113.

## Goal

A .NET 8 library emits UTF-16 LE BOM bytes for one upgrade shell from a spec.

## Shape

LOCKED

Primary: app

## Success

| id | metric | target | how measured | fail-when |
| --- | --- | --- | --- | --- |
| S1 | Envelope bytes | DBI and BRING specs emit FF FE and the decoded Begin, Title, blocks, and End | `dotnet run --project launcher.Tests/PriorityAgent.Tests.csproj -c Release` job validate, test ShellGrammar | Test missing or bytes are UTF-8 |

## Stack

.NET 8 class library beside the launcher.

## Architecture

The library does not open a file and does not talk to Priority.

```mermaid
flowchart LR
  spec[Spec] --> lib[Grammar library]
  lib --> bytes[UTF-16 bytes]
```
