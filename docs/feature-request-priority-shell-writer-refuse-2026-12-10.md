# priority-shell.exe refusal

Issue: #1117. Depends-on: #1113 #1116.

## Goal

A bad spec exits non-zero and leaves no output file.

## Shape

LOCKED

Primary: app

## Success

| id | metric | target | how measured | fail-when |
| --- | --- | --- | --- | --- |
| S1 | Refusal | Missing title, empty steps, bad kind, unclosed EOF, and unsafe id each leave no file | `dotnet run --project launcher.Tests/PriorityAgent.Tests.csproj -c Release` job validate, test ShellWriterRefuse | Exit 0 or a partial .sh remains |

## Stack

Same exe as the happy path.

## Architecture

Refusal runs before the file is committed to disk. A partial file is deleted.

```mermaid
flowchart LR
  bad --> exe
  exe --> code
  exe --> none
```
