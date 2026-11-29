# Vision: Priority Agent credential handoff

Feature request on SimonBarnett/priority-mcp. Shape stays the existing app.

## Objective

The launcher stores the operator's Priority credentials and starts the agent. The agent, not the launcher, opens OData and runs the deterministic tools.

LOCKED

## Success

| id | metric | target | how measured | fail-when |
|----|--------|--------|--------------|-----------|
| S1 | Launcher OData or gitcust calls before the agent process starts | 0 | `launcher.Tests` start-path fixture asserts `ODataCustomerFetcher` and `NewCustomerGitcustFlow` call count is 0 | Any OData GET or POST, or a `/gitcust` POST, runs before the agent process starts |
| S2 | Fixture password in launcher logs and stdout | 0 occurrences | `launcher.Tests` scans log lines and stdout for the fixture password | The fixture password appears in a log line, stdout, or a committed file |
| S3 | New-customer repo tool | 1 create, then a no-op when the repo exists | `launcher.Tests` stub of `CustomerRepoSeed` records one private create with topic `priority-customer` and the seed files, then a second call that does not create | The launcher still calls `CustomerRepoSeed`, or the tool creates a public repo |
| S4 | Deterministic reads | 1 record or a typed not-found for each of SO, SC, and PR | `tools/Get-MedatechWork.ps1` with CredMan `CE/Priority/Medatech` and an id of `SO`, `SC`, or `PR` plus digits; WBS is `ZEMG_WBS` on the SO row only | A second OData client is added, a missing key is reported as success, or WBS is read from an SC or PR row |

## Shape

Primary: app

The product is the Priority Agent app. OData and GitHub are delivery.

LOCKED

## Stack

Default: the existing Priority Agent launcher (C# / .NET) plus the in-repo deterministic Priority tools the agent already calls.

Why: the handoff stays inside the app that already stores credentials and starts the CLI.

Why-not: a new service or a website would add a second place that holds the password.

LOCKED

## Architecture

The launcher process is the trust boundary for the password prompt. It writes the secret to the existing local store and does not open a socket. The agent process reads that store and calls deterministic tools. Those tools own OData and the GitHub repo create.

```
operator
  -> launcher (prompt, store secret, start CLI)
       -> agent
            -> odata session tool
            -> customer repo tool (private repo + seed + gitcust)
            -> tools/Get-MedatechWork.ps1 (CS, SC, SO, PR)
```

LOCKED

## Screens

HTML mocks for the credential prompt. No PNGs.

| id | file | state |
|----|------|-------|
| M1 | docs/mocks/priority-agent-credential-handoff/home.html | user and password fields, Continue |
| M2 | docs/mocks/priority-agent-credential-handoff/empty.html | both fields blank, Continue disabled |
| M3 | docs/mocks/priority-agent-credential-handoff/error.html | store failed, password not shown |

## Digest

Parent plus six small FRs. On approval, park every issue with the docs PR, harvest, and merge.

1. Launcher handoff. Credentials in, agent process out. S1 and S2.
2. OData session tool. Typed failure on 401 and on timeout. No secret in the result.
3. New-customer repo tool. S3.
4. Sales-order read. Agent calls `tools/Get-MedatechWork.ps1 -Id SO…`. S4. WBS is `ZEMG_WBS` on that row.
5. Service-call read. Agent calls the same script with `-Id SC…`. No WBS column.
6. Project read. Agent calls the same script with `-Id PR…`. No WBS column.

The reader shipped in PR #926. These three FRs bind the agent to that script. They do not add another OData client. The launcher writes CredMan `CE/Priority/Medatech` and does not call the script itself. The traderscoffee SC263625 notes PR stays open and is not part of this digest.

## Out of scope

- A new GitHub product repo, an MSI, or a CLI installer.
- Form Prep gates (`EXECPREPLOCK`, `LASTPREPDATE`, allowLive).
- CE estate and Day Works.
- Implementing the tools in the park turn.

## LOCKED

- Objective, Success S1-S4, Shape app, Stack, Architecture, Screens, Digest list.

## UNKNOWN

- None for this pack.
