# Shell writer golden fixtures

Issue: #1115. Depends-on: #1113.

## Goal

Two decoded golden texts and a SHA-256 manifest live in the repo.

## Shape

LOCKED

Primary: app

## Success

| id | metric | target | how measured | fail-when |
| --- | --- | --- | --- | --- |
| S1 | Fixture hashes | dbi-min.txt and bring-min.txt match SHA256SUMS | `dotnet run --project launcher.Tests/PriorityAgent.Tests.csproj -c Release` job validate, test ShellFixtures | Hash mismatch or files missing |

## Stack

Text fixtures under tests/fixtures/shell-writer. No new runtime.

## Architecture

Fixtures are the contract the CLI compares against. They do not call Priority.

```mermaid
flowchart LR
  dbi[dbi-min.txt] --> sums[SHA256SUMS]
  bring[bring-min.txt] --> sums
  sums --> test[ShellFixtures]
```
