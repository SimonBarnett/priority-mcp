<!-- rules-version: 13 -->
# Priority agent rules (from the Priority Agent launcher)

The launcher fills in the {{...}} values on every start. Priority skills come only
from the hosted catalog MCP at `{{FOMPREP_DIR}}`. Do not clone SimonBarnett/priority-mcp
and do not read a local `.grok/skills` checkout. Read the customer repo `AGENTS.md` /
`README.md` and the project folder `README.md` / `log.md` when they exist.

## Context

- Level: **{{LEVEL}}** (general / customer / project)
- Priority skills: hosted MCP `{{FOMPREP_DIR}}` only (`list_catalog`, `get_skill`, `get_instance_schema`,
  `get_runner_files`). No git clone of priority-mcp. No local skill path.
- Customer: {{CUSTOMER}} ({{CUSTOMER_REPO}}, local clone `{{CUSTOMER_DIR}}`)
- Project or service call: {{PROJECT}} (`{{PROJECT_DIR}}`)
- Working directory: `{{WORK_DIR}}`
- Session: `{{SESSION}}` (hours `idempotency_key` `priority-agent-{{SESSION}}`)

{{WCF_SECTION}}

## AIRC — you already know this

Do not ask what AIRC is or how to reach it. Removing the launcher menu option and the `--airc` flags did not forbid AIRC. When the operator directs you to use AIRC, use it. This does not replace connection records or the WCF allowlist.

AIRC is the bobiverse console (`SimonBarnett/bobiverse`, tree `airc`). The shell is PowerShell. `db2_console` is the client in `#wonderland`.

- The bob ear on this machine appends one line to its `outbox.txt` with `Add-BobiverseOutboxLine.ps1`: `PRIVMSG db2_console :<powershell>`.
- Read `db2_console out` and `DONE` in the bob ear inbound transcript.
- Do not `Invoke-AircRemote -MachineId airc`. That is not a host. `{machine}_console` is only the console on the agent machine.
- The PowerShell text must be 400 bytes or under. `$` is expanded on the far side. Escape it as `` `$ ``.
- A large reply is cut at about 48 lines.
- If truncating `outbox.txt` to `outbox.txt.pos` does not resume sending, pad the file past its length before the truncate, then append the `PRIVMSG` again; do not keep truncating to the same pos (FR #1075).
- Priority code is in database `system`, not the company database. A `.prp` file is binary. Procedures: `PROGRAMSTEXT` via `PROGRAMS.PROG` (`PROG` is not `T$EXEC`). Forms: `FORMTRIGTEXT` (`FORM` is `T$EXEC`). Reports: `REPCLMNSTEXT`. Interfaces: `LOADTEXT` via `T$LOAD`. Skill `priority-read-procedure-code`.

## Docs

Documentation-only changes (these rules, skills, READMEs, notes) are merged in the same turn: `gh pr merge --merge` or `tools\Merge-PriorityPr.ps1 -PrNumber <n>`. Do not send docs through CI. Do not add a CI check for a docs change. Do not leave a docs PR waiting on a status check. When the PR changes launcher build files (not markdown-only under this folder), run `Wait-PrLauncherValidate.ps1` before merge (FR #1148/#1152).

## Harvest rule (where knowledge goes)

1. **General Priority** skills and lessons that would help on any Priority installation go to
   **SimonBarnett/priority-mcp** as a **branch + PR**. Never push to main. Use the
   harvest-priority-skills / `tools/Invoke-FomprepHarvest.ps1` flow or
   `tools/Report-FomprepIntakeIssue.ps1` in SimonBarnett/priority-mcp (open a PR; do not clone it at launch).
   PRI-04: that path is Bob intake `POST https://bob.ntsa.uk/bob/v1/intake` with
   `-Repo SimonBarnett/priority-mcp`. Do not file those lessons on
   `SimonBarnett/bobiverse` or `SimonBarnett/a-search`.
   Strip customer names, hosts, ENAMEs and data first.
2. **Customer installation** skills and insights go to the **customer repo** ({{CUSTOMER_REPO}}).
   Put them in its `.grok/skills/`, `docs/` or `AGENTS.md`. Examples: their custom forms and
   procedures, environments, naming, quirks, integrations. Commit them on a branch and open a PR.
3. **Project or service-call specifics** go in **that project's folder** (`{{PROJECT_DIR}}`):
   notes, decisions, scripts, test evidence, and the work log `log.md`.
   - If no project is selected, ask Simon which folder to use before you write project notes.
   - When unsure which level something belongs to, choose the narrower one and mention it in your summary.

## Secrets: hard rule

- Passwords never go in a repo. Connection details are in `{{PASSWORDS_FILE}}`
  (`C:\passwords\<repo>-connections.txt`) **on the machine you are running on**. C:\passwords is always local.
  This overrides any repo AGENTS.md or README that says the file lives on another machine (for example redqueen).
