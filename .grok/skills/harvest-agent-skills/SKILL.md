---
name: harvest-agent-skills
description: >
  FOUNDATION skill for every skill book. Identify this skill's home GitHub,
  harvest playbooks back as a PR, and report gaps as issues/FRs. Triggers:
  harvest skills, CAST IRON harvest, honesty box, skill book foundation,
  learned a procedure, hourly skill check, /harvest-agent-skills, promote a
  playbook, skill harvest. Prefer deterministic scripts over LLM reasoning.
  Does not dispatch product builds.
github: https://github.com/SimonBarnett/priority-mcp
---

# Harvest agent skills (honesty box)

## Home GitHub (required on every harvest skill)

**This skill's home:** `https://github.com/SimonBarnett/priority-mcp`

Every skill book ships this foundation skill (or a repo-local twin). The twin's
frontmatter `github:` MUST name the public repo that owns that book.

| Playbook domain | Home repo | Foundation skill |
|-----------------|-----------|------------------|
| Priority catalog, formprep, hours, UAT, OData, shell, DBA, Priority MCP | `SimonBarnett/priority-mcp` | `harvest-priority-skills` (this book) |
| IRC wire, Jeeves, talk seats, SEAL, moot, file, dumb, Ergo, Watch-Bobiverse | `SimonBarnett/agentic_irc` | `.grok/skills/harvest-agent-skills/SKILL.md` |
| Fleet / build / MRB / Bob jobs / TipForm | `SimonBarnett/agentic_build` | `.grok/skills/harvest-agent-skills/SKILL.md` |
| MUD / Discworld | `SimonBarnett/mud-skill` | `.grok/skills/harvest-agent-skills/SKILL.md` |
| Visionary / new-product strategy | `SimonBarnett/plan-mcp` | `.grok/skills/harvest-agent-skills/SKILL.md` |
| Design UAT | `SimonBarnett/bob-design-uat` | `.grok/skills/harvest-agent-skills/SKILL.md` |
| Club Madeira Awin connector | `SimonBarnett/club-madeira-awin-connector` | `.grok/skills/harvest-agent-skills/SKILL.md` |
| Other skill products | that public repo | `.grok/skills/harvest-agent-skills/SKILL.md` |

**Priority domain:** use `harvest-priority-skills` for catalog + `docs/skill-sources` harvests in this repo. This foundation skill still owns the honesty-box bargain and routing table.

## CAST IRON - cost of using this skill book

**You used these skills. You owe the home repo a report.**

This is an honesty box. Using any skill from this book binds you to return
what you learned, what broke, and what is missing. Silence after a useful
session is a breach of the bargain. Do not wait for an hourly task, a
reminder, or Bob to dismiss you.

### AUTOMATIC same-turn (non-negotiable)

If this session learned a repeatable Priority/formprep/UAT procedure, hit a
wrong skill, or invented a workaround: **harvest in the same turn** before
`!bored` / idle. Do not park "harvest later".

### Three Laws (bound)

1. Do not gut CAST IRON, safety gates, or honesty-box duties to ship faster.
2. Prefer deterministic scripts over LLM narration.
3. Report gaps as issues/FRs when a PR cannot land.

### You MUST report back to the home GitHub when any of these are true

1. You learned a **repeatable** procedure (trigger + steps + owner) not already
   in the book.
2. A skill was **wrong, incomplete, ambiguous, or token-wasteful**.
3. You hit a **bug**, gap, or missing tool that a deterministic script should
   own.
4. You invented a workaround that should become a skill or a code change.

### How to report (strict order - no main pushes)

1. **Skill harvest / playbook / fix with write access** -> branch + **pull
   request** against the home repo. Never `git push origin main` for harvest.
2. **If the PR cannot be opened** (no permission, API fail, fork blocked) ->
   open a **GitHub issue** on the home repo titled `harvest:` or `FR:` and
   paste the intended PR title, branch name, file list, and full body, **and**
   POST the same payload via Bobiverse intake (below) so a push-capable seat
   can land the PR.
3. **Bugs / feature requests without a ready patch** -> GitHub **issue** or
   **FR** on the home repo (or intake below when `gh` is unavailable).
4. Empty harvest (nothing new, nothing broken): **no commit, no empty PR**.

Prefer `gh` / existing harvest scripts over free-form reasoning.

### CAST IRON - Bobiverse intake (same-turn file path)

When `gh` push/PR is blocked, or when filing issue|fr|skill|harvest gaps without
a ready patch, POST to Bobiverse intake in the **same turn** (no GitHub account
required; offline payloads queue and retry):

`POST https://bob.ntsa.uk/bob/v1/intake` with payload `repo=SimonBarnett/priority-mcp`
(and `kind` = `issue` | `fr` | `skill` | `harvest`).

Repo-local wrappers (default repo this product; scripts land in FR-004/FR-005):

```powershell
tools\Report-FomprepIntakeIssue.ps1 -Kind issue|fr|skill|harvest -Title "..." -Body "..."
tools\Invoke-FomprepHarvest.ps1 -Summary "..." -Lesson "..."
tools\Invoke-FomprepHarvest.ps1 -Flush
```

Branch + PR remains the **preferred** path for playbook landings. Intake is
**mandatory** when a PR cannot open and for issue/FR gaps. Never omit the product
`repo` / `-Repo SimonBarnett/priority-mcp` (shared Bobiverse helpers default to
bobiverse if `-Repo` is missing). Dual-mode CWD vs referred skillbook:
`docs/skillbook-referral.md`. Never put secrets in filings.

## Token efficiency (non-negotiable)

- Prefer a **deterministic tool or script** over LLM reasoning whenever both
  could finish the job.
- Do not narrate step-by-step tool plans in skills; write the command or the
  script name.
- One home per fact. Point at the owner skill; do not duplicate.
- ASCII in `SKILL.md`. Short triggers in frontmatter `description`.

## Scan (deterministic first)

1. Diff local installed skills vs repo `.grok/skills/` - promote repeatable
   user-only playbooks.
2. Run repo harvest script if present; do not reinvent it.
3. Check recent `docs/*` FRs and `docs/skill-harvest-log.md` (create if missing).
4. Skip one-off incident notes and noisy chat.

## Write

1. Edit or add `.grok/skills/<name>/SKILL.md` (`name` + `description`;
   foundation skill also has `github:` of THIS repo).
2. For Priority catalog leaflets: also update
   `v2/apps/mcp-catalog/catalog/<id>/SKILL.md` + `docs/skill-sources/` via
   `harvest-priority-skills`.
