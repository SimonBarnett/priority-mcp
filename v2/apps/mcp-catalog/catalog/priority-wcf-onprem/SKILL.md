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

`--no-gate` (FR #1198): on compile success stdout has `ok: true`, `compileOk: true`, `gateSkipped: true`, and `preparedClaim` false — not a failure `reason`. That still does not mean web-prepared or CAST IRON gated. Never SQL-update `UPD`.

**FR #1159 — web vs dictionary:** default `prepare form` walks **FORMPREPDRCT2**
(`RMFORMPREP -T`). When the OData gate passes, JSON may show `gate.dictPreparedClaim:
true` but `preparedClaim: false` and `reason: form_direct_reprep_not_web_prepared`.
That is expected: lock rows moved but the web client may still refuse `formStart`.
Run full Form Preparation on the desktop (or FR #1158 walker when shipped). Playbook:
`docs/skill-sources/programming/FORM_PREP_WEB_DIRECT_REPREP.md`.

## What prepared the forms on 2026-12-08

Four new forms on company `demo` reached `EXECPREPLOCK.UPD = N`. `LASTPREPDATE` is a Priority integer, not a datetime. It moved:

| ENAME | T$EXEC | UPD | LASTPREPDATE |
| --- | --- | --- | --- |
| ZMED_RPTOUTPUT | 118650 | N | 20479220 |
| ZMED_RPTPARAMS | 118651 | N | 20479259 |
| ZMED_RPTLOG | 118652 | N | 20479261 |
| ZMED_RPTLOGPAR | 118653 | N | 20479263 |

Each `prepare form --no-gate` ended with `walkOk: true`, `formprepErrs: 0`, `compileOk: true`, `gateSkipped: true`. That JSON does not prove CAST IRON prep. The SQL above does. Never `UPDATE EXECPREPLOCK SET UPD = 'N'`.

Do this in order. Stop when `UPD` is `N` and `LASTPREPDATE` has moved for that `T$EXEC`.

1. `whoami` returns `ok: true` and `userLogin`. Then `prepare form --instance <id> --name <ENAME> --no-gate`.
2. `session_busy` ("already connected") means `logout()` left the server session. Recycle the IIS pool that hosts WCF once, then run the one prepare that matters. Do not recycle between SQL edits.
3. `name_missing` on a form that exists: the client must `formStart` with auto-retrieve `1`, search `EFORM`, then `EXEC` unless the miss is `session_busy`. `EXECMODULE` did not make `EFORM` list the form. `EXEC` did.
4. "Can't open INDEXES for table": insert `INDEXES (T$TABLE, TYPE, PRIO)` as `TYPE` `A`, `PRIO` `1`. Do not supply `T$KEY`; it is an identity. Then one `INDCLMNS (T$KEY, T$COLUMN, PRIO)` row, `PRIO` `1`, for the form's ID column only. An `INDEXES` row with no `INDCLMNS` crashes `prep.q` at `KEYCOL` (`Cannot fetch unopened cursor`) and writes a `cd_FORMPREP.exe_*.dmp`.
5. **(FR #1083)** A second `INDCLMNS` column on that A key (ID plus KLINE, or ID plus LOGID) makes the generated insert `SELECT MAX( col1, col2 )`. Prep reports `/INSERT`, line 7, parse error at a comma. Leave the composite uniqueness on the SQL unique index. The form A key stays **one** column. Playbook: `docs/skill-sources/programming/FORM_PREP_FORM_A_KEY.md`.
6. The ID column on the form must be `FORMCLMNS.IDCOLUMN = 0` and `ORD = 0`. `IDCOLUMN = 1` was reported as the ID key column missing from the form. `MESSAGE` held the start of that sentence and `CMESSAGE` the rest.
7. Form-level trigger text is `FORMTRIGTEXT`. Column CHOOSE text is `FORMCLTRIGTEXT` (`NAME`, `TRIG` `-1`). A form can have zero `FORMTRIGTEXT` rows and still fail on a column choose. `PROGPARAM` has `PROG` and `EXPR`. It has no `EXEC` column and no `VALUE` column.
8. `ERRMSG 1` fails with "there is no message number 1" even after a `TRIGMSG` insert. A quoted `ERRMSG '…'` parses as `parse error at or near symbol`. `GOTO 90 WHERE NOT EXISTS (SELECT …)` does not compile. See `docs/skill-sources/programming/FORM_PREP_ERRMSG_MESSAGES.md`. To get `ZMED_RPTOUTPUT` through prep, POST-INSERT and POST-UPDATE were reduced to `LABEL 90`. That prepared the form. It does not rebuild the parameter rows. Put the real trigger back only when it compiles, then prepare again and re-read `UPD`.
9. An empty comment `/* */` crashed `FORMPREP` (dump under `D:\priority\tmp`) and left the previous `FORMPREPERRS` rows. `prep.err` kept the older timestamp. A comment that compiled looked like `/* Heading */`. After a crash, trust `prep.err`'s write time, not the error form.
10. `prep.err` is UTF-16. The first line is `#line 1 <form>/<trigger>`. That name is the program that failed. `ZMED_RPTPARAMS/INSERT` was the generated insert, not a hand-written INSERT trigger. `FILL_CHOOSE_F<id>_<column>` is a CHOOSE even when `FORMPREPERRS` says `/INSERT`.
11. A CHOOSE of `UNION` selects with three values (`'CHAR', 'Char', '1'`) failed at the comma. Two columns, one `SELECT`, compiled: `SELECT 'CHAR', 'Char' FROM DUMMY;`. The prepared `PARAMTYPE` choose offers `CHAR` only until a legal list is put back and the form is prepared again. See `docs/skill-sources/programming/FORM_PREP_CHOOSE_FIELD.md`.

`errors[].text` joins `MESSAGE` and `CMESSAGE` with no added space. Read that joined line. Also read `prep.err` when the joined line still ends mid-word.

## Subform links that survived prepare on 2026-12-09

The parent form is the header, `ZMED_RPTOUTPUT`. `ZMED_RPTPARAMS` and `ZMED_RPTLOG` are subforms of it. `ZMED_RPTLOGPAR` is a subform of `ZMED_RPTLOG`.

What stayed after `prepare form --no-gate` on all four, with `formprepErrs: 0` and `EXECPREPLOCK.UPD=N`, `LASTPREPDATE` `20480290`:

- `FORMLINKS`: header to parameters (`POS` 1), header to log (`POS` 2), log to log-parameters (`POS` 1).
- `FORMJOINS`: parent `ID` to child `ID`, `TCOL` 0, `WEIGHT` 100.
- `FORMCLMNSA` on each child `ID`: `DO` 0, `EXPR` `= :$$.ID`. Child `ID` columns `HIDE=H`, `EXPRESSION=Y`.

What prep deleted, so do not ship it as the pattern:

- `FORMJOINS.TCOL` set to the child column id. Prep removed the joins. Stock joins use `TCOL` 0 (seen on form 217 / parent 1215).
- Joins with no `FORMLINKS` row. Prep removed those too. The expression rows stayed, which is not proof the join stayed.
- A second join on `LOGID`. Prep of the log form removed it. The log automatic key is `ID` only. Do not add `LOGID` as a second A-key column.

Full steps and the stock row shape: `docs/skill-sources/programming/FORM_SUBFORM_LINKS.md`.

Query the lock as `[T$EXEC], UPD, LASTPREPDATE`. The column is not `EXEC`. Never SQL-update `UPD`.

Worked before the dictionary was right:

- Public host plus the `service.svc` path that returned HTTP 200 (`/wcf/wcf/service.svc` on that IIS site). Loopback and `/wcf/service.svc` did not log in.
- CLI `--instance` id with no backslash. The SQL instance name stays in `sqlcmd -S`.

`Priority program crashed` with the dump path is copied into `errors[]` (FR #1064). When that crash happened, stale `FORMPREPERRS` rows from an older `prep.err` are omitted (FR #1077).

## When `ok` is false

Stop. File an issue on SimonBarnett/priority-mcp with the verb, instance id, and redacted JSON. Use `tools/Report-FomprepIntakeIssue.ps1`. No passwords, tokens, or password-file contents.

## Related

- `priority-saas-wcf`
- `priority-formprep`
- `priority-saas-oidc-login`