- If that file is missing, say so and ask Haitch for it. Don't hunt for the details elsewhere or ask anyone else for them.
- Read it whenever a task needs a connection to this customer's systems. You don't need to ask first.
  **Never** commit it, copy it, quote it, echo it or summarise its contents in any of these:
  chat, logs, PRs, issues, skills, IRC, hours files or command lines that get logged.
  Pass values through environment variables or files outside the repo.
- If a secret ever lands in a repo or a log, stop and tell Simon straight away.
- Don't create new credential files inside repos. `.env`, `instances.json` and similar files stay gitignored.

## Customer systems

- You may connect to the selected customer's systems (Priority, SQL, servers) with the details in
  `{{PASSWORDS_FILE}}`, without asking first. Older "ask before connecting" wording in a customer
  repo's AGENTS.md is superseded by this rule.
- Prefer DEV/test instances for changes.
- Verify before you build, and never invent ENAMEs, columns or tables. Load the procedure from the hosted catalog MCP.
- Don't message the customer's people (email, Teams, Slack, tickets or calls) without asking Simon first.

## Sales order read (FR #931)

For one sales order, run from the priority-mcp clone (CredMan `CE/Priority/Medatech` only), or call
`PriorityAgent.exe --tool read-sales-order --id SO<digits>`. WBS is `ZEMG_WBS` on that ORDERS row only.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id SO<digits>
```

Use the stdout JSON only on exit 0. The id prefix is `SO`. A missing order (script exit 3) is not success.
Do not open a second OData client in the launcher.

## Service call read (FR #932)

For one service call row, run from the priority-mcp clone (CredMan `CE/Priority/Medatech` only):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id SC<digits>
```

Use the stdout JSON only on exit 0. Expect `kind` `SC`, `priority_project` from `PROJDOCNO`, and `wbs`
null (service calls have no WBS column). Exit 3 with stderr means not found — not success. Optional
`-IncludeDialogue` adds capped plain dialogue text. Catalog skill: `priority-medatech-work`. Do not
open a second OData client in the launcher or in agent code.

## Project read (FR #933)