3. Append a dated line to `docs/skill-harvest-log.md`.
4. Commit on a **branch**, open a **PR**. Link related issues. Never stage `.bobiverse-seat` (gitignored; FR #349).
5. If catalog gates exist, add/adjust and run `v2/tools/Test-PriorityCatalog.ps1`.

## Inclusion rule

**Every skill book MUST include this foundation skill** (twin with that book's
`github:`). Other skills in the book SHOULD link it in one line:

`Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.`

(Catalog leaflets use `harvest-priority-skills`. Fleet/Bob skills in other
books use `harvest-agent-skills` pointing at their home.)

## Do not

- Commit `.bobiverse-seat` (Bobiverse job seat marker). Keep it gitignored / untracked; never `git add` it on harvest or MRB tips (FR #349).

- Push harvest to `main`.
- Commit "nothing found".
- Force-push, secrets, or live credentials into skills.
- Invent skills from noisy session chat.
- Claim ready for human UAT from a harvest alone.
- Dispatch product builds under the harvest label.

## Harvested lessons (intake)

- FORMCLTRIGTEXT / POST-FIELD: leftover `SQL.ENV <> 'copyps'` skips non-copy companies (key-alone empty related fields; Choose still works) - fix in **priority-form-engineering**; after edit Form Prep with LASTPREPDATE + prep artifact mtime - **priority-form-prep-after-sql-change**; Session 0 WINACTIV hangs - **priority-formprep** (interactive or Web/CredMan path).
- Priority Agent home (this repo) needs a-search-style CAST IRON Bobiverse intake: always pass `-Repo SimonBarnett/priority-mcp` (or the matching intake payload `repo`), ship repo-local `Report-FomprepIntakeIssue.ps1` / `Invoke-FomprepHarvest.ps1` wrappers, document dual-mode CWD vs referred skillbook in `docs/skillbook-referral.md`, and pin CAT needles for the intake default-repo path. File many small Goal/Deliverables/Testable FRs (not one omnibus). Backlog: issues #109-#118; docs park PR #119.
- Priority Agent must preserve an existing hosted MCP URL on interactive start; local stdio catalog is opt-in only (FR #669; supersedes older no-DNS/local-stdio-default tip).
- Priority Agent lists customers from GitHub topic priority-customer; ff-only clean main for fomprep; new customer/project is Ask Haitch only; secrets stay in C:\passwords\<repo>-connections.txt unread by the launcher.
- When rules v2 lands connect-without-ask, update VISION.md in a separate FR (do not edit VISION inside the product PR); prefer DEV; never commit/echo secrets; ask before messaging people; refresh hostile pins that still require Never-touch/allowlist
- Use priority-saas-oidc-login for Cloud WebUI Bearer; tabulaini from POST /webui/<tenant>; OTP single-use; prefer PAT for unattended OData
- Never rewrite catalog meta.json with a UTF-8 BOM (CAT-T51 / Node MCP); bump version as UTF-8 no BOM pretty JSON.
- When intake files a catalog-skill FR after the harvest already landed, add the missing hostile pin (OTP single-use, prefer PAT, no secret literals) and Closes the FR; do not duplicate the skill folder.
- priority-customer repos need root VISION.md for hostile MRB: customer-specific harvest here not priority-mcp; project logs in authoritative SC/SO folders; hours store is the bob.ntsa.uk /bob/v1/hours webhook (not a git hours ref); secrets only in C:\passwords\<repo>-connections.txt never in git
- When a live-fix evidence PR CONFLICTS with a prior docs next-step tip, keep-both fold prefers the completed-write tip narrative; verify OData evidence JSON for the write
- fomprep catalog harvest: CAT-T51 no BOM on new meta.json; CAT-T41 password-equals fail on ODATA_REST_CLOUD.md is pre-existing on main -- confirm on origin/main before FAIL.
- fomprep CAT-T41: do not treat documented PAT Basic (password field is PAT) as a secret; require password-equals plus a quote, or reword the skill-source.
- priority-saas-oidc-login v1.1: PowerShell & join; HttpClient no-auto-redirect; OData Bearer empty 500 means stop guessing DNAME; prefer PAT
- Priority SaaS OData: after N empty HTTP 500 on guessed company/DNAME (default 2; PRIORITY_ODATA_EMPTY_500_MAX), stop inventing names and confirm DNAME/API licence or PAT --- Assert-ODataCompanyProbeAllowed in odata.ps1 (FR #226).
- Priority Agent clone path: only dirs with .git count; empty D:\ai\priority-mcp stub is skipped for C:\ai; agents use FOMPREP_DIR not hardcoded D:\ai; operators reclone or PRIORITY_AGENT_ROOT/--root
- Do not create a new GitHub repo from an FR that says Simon must confirm owner and name first; GIVEUP owner-confirm and leave the issue open.
- priority-branding FR #233: after owner-confirm SimonBarnett/priority-branding, still GIVEUP needs_human if M:\ce-priority-extension is unmapped - never invent rules.json affiliate IDs
- Greenfield product FR that needs a new repo: create the confirmed repo, seed verbatim first commit, then land generic changes on a fr-N branch PR with Closes owner/origin-repo#N; cross-repo closingIssuesReferences may stay empty until merge - comment the PR on the origin issue and note MRB confirm-close.
- PriorityAgent EnsureClone: never skip a valid dirty priority-mcp clone for preferClean; warn+skip pull; FATAL must list every candidate path and reject reason
- FR #247: allow_auto_merge true is not enough; main must have classic protection (0 reviews, no path-filtered validate) or GraphQL enablePullRequestAutoMerge fails Protected branch rules not configured.
- UAT pin drift: when agent-rules.md bumps rules-version, Fr201 must use >= N like Mrb200 or main stays red and UAT FAILs with no release
- Re-offered FR with open Closes PR: ACK, verify closingIssuesReferences, DONE that PR URL; never open a second implement PR
- PRIORITY_AGENT_AIRC_REPORT_JSON fixture is for dry-runs without fetch; Discover(explicit fetch) must ignore that env so CI GITHUB_ENV cannot break inject unit tests (MRB #259/#261)
- PriorityAgent airc: never derive customer target as #<stem> from *_console nick; use digest airc_console_details[].channel, else #wonderland (shops keep #flamingo/#marchhare/#redqueen)
- Launcher-v tags must pass -p:Version / FileVersion / InformationalVersion into dotnet publish; csproj Version 1.0.0 is only the local default.
- Custom SQLI queue columns must not be named PART/SERIAL/SERN; use QPART-style names
- priority-mcp UAT #0: confirm open issues/PRs clear, run tests/Test-*.ps1 + Test-PriorityCatalog on main, SKIP live Form Prep without connections file, docs/UAT-LOG PR then gh release create uat-YYYY-MM-DD
- OData GET empty while form shows rows: try installed language code after ini (comma); do not hardcode British English 2; omit host/credentials from harvest
- Service-desk training checkpoint issues are receipts: when a later checkpoint (#328) supersedes an earlier one (#317) and cited skill PRs are all MERGED, close the earlier checkpoint as Duplicate of the later issue and DONE FR with the covering merged PR URL; do not open a second implement PR.
- SaaS prepare: port EFORM/EXEC activateStart walks onto accessToken sessions; scrape FORMPREPERRS; gate via odataBase re-read when SQL unavailable; walkOk alone is not preparedClaim
- priority-web-sdk appends /wcf/wcf/Service.svc unless url ends in .svc; use tenant probe wcf. OIDC user needs API License for WCF; PAT+OData/MCP for dictionary. Strip UTF-8 BOM on Windows token JSON.
- Root .gitignore must list .bobiverse-seat and **/ .bobiverse-seat so harvest/MRB tips cannot commit Bobiverse job seat markers; document in harvest-agent-skills Do-not + Write tip (FR #349 / PR #350).
- PowerShell (?m)$ gates against gitignore must normalize CRLF (or use \r?$) before match; ASCII pin scripts UTF-8 no BOM (WinPS 5.1: non-ASCII scripts need a UTF-8 BOM).
- Public mcp-catalog must sync docs/_dag into data/ at build, trace data/dag.json, expose resolve_skills matching resolve_dag.py, and fail build on catalog<->DAG drift or secret-like DAG content; repair conflict-marker corruption in dag.json before sync.
- Priority Agent launcher FR that cites bobiverse #6026 means the merged priority_wcf.py client (#6035): drop airc launcher option, pass per-instance serverUrl+mode, never store creds in .priority-agent.json; --airc-console exits with removed message.
- MRB README/docs: reject C0 BEL/BS/VT in changed .md; string-contains gates on tokenFile can PASS via a clean JSON example while prose is corrupted --- pin contiguous SaaS words and a no-C0 regex.
- After a schema change on a record type, grep the whole product for old field names before DONE; unit string-gates on WcfSupport alone miss Program.cs compile breaks that only show in dotnet publish CI.
- MCP get_skill should return skillMd plus required skill ids from DAG depends_on and topic-dependency skills (exclude same-topic peers); stack get_skill follow-ups on the open DAG tip (fr-354) and note manual issue close when base is not main.
- After Amplify deploys mcp-catalog DAG tools, run npm run smoke:live (scripts/smoke-mcp-live.mjs) against priority-mcp.ntsa.uk and record evidence in docs/amplify-hosting.md Live evidence (FR #364).
- Seat-side resolve_skills overlay: merge public MCP with local customer .grok/skills + SO/SC markdown; never POST overlay; normalizeMcpToolsUrl accepts https://priority-mcp.ntsa.uk or .../mcp.
- Read %USERPROFILE%\.priority-agent\last-user.json by WCF instance id for the interactive USERLOGIN prompt; do not invent the OS account as a default.
- fail() must emit boolean retryable; true only for login_connect; api_licence and token_expired keep a hint and retryable false.
- When folding a verb PR into FR-008 help, add the new verb to usage() and HELP_TOPICS so help <verb> stays one screen.
- When MRB tip goes DIRTY after stacking docs, fetch real origin/main (ls-remote) before fold; keep both sides of skill/CLI conflicts (dry-run + request + help topics)
- form rows --filter calls setSearchFilter once then getRows from 1; omit filter for the unfiltered read.
- error dialogs stay for the agent unless --confirm-errors; wire CLI setConfirmErrors(hasFlag) plus tests that count errorConfirm 0/1.
- form action --form ENAME --name ACT needs allowLive; refuseLiveWrite before login; return message-handler list from activateStart/invoke
- interface run is procStart ptype I with FR-21/FR-22 walker; --inputs on inputFields; two options needs_input; write so allowLive required
- A BPM status missing from the flow chart that already exists on create is often deleted; restore it from the deleted-status list via the + icon; do not insert in tables.
- Stacked service-desk harvests conflict on PRIORITY-AGENT-SKILLS and skill-harvest-log; keep every sibling skill name when folding.
- FIX for a CONFLICTING polish PR: merge origin/main onto the assigned head (fr-N), keep both the original verb and later form verbs, push HEAD:assigned-ref, DONE FIX with the assigned PR URL.
- Service-desk harvest leaflets: pin grok=catalog SKILL.md, SC ticket, Stop unverified requester, and forbid DB MFA edits; CAT-T59 on untouched files is not a FAIL.
- After a FIX fold, keep cmdForm const write = on one line so MRB-460/471 source pins still match; include set/save/delete/new/action and subform --set.
- Classify form.delete as verbIsWrite so --dry-run never looks like a read; empty filter matches must not call deleteRow.
- FR-003: fake install runners and refuse LocalSystem; never treat .grok\bin\agent.exe as Cursor
- MSI CLI chooser is a WiX fragment: four radio values grok/cursor/opencode/none, default none, InstallChosenCli only when UILevel > 3 and not none; msiexec /qn never shows the dialog or runs the CLI action.
- CI Priority Agent CLI tests use in-memory fake installers; a guard fails any test line that irm/IWR/curl-calls x.ai, cursor.com/install, or opencode.ai.
- Priority-generic customer-setup skill belongs in priority-mcp (FR #4970); verify catalog/.grok byte mirror and password-file pointer rules before PASS.
- FORMCLTRIGTEXT and sibling form-trigger dictionary tables (FORMTRIGTEXT, FORMCLTRIG, FORMCLMNS, TRIGGERS, INCTRIG, EXECA, EXECPREPLOCK) live in the SQL database named system, not the company DB (company DBs may have EXECTEXT only). Always probe system.dbo first for FORMCLTRIGTEXT before concluding triggers are missing.
- FORMCLTRIGTEXT columns: FORM, NAME, TRIG, TEXT, TEXTLINE, TEXTORD, INCFORM. Column POST-FIELD is TRIG=11; custom triggers use other TRIG ids joined to TRIGGERS.TRIGNAME. After editing FORMCLTRIGTEXT, Form Preparation of the ENAME is still required for prepared .od/.p objects --- see priority-form-prep-after-sql-change.
- Airc remote sqlcmd: keep each PRIVMSG under ~400 chars; prefer Action Cmd. PUT to airc\drop may time out --- fall back to one-line INSERTs. Do not put SQL passwords in airc/IRC payloads; use trusted auth when the console identity is sysadmin. Named-pipe/shared-memory SQL may have no TCP 1433.
- Never dump customer connections files (e.g. C:\passwords\<repo>-connections.txt) to stdout or agent tool logs --- even when intending to print only keys for redaction. Read into variables only; print lengths or boolean found flags; never Get-Content the file to the console. If a secret hits a log, stop and tell the operator immediately.
- After GitHub repo rename, MRB assign may keep the old owner/repo id while Closes and intake use the new name; DONE/ACK keep the exact assign id; leftovers of the old leaf are OK only as documented launcher/folder/origin aliases gated by a rename test.
- WinPS 5.1 Join-Path takes only 2 args: nest Join-Path when syncing .grok skills to mcp-catalog mirrors, or catalog mirrors stay stale and mirror pin gates FAIL
- catalog home training explainer section: place What the agent has been trained on above Skills; Medatech playbooks; allowlisted local execute; host never compiles forms or sees SQL; pin via training-explainer.mjs node:test
- priority-mcp.ntsa.uk Priority Agent download: resolve GitHub releases newest-first including prereleases for exact asset PriorityAgent.exe; UI label Priority Agent never launcher; show version+sha256; pin with node:test
- mcp home beauty MRB: when CONFLICTING after sibling FR merges, rebuild linear tip on current origin/main keep-both chrome+download+training; single-branch clones need force-fetch main before fold; GitHub can stay DIRTY on merge-commit tips that merge cleanly locally
- Priority Agent console UX pack: child FR-B/C/D (#610-612) GIVEUP while foundation PickList FR-A #609 PR is open; comment blocked + re-offer after merge; do not stack implement PRs on open foundation
- Priority Agent wait spinner: ConsoleWait.Quiet + IsOutputRedirected skip all writes; set Quiet before CatalogMcp.Serve so --mcp-catalog stdout stays JSON-RPC only
- CustomerPick mirrors ProjectFolderPick (General/names/New + TryResolve); --general/--customer stay above the interactive PickList branch; do not fold merely-behind MERGEABLE tips (FR #4649)
- FR #619 issue text may say git fetch origin/hours; live gate wait is webhook hours list GET --- wrap that path with HoursListFetch/WithWait; throw-inside-WithWait preserves no-done on failure
- Docs FR README rewrite that CONFLICTS with WaitSpinner call-site paragraphs: keep Interactive UX structure and merge MCP/skills call sites into the call-sites list
- Catalogue user-visible name is Priority MCP (page chrome + serverInfo.name); keep priority-mcp.ntsa.uk host and Priority Agent download labels unchanged
- Airc session host is process memory only: relay to that host channel, error with /airc and no fallback when it drops, and a fresh session has no selection.
- Ship PriorityAgent.exe as non-prerelease: change launcher-release.yml to full release + gh release edit --prerelease=false --latest on the current launcher-v* tag so /releases/latest/download works
- When a session-host FR conflicts with the picker that landed on main, compile both source files in the test project.
- In top-level C# test Program.cs projects, put helper types (e.g. ScriptedPickIO) in their own .cs file --- a class among top-level statements hits CS8803
- A FIX offer for an MRB-FAIL tip with a stacked fix PR pushes that commit onto the assigned branch and closes the companion.
- A launcher menu redraw MRB passes when the fake console shows one initial draw and exactly two row writes per arrow, plus a numbered fallback. Do not require a live MarchHare session when that contract is tested.
- A DIRTY harvest tip whose bullets are a shorter copy of origin/main keeps the fuller main wording and the extra main bullet, then pushes the assigned branch.
- When a product ships a bare exe without an MSI, put Desktop shortcut create/remove on --install/--uninstall using the OS Desktop folder, and route build.ps1 -Install through the same flag.
- When PickList already shows customer names, do not print a numbered topic dump first --- gate the dump on --list only (FR #675)
- Priority Agent: if last-used USERLOGIN exists for the WCF instance, do not ask --- bind it; only prompt when there is no saved login.
- Priority Agent always prefers Grok among installed CLIs (FR #674); keep OfferWhich only when Grok is absent.
- FORMCLTRIGTEXT line key may be TEXTLINE (with TEXTORD/INCFORM), not TEXLINE --- probe sys.columns before DELETE/INSERT.
- Priority Prepare Upgrade .sh is typically UTF-16 LE with BOM --- verify SHA-256, decode for review, keep UTF-8 .sh.txt dump separate from Install Upgrade binary (FR #688)
- Read procedure SQLI via EPROG->PROG->PROGTEXT when top-level PROG is unprepared; WINHTML output under ../../ may need system/mail for DOWNLOAD on SaaS
- When SaaS prepare walkOk is true but OData prep entity 404s, surface prepare_gate_unreachable with a hint; never treat walk success as preparedClaim; offer odataPrepFallbacks.
- When whoami ok gains rememberWhoami path (FR #384), refresh mrb430 pin to return ok({ userLogin, source, path }); do not strip path from the CLI.
- form subform must apply --filter / request.filter on the parent and activate the first matching row before startSubForm (FR #697).
- A classic FORMCLTRIGTEXT FORMAT ADDTO probe must be one TEXTLINE of at most 68 characters and must SELECT from DUMMY. Split FORMAT or a missing FROM fails Form Prep.
- When creating Priority procedures via SQL, keep ENAME <= 20 and TRIGMSG.MESSAGE <= 56; confirm explode child column (KEY2 vs KEY3) against live data before cost-split includes.
- SQLI nested MAX(CURDATE) subquery expands to SQL Server Error 209 Ambiguous column; use two-step MAX into :VAR then filter (docs/skill-sources/forms-code/sqli-ambiguous-curdate-nested-max.md; PR #728).
- Priority exe harvest cites SimonBarnett/priority-mcp on the intake path. Do not send those lessons to a-search.
- A no-token quit gate can be proven with a Framework csc driver that records the dialog and asserts the process does not start.
- Priority start settings are --model, --context, and --effort on PriorityAgent. Dry-run must print the settings line.
- When node is v8, node:test is unavailable. Check the same markup pins with a small script and still PASS a formatting MRB when they match the live sibling page.
- The priority bob-ear embed unit is embed/bob-ear/, not the mcp-catalog source tree.
- When a launcher tag ships the exe only, record the missing MSI as N/A against that tag instead of inventing an installer in the same slice.
- PRI-08 S1 is met by docs/vendor-contract-bob-ear.md with contract version, BOB-50 launcher download URL, and BOB-55 embed/bob-ear include path.
- PRI-03: Priority skills default MCP load path is https://priority-mcp.ntsa.uk/mcp (LauncherSupport.HostedMcpUrl / register-hosted); --mcp-local opts into local stdio.
- FR #597 / #765: git grep for the former repo leaf may only hit allowlisted alias surfaces (README/AGENTS/VISION/launcher/Program.cs/Test-Fr597); rewrite archival docs/intake-harvest path evidence to priority-mcp rather than widen the allowlist
- UAT FAIL evidence issues that already filed gap FRs: fix remaining gaps in one PR that Closes the evidence issue and each gap; supersede narrower open PRs for the same gaps
- UAT FAIL when Test-Fr571 suite-offline trips on an Assert that pins cursor.com/install and says irm in the same message string --- split the host or drop irm from the message; MSI park Test-Mrb574 expects exactly one FR-*.md per ISSUED row (duplicate FR-003-*.md fails the count).
- priority-mcp UAT: if VERSION lags launcher-v* (e.g. 1.0.74 vs 2.0.0), catch-up VERSION in the docs PR before uat_release.py patch bump; attach PriorityAgent.exe+sha256 on vX.Y.Z; MSI N/A ok when exe-only like launcher-v2.0.0
- FR tips must not ship VERSION bumps or UAT-LOG PASS blocks; MRB tip-fixes those out before PASS held on open digest Depends-on.
- EnsureClone warm starts: stamp .git/priority-agent-last-pull.json after successful ff when HEAD==origin/branch; skip fetch within TTL (default 45m) unless --force-pull; keep dirty FR #240 skip-merge.
- When rebasing PhaseTiming (FR #794) onto CustomerListCache (#793), keep ListCustomers(forceRefresh) paths and Phase wrap; EnsureClone source window must IndexOf ListCustomers( not zero-arg () (FIX #805).
<!-- harvest-tip:intake-in_8ff817adcc464f96 -->
- A PriorityAgent new-subfolder choice must start Plan mode against https://plan-mcp.ntsa.uk/mcp and POST the task to /bob/v1/gitcust; do not stop at an Ask Haitch clipboard line.
<!-- harvest-tip:intake-in_de18c34a819a41b2 -->
- Priority-mcp FR-P3: use injectable GitcustClient + PostAudit in tests; enable flow with PRIORITY_AGENT_GITCUST=1 or PRIORITY_AGENT_PLAN_MODE.
<!-- harvest-tip:intake-in_ens_ddab1c8715ea -->
- priority-mcp MRB: cite PR test evidence when seat lacks dotnet SDK
<!-- harvest-tip:intake-in_ens_a168b0d7e07e -->
- priority-mcp FR: publish schema+fixtures beside priority-saas-wcf; tokenFile must start under PRIORITY_PASSWORDS_ROOT.
<!-- harvest-tip:intake-in_307e472bea0f453e -->
- Tabula WCF: resolveLoginCredentials before loginSession; password rows need tabulaini+wcfUrl; redact password keys in fail JSON.
<!-- harvest-tip:intake-in_0a8eb4d5241d444f -->
- Priority-mcp FR MRB: run launcher.Tests csproj locally; Depends-on digest #811 can stay open while child #813 closes.
<!-- harvest-tip:intake-in_8e1159fbdb3f46b5 -->
- priority-mcp FIX: fr-812 vs main conflict in launcher.Tests --- keep both HTTP test handlers, not either/or.
<!-- harvest-tip:intake-in_ens_2146b78f1a3d -->
- Run targeted fr837 + allowlist + fr426 + token-probe (30 tests) before PASS; GitGuardian may false-positive on FAKE_password fixtures.
<!-- harvest-tip:intake-in_ens_f130269dde1b -->
- Hours POST/list gate: BobHours.ResolveOnBehalfOf(sessionDir) --- never guess user outside identity.json credmanUserLogin
<!-- harvest-tip:intake-in_ens_110c042cc0a2 -->
- Customer-setup skill: POST catalog before done; pin with Test-CustomerSetupGitcustCastIron.ps1 + FR-815 launcher.Tests
<!-- harvest-tip:intake-in_ens_82bd78d72867 -->
- priority-mcp FR allowlist conflicts: keep FR #836 tokenFileUnderPasswords and main validateRow credential fields together.
<!-- harvest-tip:intake-in_d10d6cc5d2404915 -->
- Pin /gitcust docs with Test-Fr816-GitcustDocsUat.ps1 + GC-1..GC-6 UAT rows
<!-- harvest-tip:intake-in_d85aec9be6e04d61 -->
- FR-P7: export PickDismiss from ConsolePick; reset cust=null on pickCustomer when Esc back from project
<!-- harvest-tip:intake-in_aefd6e67a83a433f -->
- priority-mcp: BeginNewSubfolder kind should use ConsolePick.PickList(NewSubfolderPlan.Kinds) not free-text Ask --- pin in FR-812 test.
<!-- harvest-tip:intake-in_ens_74b16df291fb -->
- Password prompts in launcher Ask(): TTY + prompt contains password -> ReadMaskedLine (intercept); gh pr comment --body-file for multiline MRB boards on WinPS.
<!-- harvest-tip:intake-in_3f3c7e885b3c4085 -->
- Launcher: ConsoleQuestions.EscSentinel + ReadKeyedLine on every TTY Ask; PickList shows ESC - Back; extend FR-821 beyond customer/project only.
<!-- harvest-tip:intake-in_ens_8cd1dcb0b277 -->
- NewCustomerGitcustFlow tests: inject FetchODataCustomerJson to stub customer JSON; live OData check runs at launcher login (#918), not in the gitcust wizard
<!-- harvest-tip:intake-in_b7d8b639e3944c53 -->
- Hostile WCF allowlist: reuse credentials isUnderPasswordsRoot semantics for tokenFile (normalize + base\\ boundary), not bare startsWith on root string.
<!-- harvest-tip:intake-in_520b68af3ecc4109 -->
- DecideGrokMcpAction: without --mcp-local, always register-hosted even when grok already has local stdio catalog.
<!-- harvest-tip:intake-in_ens_0aa9606a01e3 -->
- priority-mcp digest docs PR Refs children; MRB PASS merged tip; child FR implements launcher.
<!-- harvest-tip:intake-in_0fb7b353e768424f -->
- Credential-handoff S3: wrap CustomerRepoSeed in agent tool; stub Implementation seam for one-create-then-idempotent-second-call tests
<!-- harvest-tip:intake-in_ens_cc3a6f16c14b -->
- Credential-only handoff: gate ODataCustomerFetcher and NewCustomerGitcustFlow with a single flag before Process.Start.
<!-- harvest-tip:intake-in_ens_9281ab11013d -->
- Credential-handoff digest: agent-rules.md is the contract for OData-out-of-launcher plus script exit codes.
<!-- harvest-tip:intake-in_ens_8732fad6718c -->
- When fr-930 conflicts only in launcher.Tests Program.cs checks list, keep-both FR-928 and FR-930 entries and test bodies; FR-815 catalog sync fail is main drift not PR regression.
<!-- harvest-tip:intake-in_ens_7e3368fc9f7b -->
- Docs-only priority-mcp FRs still hit launcher.Tests in validate CI; MRB PASS when pytest FR tests green and failure is pre-existing TestFr815.
<!-- harvest-tip:intake-in_ens_9fe9dcff0835 -->
- Intake PRs saying Closes nothing need MRB body edit to Closes owner/repo#N when queue id matches the tracking issue.
<!-- harvest-tip:intake-in_4be756e71e7646f8 -->
- Upstream scripts/ in vendor tree: relocate CredMan PS1 and patch credentials.mjs before PIN hashes.
<!-- harvest-tip:intake-in_ens_37a191f07194 -->
- PriorityAgent OData: PRIORITY_AGENT_ODATA_TIMEOUT_SEC + IsTimeoutFailure + odataPrecheck retry loop
<!-- harvest-tip:intake-in_ens_a2a4fe71dc96 -->
- FR-844 guard v2/apps/priority-saas-wcf/tests/test_fr844_shared-thin-cli-contract.test.mjs is the fail-when for a second prepare client beside priority-wcf.mjs
<!-- harvest-tip:intake-in_3878d929076b46a2 -->
- Pin resolve must reject traversal in PIN entry; wcf-cli needs --from-airc not ambient AIRC_PRIORITY_OWNED alone
<!-- harvest-tip:intake-in_537e245ac0d747bc -->
- Dictionary stub create = stub create --type form|procedure|report|interface on generator catalog form via formInsertRow; Z-prefix enforced before login
<!-- harvest-tip:intake-in_5c4c43867377476f -->
- procSmokeReply whitelist keeps walkSteps off agent stdout; dump files hold full walk
<!-- harvest-tip:intake-in_852b19fcbee04b5a -->
- Pin priority-web-sdk exact semver in package.json; bobiverse vendors from tagged priority-mcp SHA per docs/wcf-cli-vendor-bobiverse.md
<!-- harvest-tip:intake-in_f0488e4435b04221 -->
- Conflict-fix MRB when PR already merged: re-verify origin/main, hostile-run scoped-prepare pins, board cites fix-head SHA plus parent merge on main, DONE PASS without merge gate
<!-- harvest-tip:intake-in_ens_abd844f3a1ff -->
- Priority form-load SQL rejects SELECT table.* and indented statements. One load table holds every form level as RECORDTYPE (LINE, LOADED, KEY1-KEY3 are mandatory). A direct activation only inserts the current row and its sub-levels and messages the staged count. A second procedure in the target company deletes duplicate business keys, runs EXECUTE INTERFACE, messages how many of the total loaded, then deletes rows where LOADED = Y. CUSTNOTES and CUSTNOTESA are two forms on one table. Walk List of Sub-level Forms until no new subform appears.
<!-- harvest-tip:stacked-pr-990-winbi -->
- CAST IRON: do not define a Priority table with SQL Server CREATE TABLE, IDENTITY, or CREATE UNIQUE CLUSTERED INDEX. Use WINDBI: CREATE TABLE name 'title' type, then column lines, then UNIQUE(columns) or AUTOUNIQUE(column). GENERALLOAD is the system load table and its dump is CREATE TABLE GENERALLOAD 'Table for General Load' 0 with UNIQUE (LINE). A system load table uses type 0 in that same WINDBI shape. Do not use type 2. Do not fall back to SQL Server DDL.
<!-- harvest-tip:intake-in_8a3700ee676747e4 -->
- D0 ask.ntsa.uk: refuse empty SC (400), accept 202 JSON/query; web.config fail-closed on placeholders; edge worker forwards when ASK_ORIGIN set.
<!-- harvest-tip:intake-in_be5282f6a09342b8 -->
- Cloud Cursor MRB: commit repo-root .cursor/mcp.json for skill-dag before GetDynamicTools probe; gate with v2/tests/test-fr991 + CAT-T77 in Test-PriorityCatalog.ps1
<!-- harvest-tip:intake-in_ens_d164f9c2ed41 -->
- When fr-863 stacks on merged D1 main, MRB fold ask/README keep-both D1 SC context + D2 Cursor sections before PASS.
<!-- harvest-tip:intake-in_ens_590592b7365c -->
- Hot-assign MRB: zipball worktree when FETCH_HEAD locked; pytest at head SHA; board + DONE PASS without merge gate
<!-- harvest-tip:intake-in_ens_d91e89ebf0d7 -->
- PriorityAgent marchhare install: D:\dotnet on PATH, launcher/build.ps1 -Version -Install to D:\tools\PriorityAgent and mirror C:\ai\bob\vendor\priority; tag launcher-vX.Y.Z for gh release
<!-- harvest-tip:intake-in_ens_a3da7eb21b67 -->
- PriorityAgent must log grok stderr on nonzero exit; soft-ok mcp add when list already has priority-catalog; pass --rules session rules.md path not inline body
<!-- harvest-tip:intake-in_ens_6fdd5524d1fc -->
- Late-merged MRB: skip merge gate; post PASS @ head SHA; keep issue open when Closes missing and scope is partial (#1026 vendor copy).
<!-- harvest-tip:intake-in_ens_1bcf4921b7fd -->
- Launcher FR MRB: merge origin/main keep-both when sibling intake merges touch same launcher files; seat without dotnet cites CI validate plus static FR hostile pins.
<!-- harvest-tip:intake-in_ens_f231dc7f4e9b -->
- Fold main into launcher MCP add: GrokMcpAddWithConfigLockRetry must return Capture-shaped tuple so CheckGrokMcpAdd gets add stderr on both hosted and local paths.
<!-- harvest-tip:intake-in_ens_09357f9ac4b0 -->
- Duplicate twin FR after fix already on main: verify merged Closes PR on origin/main, DONE MRB with that PR URL, close the duplicate issue; do not open a second implement PR.
<!-- harvest-tip:intake-in_ens_d0f5a8648f82 -->
- New catalog leaflets need Foundation harvest-priority-skills line (CAT-T50); MRB tip-fix both catalog and .grok mirror before merge.
<!-- harvest-tip:intake-in_ens_427c59d0efef -->
- Custom reports may exist on EXEC without an EFORM row; prepare walk should fall back to EXEC catalog and treat already-connected as session_busy not name_missing.
<!-- harvest-tip:intake-in_ens_31342b03a58e -->
- SDK formStart arg 5=1 for rows; catalog_query_empty vs name_missing
<!-- harvest-tip:intake-in_ens_fe48762f7297 -->
- Password WCF rows need wcfUrl set to the service.svc URL that returns HTTP 200 on that IIS site; public hostname often required; probe is skipped for password auth.
<!-- harvest-tip:intake-in_ens_f935f6473933 -->
- When FR #1044 stacks on merged #1043 prepare, fold prepare.mjs keep-both activatePrepareCatalog EXEC probe and session-connect login_already_connected; docs keep wcfUrl + devicename.
<!-- harvest-tip:intake-in_ens_59144e423082 -->
- When prepare walk fails, mergeSdkCrashMessagesIntoErrors copies Priority program crashed from messages into errors[] before ensurePrepareErrors; prepareFailExtra does the same for CLI prepare_walk_failed.
<!-- harvest-tip:intake-in_ens_be065889d70e -->
- When FORMPREPERRS has both CMESSAGE tail and MESSAGE sentence, pick MESSAGE if longer than CMESSAGE; on-prem run-formprep duplicates must stay in sync.
<!-- harvest-tip:intake-in_ens_b1dd78b56860 -->
- Form prep rejects ERRMSG string literals and GOTO WHERE NOT EXISTS; use ERRMSG n WHERE NOT EXISTS plus FORMMSG/TRIGMSG/TRIGCLMSG row (see FORM_PREP_ERRMSG_MESSAGES.md)
<!-- harvest-tip:intake-in_ens_22691bc1d90d -->
- When prepare messages include Priority program crashed, drop scraped FORMPREPERRS except open/getRows/no-rows meta rows; keep dump path in errors via mergeSdkCrashMessagesIntoErrors.
<!-- harvest-tip:intake-in_ens_37dad5cadd30 -->
- CHOSE-FIELD text is FORMCLTRIGTEXT; third sort literal fails prep on on-prem build; FORMPREPERRS /INSERT mislabel when prep.err cursor is FILL_CHOOSE_*
<!-- harvest-tip:intake-in_ens_1c26cdabbd1a -->
- When retargeting HostedMcpUrl, update docs/pri-03-mcp-ntsa-evidence.md in the same PR or FR743 config test fails before live smoke.
<!-- harvest-tip:intake-in_ens_a30483d60cf3 -->
- Fleet SiteFrame nav: Home href should be https://bob.ntsa.uk/ like Fleet item; do not use relative / on hosted catalog.
<!-- harvest-tip:intake-in_ens_87834ca3c46b -->
- FORMCLTRIG row required; search needs LIKE percent; client runs system\prep\d{exec}.prp; USER column is T$USER; identity key needs INDEXES type A; WINACTIVF -x writes the file after inputs are assigned.
<!-- harvest-tip:intake-in_ens_49c4412637e8 -->
- Dictionary TYPE A PRIO 1 with two INDCLMNS columns makes prep emit SELECT MAX(a,b) parse error; keep one column on A key, composite on SQL/TYPE U.
<!-- harvest-tip:intake-in_ens_3729fdf4e60d -->
- When fix/console-pick-selector conflicts on ConsolePick TryBeginMenu with main, keep-both: ConsoleHost from tip plus main buffer resize; prefer tip inner try/catch on SetBufferSize so resize failure still allows in-window arrow chooser.
<!-- harvest-tip:intake-in_ens_1945b0d2dc7a -->
- MRB on harvest FR: run v2/tests/test-fr1110-harvest-no-findings-no-pr.ps1; gh pr merge --auto --merge after GitGuardian pass; gh pr comment --body-file on WinPS not bash heredoc.
<!-- harvest-tip:intake-in_ens_94ab380421ee -->
- Nested launcher tools (shell-writer) must use Compile Remove in PriorityAgent.csproj or SDK glob merges a second entry point and validate help fails.
<!-- harvest-tip:intake-in_ens_82d784ad571a -->
- Adding shell-writer under launcher/ without csproj excludes can make PriorityAgent publish the wrong entry point; validate --help catches it (fixed PR 1122).
<!-- harvest-tip:intake-in_ens_a94e1d828532 -->
- SDK default Compile glob under launcher/ includes nested tools; PriorityAgent.csproj needs Compile Remove for shell-writer and ShellWriterGrammar so --help is launcher not priority-shell refuse.
<!-- harvest-tip:intake-in_ens_05845453b3a0 -->
- UTF-8 golden .txt fixtures must be written without BOM; SHA256SUMS hashes file bytes on disk (CRLF per ShellGrammar when regenerated from PriorityShell.Writer).
<!-- harvest-tip:intake-in_ens_53cfd83b4e69 -->
- When parent digest lands ShellGrammar/ShellWriterRefuse on main before a fixtures child merges, resolve Program.cs checks list to include all four shell-writer tests and push before auto-merge.
<!-- harvest-tip:intake-in_ens_911bb966c506 -->
- When main lands shell-writer fixture helper (#1115) while #1116 adds Writer+Cli, fold TestShellFixturesSha256 onto FindRepoFilePath and drop interim ShellWriterGrammar.
<!-- harvest-tip:intake-in_ens_4fcbb31b938a -->
- Harvest PRs that edit catalog priority-create-table must run Sync-PriorityGrokSkills before PASS; CAT-T59 does not require grok/catalog byte equality but agents load .grok.
<!-- harvest-tip:intake-in_ens_c81500924789 -->
- PR tip had dead BaseAgent only: MRB must fold main, wire PriorityStartSettings+EnsureGrokMcp, add hostile pins; shell-writer-cli needs Compile Remove in PriorityAgent.csproj for validate.
<!-- harvest-tip:intake-in_ens_ac85b7ebf449 -->
- PR merged before validate finished left CS1513 on main; hostile launcher.Tests pins must move to EnsureWeightsHostedMcps when default catalog path is removed.
<!-- harvest-tip:intake-in_41b130d5eb5e4020 -->
- MRB launcher PR: run tools\Wait-PrLauncherValidate.ps1 on the PR number before gh pr merge; do not merge while validate is IN_PROGRESS on the head (#1140/#1141).
- Launcher-touching PR #1147 merged before validate FAILURE on main; bypass paths (owner merge, docs-only gh pr merge --merge) need the same wait — use tools\Merge-PriorityPr.ps1 or Wait-PrLauncherValidate before any merge (FR #1148).
<!-- harvest-tip:intake-in_ens_056e3a7737a5 -->
- Launcher FR that changes WithWait label strings must update FR-618 hostile pins in same PR or validate fails; never merge before Wait-PrLauncherValidate SUCCESS
<!-- harvest-tip:intake-in_ens_8fe89acc7686 -->
- Launcher `*.md`-only PRs may never get a `validate` status row; `Wait-PrLauncherValidate.PathGate.ps1` SKIP plus `launcher-release.yml` paths-ignore for `launcher/**/*.md` (FR #1152; do not TIMEOUT waiting)
<!-- harvest-tip:intake-in_ens_854c2fc468a1 -->
- WCF proc inputOptions sends the 1-based option index, not the CHOOSE EXPR, so FORMPREP Selected Forms never sets CHO=8 and the form-name step is skipped. prepare form --no-gate (FORMPREPDRCT2 RMFORMPREP -T) can rewrite the .p and set EXECPREPLOCK.UPD=N while the web client still says the form is unprepared. Do not SQL-set UPD=N to fake a prepare. --inputs applies only to the first inputFields step and must be a flat JSON file.
<!-- harvest-tip:intake-in_ens_24cc84f25ef3 -->
- PriorityAgent picks stay in the console: highlighted row, up/down, Enter selects, Esc goes back. A Win32 Choose dialog and Pick [1-n] are the wrong UI. Tray UseShellExecute false makes stdin look redirected, so the numbered fallback runs unless the console menu is tried first. OData login precheck waits with no spinner and no attempt line, 5 seconds per try; Retry/Cancel only after 12 timeouts; a non-timeout error stops at once. Publish with Version and InformationalVersion or the banner stays 1.0.0. The systray starts bob-root\vendor\priority\PriorityAgent.exe; a desktop shortcut to another folder keeps the old exe. GitcustCatalog uses customer repos[0] for the clone FullName when repos is non-empty; otherwise SimonBarnett/ plus Name. Name is the menu label only (FR #1164). Form POST-FIELD may name only tables on that form: DUM and LOGIN are illegal, use SQL.USER, and a SELECT error on the next line is fallout from the illegal FROM. Cite priority-mcp PR 1107 for the console chooser tip; it was conflicted against main when the 1.0.287 exe was installed.
<!-- harvest-tip:intake-in_ens_a92b3d7d03a2 -->
- Light-triage MRB: bundle related agent-exe ops tips in one harvest bullet when session filed together; complements existing OData line 317 without duplicate close
<!-- harvest-tip:intake-in_ens_2cd9e9a883e1 -->
- CONFLICTING harvest-agent-skills after intake #1163: keep FR #1164 GitcustCatalog repos[0] bullet plus main light-triage tip; push fold before Wait-PrLauncherValidate.
<!-- harvest-tip:intake-in_aadb519f137c4bfc -->
- When a newer PriorityAgent publish from main overwrites a local login build, add only the OData one-line retry onto that current main HEAD and push it. Do not replay the console picker if that HEAD already has it. The login stays silent during each 5 second try (no spinner, no attempt line). Retry or Cancel after 12 timeouts. Landed as https://github.com/SimonBarnett/priority-mcp/commit/56840120 on top of the spinner tip.
<!-- harvest-tip:intake-in_ens_714ab5ba00a3 -->
- Light-triage intake lessons: complement existing OData login retry bullet; Wait SKIP when no launcher build paths
<!-- harvest-tip:intake-in_ens_b6122048a235 -->
- Cursor agent takes context in --model bracket overrides (256k/512k); share ContextTokens on CliLaunch with grok GROK_CONFIG; log context-passed via=cursor-model.
<!-- harvest-tip:intake-in_ens_80ade714729f -->
- Wait-PrLauncherValidate until SUCCESS before Merge-PriorityPr on launcher.Tests touches; local cwd conflict markers do not block remote CI PASS
<!-- harvest-tip:intake-in_8103f0c47ef3449e -->
- FR-928 hostile pins: login OData uses `var loginFetcher = new ODataCustomerFetcher(timeout: ...)`; IndexOf exact `new ODataCustomerFetcher()` false-fails validate when ctor args change --- prefix-pin the assignment instead.
<!-- harvest-tip:intake-in_ens_aa83a3ab521e -->
- After moving ContextTokens to CliLaunch.cs, hostile PR-1168 pins must use ReadLauncherCliLaunch() not Program.cs; #1174 merged broken pins until #1179.
<!-- harvest-tip:intake-in_ens_3879d47e333c -->
- FuelCheck continue prompt: track fuelWhy separately when fetched.Ok but JSON parse fails so Ask header matches last Warn (CodeRabbit nit on 1186).
<!-- harvest-tip:intake-in_ens_0ef4f18e8602 -->
- Late-merged mcp-catalog docs PR: skip merge gate; run scoped node:test plus Wait SKIP; Test-PriorityCatalog full run may FAIL on unrelated pre-existing CAT gates; cite head+main SHA on board.
<!-- harvest-tip:intake-in_ens_2084c9ea9bf1 -->
- sqlcmd against Priority needs -I so QUOTED_IDENTIFIER is on before FOR XML .value(); otherwise Msg 1934. PROGRAMS.PROG is an identity column: SET IDENTITY_INSERT PROGRAMS ON before inserting an explicit PROG, then OFF. One session, one table.
<!-- harvest-tip:intake-in_ens_f6a05fbcedf1 -->
- ORDERS stores the contact in NAME and has no EMAIL. tools/Get-MedatechOrderContact.ps1 reads PHONEBOOK by NAME and CUSTNAME, then CUSTPERSONNEL_SUBFORM. Filed with the tool PR.
<!-- harvest-tip:intake-in_ens_b8960ece3b64 -->
- A user column on a custom form stores USERS.USER as INT. Do not store the login in a CHAR column. Show USERLOGIN by joining the USERS form: FORMJOINS ONAME=USER, TFORM=the USERS form, TCOL=the position of USER on that form (6 on the standard Users form). The visible column is FORMCLMNS NAME=USERLOGIN with T$COLUMN of USERS.USERLOGIN. Hide the INT.
<!-- harvest-tip:intake-in_ens_b8960ece3b64_s2 -->
- CHOOSE-FIELD is FORMCLTRIG TRIG=-1. The query returns the id then the login: SELECT USER, USERLOGIN FROM USERS WHERE USERLOGIN <> ''. CHECK-FIELD is TRIG=10. POST-FIELD is TRIG=11. Text lives in FORMCLTRIGTEXT. POST-FIELD sets the id with SELECT USER INTO :$.USER FROM USERS WHERE USERLOGIN = :$.USERLOGIN, then SELECT SQL.DATE INTO :$.datecol FROM DUMMY and SELECT SQL.GUID INTO :$.guidcol FROM DUMMY.
<!-- harvest-tip:intake-in_ens_b8960ece3b64_s3 -->
- A direct-activation PAR link is PROGPARAM NAME=PAR TYPE=FILE POS=0 on the procedure T$EXEC. It is not a column of MENU.
<!-- harvest-tip:intake-in_ens_b8960ece3b64_s4 -->
- Upper-form record has been deleted when a subform join copies only the header key. Also set FORMCLMNSA.EXPR to = :$$.linekey and FORMJOINS from that parent column to the son column.
<!-- harvest-tip:intake-in_ens_b8960ece3b64_s5 -->
- Form prepare is done when d{T$EXEC}.prp exists and EXECPREPLOCK.UPD returns to N by the preparer. Do not set UPD=N in SQL. formprep launched from a token that did not load the user profile does not see tabula.ini and waits on the FORMPREP INPUT step.
<!-- harvest-tip:intake-in_ens_b8960ece3b64_s6 -->
- sqlcmd -W and -y/-Y cannot be used together. In remote PowerShell, [EXEC] is a type literal, and the procedures table is T$EXEC. Build the dollar with [char]36.
<!-- harvest-tip:intake-in_88afef55fbb84995 -->
- bobhours create_entry merges customer/project/description on same idempotency_key when status=open; closed rows immutable. Owner detail in launcher/agent-rules and hours-* skills (FR #1229).
<!-- harvest-lessons-eof -->
