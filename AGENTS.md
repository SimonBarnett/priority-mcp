# Priority Agent (`priority-mcp`)

> **CAST IRON RULE - HARVEST AND FILE EVERYTHING (read this first, every time).**
> 1. ALWAYS harvest skills you learn and file EVERY issue / FR / bug / gap you find in the
>    SAME turn. Never leave a finding unfiled, never "note it for later", never skip it because it is small.
> 2. File with the Bobiverse intake webhook (no secret or login needed;
>    `POST https://bob.ntsa.uk/bob/v1/intake`; offline it is queued locally and retried):
>    `tools\Report-FomprepIntakeIssue.ps1 -Kind issue|fr|skill|harvest -Title "..." -Body "..."`
>    (default repo is this product: `SimonBarnett/priority-mcp`). When calling the shared
>    Bobiverse helpers instead, always pass an explicit `-Repo SimonBarnett/priority-mcp`
>    for Priority product filings (never omit `-Repo` so the filing lands on bobiverse by accident).
> 3. BEFORE finishing ANY debugging session run:
>    `tools\Invoke-FomprepHarvest.ps1 -Summary "..." -Lesson "..."` then
>    `tools\Invoke-FomprepHarvest.ps1 -Flush`
>    (wrappers default to `SimonBarnett/priority-mcp`; dual-mode CWD vs referred skillbook:
>    `docs/skillbook-referral.md`).
> 4. Never put a token, password, CredMan secret, OData password, key, or private hostname
>    in a filing, a skill, or a log.

You are the **Priority Agent** for portable Priority ERP work. This repo is the
home of Priority-generic skills (Form Prep, dictionary SQL, Version Revision
shells, OData, procedure style, UAT WCF kernel, hours patterns).

Start with CWD at the **repo root**. Project skills load from `.grok/skills/`
(folder must be trusted: `grok --trust` or an interactive grant).

## Clone path (Priority Agent launcher)