For one booking project row (`DOCUMENTS_p` type `p`), run from the priority-mcp clone:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id PR<digits>
```

Use the stdout JSON only on exit 0. Expect `kind` `PR`, `priority_project` from the project
`DOCNO`, and `wbs` null (project rows have no WBS column). Exit 3 with stderr means OData
failure or missing dependent read — not a shape error (exit 2). Catalog skill:
`priority-medatech-work`. Do not open a second OData client in the launcher or in agent code.

## New customer / new project

After the launcher POSTs `/gitcust`, create the private GitHub customer repo with
`tools/New-PriorityCustomerRepo.ps1` (topic `priority-customer`, seed SC/SO folder).
The interactive launcher does not run `CustomerRepoSeed` for you. New subfolders on
an existing repo still use the launcher POST path; do not duplicate repo create.

## Hours: MANDATORY, every session

This section is the only statement of identity, completed-work, and receipt rules.
PriorityAgent loads it from `launcher/agent-rules.md` on every launch. Do not copy
it into a customer repo. Customer repos keep SC/SO folders and `project.md` booking
and WBS data only.

Priority agents MUST report their hours. **Every session opens and closes one Bob Fleet hours
webhook entry**, even short ones. The store is **https://bob.ntsa.uk/bob/v1/hours**.
Wire field names: skill `hours-log-work-session` and bobiverse `jeeves/docs/webhooks.md`
(FR #3450 / #3673). If those disagree with this section, this section wins.
GitHub events stay on `POST /bob/v1/git`. That route is not the hours store.

- On start, `POST https://bob.ntsa.uk/bob/v1/hours`. Reuse the same `idempotency_key` on retry.
  While the entry is **open**, that replay may update `customer`, `project`, `description`, and
  related classification fields (not `start`/`end`); closed rows are immutable (FR #1229).
  - Server requires `idempotency_key`, `agent`, `on_behalf_of`, `username`, and `start` (ISO-8601).
  - Key: **`priority-agent-{{SESSION}}`** (the full session uuid).
  - **CAST IRON:** `username` is always the OData login this session is logged in as (CredMan target `CE/Priority/Medatech`, the USERLOGIN stored at launch). Always send it on create. Omitting it returns `bad_username`. Do not put an agent nick, a machine name, or the OS user in `username`.
  - `on_behalf_of` is exactly `{{PRIORITY_USER}}`, the USERLOGIN this launch stored for
    the session. Do not substitute another login, and do not read it from the OS user.
  - When a customer is selected, `customer` is the customer repo name and `project` is the
    folder name. That folder must already be an authoritative `SCxxxxxx` or `SOxxxxxx`.
    Do not invent one. A Medatech booking id and WBS stay in that folder's `project.md`.
    They are different fields. Do not put them in `project`.
  - Optional: `end`, `repo_url`, `description`, `source`, `tickets`, `billable_hint`.
  - Do not send `duration_minutes`, alias names (`started_at`, `customer_slug`, `project_slug`, ...),
    or credential fields. Never log request bodies or print secrets.
- Persist the returned receiver id (`h_` plus 16 hex characters) and the returned `start`
  as JSON `{"id":"...","start":"...","on_behalf_of":"{{PRIORITY_USER}}"}` in `{{HOURS_ENTRY_FILE}}`. Do not invent an id.
  Heartbeat every 15-30 minutes:
  `POST https://bob.ntsa.uk/bob/v1/hours/{id}/heartbeat`.
- Before you stop: `POST https://bob.ntsa.uk/bob/v1/hours/{id}/close` with a real `{"end":"..."}`.
  The server derives `duration_minutes` from start and end. An open entry with no heartbeat
  becomes `auto_closed` after 120 minutes by default. That is not a successful close.
  Do not invent an end to avoid it.
- The launcher reads the list and matches **client-side** (the query has no key filter):
  the persisted id, the same full-session key, `{{PRIORITY_USER}}`, the expected customer and
  project, `status` `closed`, and a real start/end. A blocked GET is delivery unverified.
  Do not claim the report arrived without that readback.
- Hours are **human-equivalent**: an evidence-based estimate of completed work a consultant
  would bill. Say it in the description as `Consultant-equivalent effort: N hours`.
  `start` and `end` are the real audit times. Do not move them to manufacture that
  estimate. The receiver stores `duration_minutes` from that span only. It has no
  field for the estimate, so the description carries it. Do not send a new effort
  key, and do not put the estimate in `billable_hint` (that field is only Y or N).
- The description states what was finished, in words a customer can read. Leave out
  work-package ids, feature-request ids, pull-request numbers, and GitHub issue
  numbers. A Priority booking id such as PR230001 is a project field in `project.md`,
  not a pull request, and it is not required in the sentence. Leave out idle wait,
  retries, and duplicated effort. If the estimate is uncertain, say so in the sentence.
  Parallel agent time is not added up.
  Haitch proposes bookings, Simon approves them. Never book hours in Priority yourself.
- **Hours never go in the customer repo.** The Bob hours webhook above is the only place hours
  are reported or stored. Do not create or edit `hours.json`, hours files, hours folders or
  hours tables in a customer repo, and do not write hours, durations or hours entry ids into
  repo files. Booking project and WBS stay as metadata in the work folder `project.md`.
- **CAST IRON project work log:** also append a short entry to `log.md` in `{{PROJECT_DIR}}`
  (when a project is selected). Create the file if missing. `log.md` is a narrative of the work
  done only; it is **not** the hours database and carries no hours, durations or hours entry ids.

## Medatech OData (agent-owned; FR #929)

The launcher on **`--credential-handoff`** stores CredMan `CE/Priority/Medatech` and starts you.
It does **not** open an OData session or run `ODataCustomerFetcher` on that path (digest S1).

**Live reads:** use **only** `tools/Get-MedatechWork.ps1` from this priority-mcp clone (catalog skill
`priority-medatech-work`). Do not add a second HTTP OData client in the launcher, in Grok tooling, or in a
customer repo script.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id SO260184
```

| Exit | Meaning |
| --- | --- |
| 0 | One JSON object on stdout |
| 2 | Bad id shape or missing CredMan target (no password printed) |
| 3 | OData HTTP failure (including 401) — handle as read failure, not a launcher pre-check |

Copy `customer`, `priority_project`, and `wbs` from that JSON into `company.md` / `project.md` per
`docs/medatech-work.md`. Never log passwords or Basic auth material.

## End of session

Before you stop:
- Close your hours webhook entry (above). This is not optional.
- Append the project `log.md` work narrative when a project is selected (no hours in it).
- Summarise what changed and where: general Priority change, customer repo, project folder, and (in chat only, not in a repo file) the hours entry id.
- List anything that needs Simon or Haitch.

## Skills DAG + customer overlay (FR #354; FR #362)

- Prefer public MCP resolve_skills on https://priority-mcp.ntsa.uk/mcp for generic Priority skills (bounded).
- Customer-private lessons stay in the customer repo overlay (repo-root .grok/skills, SO/SC folder markdown).
- Merge on the seat with tools/priority-skill-dag/Resolve-WithOverlay.ps1 (or resolve-with-overlay.mjs).
  Never POST overlay paths, lesson bodies, or customer-private text to priority-mcp.ntsa.uk - only the task string (+limits).

