---
name: priority-wcf-onprem
description: >
  On-prem tabula setup for the priority-wcf.mjs Web SDK client: allowlist
  path, wcfUrl, instance id, passwordFile, whoami, and form prepare lookup.
  Use when: on-prem WCF, tabula.ini, Airc priority-worker, apidev,
  instances.json, EFORM name_missing, EXEC form lookup, already connected,
  /priority-wcf-onprem.
---

# On-prem WCF (`priority-wcf-onprem`)

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Same CLI as `priority-saas-wcf`: `v2/apps/priority-saas-wcf/bin/priority-wcf.mjs`.
Bobiverse vendors a pin under `airc/priority-worker`. Do not start a second client.

Learned on an on-prem IIS host, company `demo`, tabulaini `tabula.ini`, 2026-12-08.
Do not copy that host's names into another allowlist. Fill only what the operator named.

## Allowlist

Default file: `%USERPROFILE%\.priority-saas-wcf\instances.json`.
Override with `PRIORITY_SAAS_WCF_INSTANCES` or `--instances`.

The Airc console runs as LocalSystem. It does not see a logged-on user's profile.
Its file is:

`C:\Windows\system32\config\systemprofile\.priority-saas-wcf\instances.json`

Required fields: `id`, `host`, `tenant`, `company`, `user`.
Password login also needs `auth: "password"`, `passwordFile` under `C:\passwords`, and `tabulaini` (`tabula.ini` on tabula).
`allowLive` stays false until the operator allows writes.
Never put the password in the JSON, the IRC line, or a commit.

`id` must match `^[A-Za-z0-9][A-Za-z0-9._@-]{0,63}$`. A backslash or slash is rejected (`instance id is not usable`). The SQL instance name is not the CLI `--instance` id.

`host` is the public hostname. `wcfUrl` must be the `service.svc` that answers. Password login does not probe. A host-only URL gets `/wcf/wcf/Service.svc` appended and fails with `Can't connect to server` when that path is wrong.
On one IIS site, `https://127.0.0.1/wcf/service.svc` was HTTP 404 and `https://127.0.0.1/wcf/wcf/service.svc` was HTTP 200. Loopback and the short host name still failed login. The working URL used the public host plus the path that returned 200.
The example row in `instances.example.json` uses `/wcf/service.svc`. Confirm the path on the site. Do not assume the example path.

The user must have an API licence. `whoami` must return `ok: true` and `userLogin` before any prepare.

## Form lookup

`prepare form` runs `FORMPREPDRCT2`.
`lib/form.mjs` calls `formStart` with auto-retrieve `1`. With `0`, `getRows` came back empty and prepare reported `name_missing` on a form that existed.

Search `EFORM` first. If that returns no row and the message is not "already connected", search `EXEC` and activate from there. `EXEC` returned `ZMED_RPTOUTPUT` (type `F`) when a filtered `EFORM` search returned nothing. Linking the form in `EXECMODULE` to the same module as a form `EFORM` does list did not make `EFORM` return it.

"Already connected" is `session_busy`, not `name_missing`. `logout()` in the client finally block does not drop the server session. Recycle the IIS pool that hosts WCF only to clear that session, then run the one call that matters. Do not recycle as a routine prepare step.

`--no-gate` sets `reason` to `prepare_gate_skipped` and leaves `preparedClaim` false. That flag does not mean the form prepared. Prepared means `EXECPREPLOCK.UPD = N` and `LASTPREPDATE` moved. Never SQL-update `UPD`.

## What the 2026-12-08 prepare walk showed

These are dictionary facts from that walk. They are not a claim that the forms prepared. `UPD` was still `Y` when the session stopped.

Worked:

- `whoami` with `ok: true` before prepare.
- Public host plus the `service.svc` path that returned HTTP 200 (`/wcf/wcf/service.svc` on that IIS site).
- CLI id with no backslash. The SQL instance name stayed the SQL instance name.
- `formStart(..., 1)` and the `EXEC` fallback. The walk then reached `FORMPREPDRCT2` and `lastType: end`.
- Dictionary **TYPE `A`, PRIO `1`** (form key) that prep can open: `INDEXES` (`T$TABLE`, `TYPE`, `PRIO`) and **one** `INDCLMNS` row per that key (`T$KEY`, `T$COLUMN`, `PRIO`). `T$KEY` on `INDEXES` is an identity; insert the parent without it, then insert `INDCLMNS`. **Do not** put a composite (e.g. ID + KLINE) on TYPE A PRIO 1 — prep emits `SELECT MAX(col1, col2)` and fails to parse. Composite uniqueness stays on the physical/SQL unique index and TYPE U, not extra A-key columns. Playbook: `docs/skill-sources/programming/FORM_PREP_FORM_A_KEY.md` (FR #1083).
- The form's own key column on working forms had `FORMCLMNS.IDCOLUMN` `0` and `ORD` `0`. This form's `ID` had `IDCOLUMN` `1` and `ORD` `1`. Prep said the ID key column was missing from the form. Setting `IDCOLUMN` and `ORD` to `0` got prep past that message and into trigger compile.

Did not prepare the form:

- An `INDEXES` row with no `INDCLMNS` child. `prep.q` crashed: `KEYCOL Cannot fetch unopened cursor`.
- **Two-column TYPE A PRIO 1** (`INDCLMNS` for ID and KLINE). `prep.err` contained `SELECT MAX( ID, KLINE) INTO …` and the walk reported `/INSERT`, line 7: parse error at comma. Single-column A key prepared past that step; see FR #1083.
- `EXECMODULE` alone, as a way to make `EFORM` list the form.
- `TRIGMSG` number `1` inserted for the form. Prep still said there is no message number `1`.
- Trigger SQL that names `PROGPARAM.EXEC` and `PROGPARAM.VALUE`. That table's columns are `COLUMN`, `EXPR`, `HIDE`, `NAME`, `POS`, `PROG`, `TITLE`, `TYPE`, `WIDTH`. Replacing `WHERE EXEC` with `WHERE PROG` and `VALUE` with `EXPR` did not clear the compile errors in the next walk. `FORMPREP` then crashed. `UPD` stayed `Y`.
- **Column CHOOSE-FIELD** on `PARAMTYPE`: source is **`FORMCLTRIGTEXT`** (TRIG -1 / CHOOSE-FIELD), not `FORMTRIGTEXT` — that form had **zero** row trigger text rows. A three-column CHOOSE `UNION` (`'CHAR', 'Char', '1'`) failed at the comma on line 7; **`tmp\prep.err`** named cursor `FILL_CHOOSE_*`. This build accepts **two** SELECT columns per branch (drop the third sort literal). FORMPREPERRS mislabeled the step as **`/INSERT`**; treat **`FILL_CHOOSE`** as CHOOSE-FIELD compile. Playbook: `docs/skill-sources/programming/FORM_PREP_CHOOSE_FIELD.md` (FR #1080). `prepare form` relabels `/INSERT` → `/CHOOSE-FIELD` in `errors[]` when walk or prep text includes `FILL_CHOOSE_*`.

Read `FORMPREPERRS.MESSAGE`, not `CMESSAGE`. `CMESSAGE` was the tail `sing from <form> form.` The same row's `MESSAGE` started `ID key column (from A or U key of <table> base table)`. The client still prefers `CMESSAGE`. See issue 1063. `Priority program crashed` with the dump path is copied into `errors[]` (FR #1064). When that crash happened, omit stale FORMPREPERRS rows left from an older `prep.err` (FR #1077).

## When `ok` is false

Stop. File an issue on SimonBarnett/priority-mcp with the verb, instance id, and redacted JSON. Use `tools/Report-FomprepIntakeIssue.ps1`. No passwords, tokens, or password-file contents.

## Related

- `priority-saas-wcf`
- `priority-formprep`
- `priority-saas-oidc-login`
