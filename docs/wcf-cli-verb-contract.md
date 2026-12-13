# Thin WCF CLI verb contract (FR #836, promoted FR #844)

**Implementation:** `v2/apps/priority-saas-wcf/bin/priority-wcf.mjs` (npm package folder name `priority-saas-wcf`; CLI binary `priority-wcf`)  
**JSON helpers:** `v2/apps/priority-saas-wcf/lib/json-out.mjs`  
**Prepare:** `v2/apps/priority-saas-wcf/lib/prepare.mjs` — the only in-repo prepare client for this CLI  
**Reply schema:** `schemas/wcf-cli-reply.schema.json`

**priority-mcp is the source of truth.** Bobiverse vendors a git pin of this app into `airc/priority-worker` (see bobiverse FR #10026; pin + tag procedure FR #845 / `docs/wcf-cli-vendor-bobiverse.md`). Do not ship a second prepare client beside `priority-wcf.mjs`. Guard test: `v2/apps/priority-saas-wcf/tests/test_fr844_shared-thin-cli-contract.test.mjs`.

## Verbs (summary)

| Family | Verbs |
|--------|--------|
| Session | `probe`, `session`, `whoami`, `companies` |
| Form | `form start`, `form rows`, `form set`, `form save`, `form subform`, `form columns`, `form new`, `form delete`, `form action` |
| Entity | `entity edit form|procedure|report|interface` (ENAME-scoped dictionary edit; optional `--prepare`) |
| Prepare | `prepare form`, `prepare procedure`, `prepare report`, `prepare interface` (exactly one `--name`; refuses `--names`, `--all`, `--pending`, and bulk) |
| Procedure | `proc start`, `proc continue` |
| Table | `table exists`, `table columns`, `table column add`, `table create` (SQL `sqlProfile` or `dictionaryForms.tableCreate` SDK walk — FR #852) |
| Stub | `stub create` (generator forms EFORM / EPROG / EREP / EINTER; FR #853) |
| Interface | `interface list`, `interface run`, `interface map set` |
| Report | `report run` |
| Batch | `batch` (reads `request.json`) |

Run `priority-wcf help` and `priority-wcf help <verb>` for flags. `--dry-run` resolves instance + verb without login (FR #846): on success stdout carries `instanceId`, `verb`, and `write`; allowlist refuses (`instance_unknown`, `no_instances_file`, …) use the same codes and exit `2` as non-dry-run paths, always before login. Write verbs without `allowLive` still refuse with `live_refused` / `writes_require_allowLive` on the live CLI path only.

## Stdout envelope

Every process prints **one JSON object** on stdout (UTF-8, trailing newline). Shape:

```json
{ "ok": true, "...": "verb-specific fields" }
{ "ok": false, "reason": "<stable_code>", "errors": [ { "source", "severity", "text" } ], "retryable": false }
```

Prepare-family replies include `errors[]` with structured prep walk rows (`source`, `severity`, `text`). Failures use stable `reason` codes consumed by agents and tests.

### Prepare family (FR #847)

Verbs: `prepare form`, `prepare procedure`, `prepare report`, `prepare interface` — each takes `--instance <id>` and `--name <ENAME>` (or `request.json` keys).

| Field | Meaning |
|--------|---------|
| `walkOk` | WCF prep walk ended with no `Blocker` rows in the walk scrape (`walkProcSteps` + optional `FORMPREPERRS` for **form** only). |
| `compileOk` | Walk reached `end` with `formprepErrs` 0 (FORMPREPERRS rows scraped for **form** only). **FR #1198:** can be true when `walkOk` is false (e.g. procedure `:$.` unresolved-identifier messages) — match prep file mtime + `formprepErrs`, not gate `reason`. |
| `preparedClaim` | **Web-actionable** prepared: for default `prepare form` (`FORMPREPDRCT2`), stays **false** even when the OData gate passes — direct reprep runs `RMFORMPREP -T` only (FR #1159). Procedures/reports still use the EXECPREPLOCK gate. `--no-gate` skips the gate (never claim prepared). |
| `gateSkipped` | Present on **success** when `--no-gate`: gate was not evaluated; use `compileOk` and file mtime for compile proof. |
| `gate.dictPreparedClaim` | When present: OData/SQL saw `UPD=N` and `LASTPREPDATE` advanced, but `preparedClaim` was withheld for web form open (FORMPREPDRCT2). |
| `ok` | Default (gated): `walkOk && preparedClaim`. **`walkOk` alone is not prepared.** Dictionary lock + rewritten `.p` is not enough for form action (FR #1159). **`--no-gate`:** `ok` follows **`compileOk`** (exit 0); `preparedClaim` stays false and stdout omits failure `reason` — gate outcome is only in `gate.status=skipped` / `gateSkipped`. |
| `errors[]` | Walk rows, `FORMPREPERRS` scrape (forms), and gate/policy rows. On **`ok: false`**, `errors[]` length is always ≥ 1 (never an empty array). On success, `errors[]` may be `[]` or carry non-blocker `Info`/`Warning` only. |
| `gate` | Gate snapshot (`status`, `preparedClaim`, optional `message` / `hint`). `gate.status=unavailable` with `walkOk: true` → exit `4` (`prepare_gate_failed`). |

Golden shapes: `v2/apps/priority-saas-wcf/fixtures/reply-prepare-*.json` (one success or fail exemplar per kind). Tests: `fr-847-prepare-deterministic.test.mjs`.

**FR #1159 — `prepare form` / web open:** `FORMPREPDRCT2` may advance `EXECPREPLOCK` while the web client still reports unprepared. `reason: form_direct_reprep_not_web_prepared`, `gate.dictPreparedClaim: true`, `preparedClaim: false`. Playbook: `docs/skill-sources/programming/FORM_PREP_WEB_DIRECT_REPREP.md`. Full compile needs Form Preparation (`RMFORMPREP` without `-T`; walker FR #1158).

**FR #1043 — `prepare form` vs EFORM/EXEC:** search starts on `EFORM`. When that catalog has no row but `EXEC` lists the same `ENAME` with `TYPE=F`, prepare activates `FORMPREPDRCT2` from `EXEC` (`catalog=EXEC`, optional `eformAbsent: true`). If `EXEC` shows the form but activation fails, `reason` is `form_on_exec_not_eform` (not `name_missing`). Tests: `fr-1043-prepare-eform-exec.test.mjs`.

### Proc start / report run smoke (FR #851)

`proc start --instance <id> --name <ENAME>` and `report run --instance <id> --name <ENAME>` (alias `proc start --ptype R`) return agent smoke JSON with **`urls[]`** (from SDK `displayUrl` steps; may be empty) and **`errors[]`** (walk messages with `source`, `severity`, `text`). An ended walk with no URLs and no walk errors is **`ok: true`** with **`empty: true`** (exit 0). Blocker severity in `errors[]` yields **`ok: false`**. Stdout omits internal `walkSteps`; use dumps `proc.json` / `report.json` for full walk detail (`lib/proc-smoke.mjs`).

Golden: `v2/apps/priority-saas-wcf/fixtures/reply-proc-start-smoke-empty.json`, `reply-report-run-smoke-blocker.json`  
Tests: `v2/apps/priority-saas-wcf/tests/fr-851-proc-report-smoke.test.mjs`, `report-run.test.mjs`

## Process exit codes (FR #836 / FR-011)

| Code | Meaning |
|------|---------|
| `0` | `ok: true` |
| `2` | Usage, allowlist, request file, or default operational failure (`exitCodeForFail` default) |
| `3` | Auth / identity (`login_failed`, `api_licence`, `token_expired`, `user_unidentified`, …) |
| `4` | Prepare walk finished but gate unavailable (`prepare_gate_failed` + `walkOk` + `gate.status=unavailable`) |

Explicit `fail(..., exit)` overrides the table above.

## Secrets (CAST IRON)

1. **Allowlist** (`PRIORITY_SAAS_WCF_INSTANCES` or `%USERPROFILE%\.priority-saas-wcf\instances.json`) holds **paths and identity only** — never passwords, tokens, or `authorization` values. `readAllowlist` refuses secret-shaped keys (`instances_secret_key_forbidden`).
2. **Bearer tokens** live in files under `C:\passwords\` (or `PRIORITY_PASSWORDS_ROOT` for tests). Allowlist `tokenFile` must point under that directory (`token_file_outside_passwords` when not).
3. **Env fallback:** `PRIORITY_SAAS_TOKEN` for one-shot runs; still never commit or log values.
4. **Redaction:** `json-out.mjs` strips JWT-like strings and secret keys from emitted JSON.

Connection / ODBC / tabula password files use the same off-git rule: only `C:\passwords\` paths in config; agents read files at runtime.

## Contract tests

Golden fixtures: `v2/apps/priority-saas-wcf/fixtures/reply-*.json`  
Hostile tests: `v2/apps/priority-saas-wcf/tests/fr-836-contract-schema.test.mjs`, `allowlist.test.mjs`

## Airc default switch gate (FR #849)

Bobiverse must **vendor-bump** the git pin of this app into `airc/priority-worker` (**tag → vendor → then flip default**). Do not merge bobiverse work that retires SOAP/WINRUN prepare defaults (#10029) until the vendor pin (#10026) matches a released priority-mcp tag. Checklist: [airc-vendor-bump-before-prepare-default-checklist.md](./airc-vendor-bump-before-prepare-default-checklist.md).

## Agent playbook on CLI failure (FR #858) — CAST IRON

When stdout JSON has **`"ok": false`** (any verb, including prepare):

1. Treat `reason`, `errors[]`, and the process exit code as final for this attempt — do not improvise a second transport path.
2. **Do not hand-walk SOAP** or invent WCF envelopes (no manual `SOAPAction`, raw `service.svc` bodies, WINRUN, or parallel clients). Use only `priority-wcf.mjs` / MCP tools bound to it (#842).
3. **File an FR or issue on `SimonBarnett/priority-mcp`** via `tools\Report-FomprepIntakeIssue.ps1` with verb, instance id, redacted JSON, and intent. Missing capability → extend this package in a PR, not a one-off SOAP script.

## Related

- Vision: `docs/feature-request-priority-wcf-verbs-2026-11-26.md`
- Parent digest: #834 / #835
- FR #849 checklist: `docs/airc-vendor-bump-before-prepare-default-checklist.md`