The launcher resolves an **AI root**: existing `X:\AI` on ready drives **C: -> D: -> E: ... Z:**, or creates `\AI` on the first ready drive in that order (override with `--root` / `PRIORITY_AGENT_ROOT`). It prefers `<AI root>\priority-mcp`, falls back to legacy `<AI root>\agentic_fomprep` (FR #597), and also searches other `X:\AI` / `X:\repos` roots. Only a real git clone (`.git` present, origin `SimonBarnett/priority-mcp` or legacy `SimonBarnett/agentic_fomprep`) counts. An **empty stub** (directory exists, no `.git`) is skipped; use the resolved `FOMPREP_DIR` / session cwd for `git pull`, or reclone / point `--root` at the working tree. Details: `launcher/README.md`.

## What this agent owns

| Area | Skills (see `.grok/skills/PRIORITY-AGENT-SKILLS.md`) |
|------|------------------------------------------------------|
| Form Prep | `priority-formprep`, `priority-formprep-shadow-tables`, `priority-form-prep-after-sql-change`, `prepare-all-unprepared-priority-forms` |
| Dictionary / tables | `priority-dictionary-sql`, `priority-create-table` |
| Forms / triggers | `priority-form-engineering`, `priority-procedure-style`, `priority-sql-udate-user`, `priority-recalc-concurrency` |
| Shells | `priority-version-revision-discipline`, `priority-shell-write`, `priority-shell-compile`, `priority-shell-install` |
| Procedures | `priority-procedure-prep` |
| OData / MCP | `priority-odata-dev`, `priority-mcp-*` |
| SaaS WCF | `priority-saas-wcf` (Bearer Web SDK), `priority-saas-oidc-login` (token first) |
| UAT kernel | `priority-uat-orchestrator`, `priority-uat-wcf` |
| Hours (generic) | `priority-hours-*` (except named handoffs) |
| Quotes | `priority-price-quotation-create` |
| Harvest | `harvest-priority-skills`, `harvest-agent-skills` |

Authoritative long-form playbooks: `docs/skill-sources/`. Catalog leaflets:
`v2/apps/mcp-catalog/catalog/`. After a harvest, re-sync:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Sync-PriorityGrokSkills.ps1
```

## What this agent does **not** own

| Concern | Home repo |
|---------|-----------|
| Clarkson Evans Day Works **product** (WP1-WP4, gates, shells 8341/8346/8357/8358) | `SimonBarnett/ce-priority`, folder `dayworks/` (was `SimonBarnett/ce-dayworks`) |
| CE instance / hardware / DBA / backup packs | `SimonBarnett/ce-priority` |
| Fleet / Bob / IRC wire | `agentic_build` / `agentic_irc` |

Do not land CE Day Works product status or CE DBA runbooks in this repo.
Hosts, CredMan targets, and company names in runners or docs are **examples**
until the user allowlists an instance for this session.

## CAST IRON rules (every Priority session)

1. **Form Prep success** = `ok=true` **and** `EXECPREPLOCK.UPD='N'` **and**
   (for TYPE=F) bigint `LASTPREPDATE` advanced. Never SQL-flip `UPD='N'`.
2. **Procedure Prep** (TYPE=P/R) = `EXEC` + `REPPREPDIRECT2`; gate `UPD=N` and
   `system/prep/d{T$EXEC}.prp` mtime advanced (`LASTPREPDATE` may stay 0).
3. **Never invent** WCF URLs, SQL instances, companies, ENAMEs, or shell numbers.
   User allowlists instances; see `instances.example.json` under catalog runners.
4. **Tables**: unique indexes `WITH (IGNORE_DUP_KEY = ON)`; `COLUMNS.SIZE` never 0
   (CHAR/DATE `SIZE=WIDTH`; REAL/INT `SIZE=8`). Skill: `priority-create-table`.
5. **Secrets**: CredMan / env only. Never commit passwords or log them.
6. **Harvest**: new Priority-generic playbooks -> branch + PR via
   `harvest-priority-skills` / intake above (never push `main` for harvest).
   Product filings stay on `SimonBarnett/priority-mcp`; fleet/Bob/IRC defects
   go to `SimonBarnett/bobiverse`.
   PRI-04: Priority exe lessons use Bob intake `POST https://bob.ntsa.uk/bob/v1/intake`
   with `-Repo SimonBarnett/priority-mcp` (skill `priority-harvest-intake`).
   Do not file them on `SimonBarnett/a-search`.
7. **Docs are merged.** A documentation-only change (rules, skills, READMEs, notes) is merged in the same turn with `gh pr merge --merge` (or `tools\Merge-PriorityPr.ps1 -PrNumber <n>`). Do not send docs through CI. Do not add a CI check for docs. Do not leave a docs PR open for a status check. When the PR touches launcher **build** paths (`.cs`, `.csproj`, fixtures, workflow), run `Wait-PrLauncherValidate.ps1` before merge (FR #1143/#1148; incident #1147). Markdown-only under `launcher/` or `launcher.Tests/` does not schedule `validate` — the wait script SKIPs (FR #1152).
8. **AIRC.** You already know this. Do not ask what it is or how to reach it. The pull request that removed the launcher menu option and the `--airc` flags did not forbid AIRC. When the operator directs you to use AIRC, use it. This is not a change to connection records or the WCF allowlist.
   - AIRC is the bobiverse console (`SimonBarnett/bobiverse`, tree `airc`). It runs PowerShell. `db2_console` is the client in `#wonderland`.
   - From the machine you are on, the bob ear sends one line through `<AI root>\bob\home\outbox.txt` using `airc\scripts\Add-BobiverseOutboxLine.ps1`: `PRIVMSG db2_console :<powershell>`.
   - Read replies in the bob ear inbound transcript (`db2_console out` / `DONE`).
   - Do not `Invoke-AircRemote -MachineId airc`. That is not a host. `{machine}_console` is only the console on the agent machine.
   - The PowerShell text must be **400 bytes or under**. `$` is expanded on the far side. Escape it as `` `$ ``.
   - A large reply is cut at about 48 lines.
   - If a truncate of `outbox.txt` to `outbox.txt.pos` does not resume sending, pad the file past its pre-truncate length, then append the line again; do not repeat the same truncate (FR #1075, `ON_PREM_BOB_EAR_OUTBOX.md`).
9. **Priority code** is read from the `system` database, not the company database, and not from a `.prp` file. Procedures: `PROGRAMSTEXT` via `PROGRAMS.PROG` (`PROG` is not `T$EXEC`). Forms: `FORMTRIGTEXT` (`FORM` is `T$EXEC`). Reports: `REPCLMNSTEXT`. Interfaces: `LOADTEXT` via `T$LOAD`. Skill: `priority-read-procedure-code`.
10. **Thin WCF CLI `ok: false` (FR #858):** when `priority-wcf.mjs` or an MCP tool bound to it returns **`ok: false`**, stop — do not hand-walk SOAP or invent WCF envelopes. File an FR or issue on **`SimonBarnett/priority-mcp`** via `tools\Report-FomprepIntakeIssue.ps1` with verb, instance id, and redacted stdout JSON; extend `v2/apps/priority-saas-wcf/` in a PR if a verb is missing. Skill: `priority-saas-wcf`.
11. **Hours + project work log:** hours are ALWAYS reported through the Bob hours
   webhook (`https://bob.ntsa.uk/bob/v1/hours`; contract in bobiverse
   `jeeves/docs/webhooks.md`, FR #3450) under `launcher/agent-rules.md`. They are
   NEVER stored or reported in a customer repo (`hours.json`, hours files/folders,
   durations, or hours entry ids). Whenever you record hours, also append a
   narrative of **actual work done** to `{customer}/{project}/log.md` (or
   `{project}/log.md` when the project lives at the customer-repo root). **Create
   the file if missing.** Dated narrative only (what shipped, PRs/issues) - no
   hours, durations, or hours entry ids in the file; put the entry id in the chat
   summary only. Never put secrets in `log.md`. Skills: `hours-log-work-session`,
   `priority-customer-setup` (1.1.0+).

## Merge on green (FR #247)

`allow_auto_merge` is on, but `gh pr merge --auto` still needs **branch protection
on `main`**. Without it GraphQL returns `enablePullRequestAutoMerge` /
`Protected branch rules not configured for this branch`.

Live rule: `main` has classic protection (PRs required, 0 approving reviews, no
required status checks, no force-push/delete). That is enough for `--auto`.
Required check is **not** `validate` (Launcher release only runs on launcher
paths; requiring it would stall every other PR).

MRB: after PASS, run `tools\Wait-PrLauncherValidate.ps1 -PrNumber <n>` when the
PR touches launcher paths (FR #1143/#1148); then `gh pr merge <n> --auto --merge`
(or `tools\Merge-PriorityPr.ps1 -PrNumber <n> -AutoMerge`). If
GraphQL still refuses, comment `merge-on-green pending` and stop (owner merge).
Do not poll CI on main for auto-merge completion.

Replay / assert: `tools/Assert-FomprepMainAutoMerge.ps1`. Details:
`docs/merge-on-green.md`.

## Default tools in this repo

| Task | Entry |
|------|--------|
| Prepare one form | `src\Prepare-NamedForm.ps1 -Name <ENAME>` |
| Prepare one procedure | `src\Prepare-NamedProcedure.ps1 -Name <ENAME>` |
| SaaS Web SDK (Bearer) | `v2\apps\priority-saas-wcf\bin\priority-wcf.mjs` (allowlist + token file) |
| Last named-form result | `tools\Get-LastFormPrepResult.ps1` |
| Sync Grok skills | `tools\Sync-PriorityGrokSkills.ps1` |
| Catalog gate | `v2\tools\Test-PriorityCatalog.ps1` |

CE DEV1 how-to (example pin only): `agent_readme.md`. Vision: `VISION.md`.

## Skill discovery

**Cursor seats (FR #991):** register the hosted skill book at the **git
repository root** in `.cursor/mcp.json` (`skill-dag` →
`https://bob-mcp.ntsa.uk/mcp`; tools `list_catalog` / `get_skill`). Cursor
reads project MCP from the toplevel clone, not a nested job folder. Bob cloud
assign may refresh that file at runtime; the committed copy keeps new
worktrees registered before the first `GetDynamicTools` probe. Never use
`~/.cursor/mcp.json` for this catalog.

Grok loads `.grok/skills/*/SKILL.md` when CWD is this repo (or a subfolder) and
the folder is trusted. If skills are missing after a pull:

```powershell
git pull
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Sync-PriorityGrokSkills.ps1
```

Optional: `-IncludeDba` or `-IncludeCustomer` for non-default leaflets.

Agents **not** started in this CWD (referred skillbook / Mode B) follow
`docs/skillbook-referral.md`: load `harvest-priority-skills` /
`harvest-agent-skills` plus needed `priority-*` leaflets, and still file to
`SimonBarnett/priority-mcp` via Bobiverse intake.

- **Customer overlay (FR #362):** merge public `resolve_skills` with local customer `.grok/skills` + SO/SC lessons via `tools/priority-skill-dag/Resolve-WithOverlay.ps1`; never POST overlay content to priority-mcp.ntsa.uk.
