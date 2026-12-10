---
name: priority-formprep
description: >
  Prepare one Priority form by internal name (ENAME) via Web SDK (EFORM + FORMPREPDRCT2).
  SQL-gate on EXECPREPLOCK.UPD=N and LASTPREPDATE advanced. Return FORMPREPERRS on fail.
  Use when the user says prepare a form, form prep, FORMPREP, compile a Priority form,
  or /priority-formprep. User allowlists instances; never invent a WCF URL.
---

# Priority named-form prep

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Grab this skill from catalog MCP `https://mcp-priority.ntsa.uk/mcp` (`get_skill`). Compile **locally** against an instance the **user** listed. This catalog does not call SQL or WCF.

The CE DEV1 pack at repo-root `src\Prepare-NamedForm.ps1` is a separate in-flight agent path. Do not change it.

## Hard rules

1. Never report **web prepared** unless `ok=true` **and** `preparedClaim=true` on thin WCF. **`gate.dictPreparedClaim`** (`UPD='N'` + `LASTPREPDATE` advanced after **FORMPREPDRCT2**) is dictionary compile only — not form action (FR #1159).
2. Never `UPDATE … SET UPD='N'` to fake success.
3. Never invent `webBaseUrl`, SQL instance, or company. Only ids from the user’s allowlist.
4. Never log the web password. CredMan only.
5. One name per call. SDK “successfully completed” is not success. `PREPMSG` severity Info can still be an Errors Report HTML URL. Fetch that URL text. SQL-gate `UPD=N` and `LASTPREPDATE`.
6. If `instances.json` is missing or empty: **stop** and tell the user to fill it. Do not recon-guess live.

## Allowlist (user fills this)

`%USERPROFILE%\.priority-formprep\instances.json`  
Override: env `PRIORITY_FORMPREP_INSTANCES`.

Copy `instances.example.json` from `get_runner_files`. Many instances are allowed. Passwords stay in CredMan (`credentialTarget`). `allowLive` defaults false. A `via=irc` cred persist needs that allowlist row first: write the JSON without secrets, then send the cred. The IIS host on a prep URL may differ from the CUSTCON web URL. Read the site bindings on the box.

## Loop

1. `list_instances` (local plugin) or read the JSON (no secrets in stdout besides ids/titles).
2. If more than one instance and the user did not name an id, ask.
3. Prepare:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Prepare-NamedForm.ps1 -InstanceId <id> -Name <ENAME>
```

Or local MCP tool `prepare_form` `{ instance_id, name }`.

4. Report `ok`, `reason`, lastprep before→after, upd before→after, every `errors[]` line.
5. `no_cred` → stop; human sets CredMan for that row’s `credentialTarget`.
6. `ok=false` → return FORMPREPERRS lines. Do not SQL-flip. Do not re-prep in a loop without a form change.

## Success / errors

| `ok` | `reason` | Meaning |
|------|----------|---------|
| true | prepared | UPD=N and lastPrep advanced |
| false | still_unprepared | Still UPD=Y (also when Form Generator has not painted FCLMN ÔÇö SDK/FORMPREPERRS empty) |
| false | lastprep_unchanged | UPD=N but date did not move |
| false | name_missing | ENAME missing from `T$EXEC` **or** no `EXECPREPLOCK` row (Prepare-NamedForm INNER JOINs lock ÔÇö seed UPD=Y LASTPREPDATE=0 before first prep) |
| false | no_cred | CredMan missing |
| false | instance_unknown | id not in allowlist |
| false | live_refused | Looks live/PRI and allowLive is false |
| false | form_direct_reprep_not_web_prepared | `walkOk` + dict gate passed on FORMPREPDRCT2; web client may still refuse form open |

On **fail**, `errors[]` always includes `source=FORMPREPERRS` (rows `TYPE: MESSAGE/CMESSAGE`, or “returned no rows after failed prep”). On **success**, FORMPREPERRS is omitted (clean compile leaves that form empty).

### `There is no message number N for … form` (FR #1070)

Prep failed because **ERRMSG N** / **WRNMSG N** text is missing in the **system**
dictionary for that form’s **EXEC** (`T$EXEC`). **EXTMSG** is not ERRMSG text;
a lone **`INSERT INTO TRIGMSG`** does not fix column-trigger ERRMSG or FORMMSG-only rows.

| Trigger text source | Message table | Continuation |
|---------------------|---------------|--------------|
| `FORMTRIGTEXT` (row/form) | **TRIGMSG** | **TRIGMSGTEXT** |
| `FORMCLTRIGTEXT` (column) | **TRIGCLMSG** | **TRIGCLMSGTEXT** |
| Form Generator → Error & Warning Messages | **FORMMSG** | FORMMSG sub-level |

Use **NUM > 500** for new custom messages. Named Form Prep / SaaS WCF append an
FR #1070 hint on matching FORMPREPERRS lines. Playbook:
`docs/skill-sources/programming/FORM_PREP_ERRMSG_MESSAGES.md`.

### Column CHOOSE-FIELD parse error (FR #1080)

`FORM/INSERT, line N: parse error` with **`FILL_CHOOSE_*`** in `prep.err` or walk text
is **CHOOSE-FIELD** on **`FORMCLTRIGTEXT`**, not row INSERT. Use **two** columns per
`SELECT` in the CHOOSE query (no third sort literal on this build). SaaS WCF / runners
relabel `/INSERT` when context includes `FILL_CHOOSE_*`. Playbook:
`docs/skill-sources/programming/FORM_PREP_CHOOSE_FIELD.md`.

### Multi-column TYPE A form key (FR #1083)

`FORM/INSERT, line N: parse error` with **`SELECT MAX( col1, col2)`** in `prep.err`
means the preparer read a **multi-column** dictionary **TYPE=A**, **PRIO=1** index as
the form A key. On this on-prem build that SQL does not parse. For prep, keep **one**
column on **A / PRIO 1**; enforce composite uniqueness on a **separate** unique index.
Playbook: `docs/skill-sources/programming/FORM_PREP_FORM_A_KEY.md`.

Proc default `FORMPREPDRCT2` (Reprepare Form). Do not switch to `FORMPREPDRCT` unless the user pinned it; that proc can claim success without moving LASTPREPDATE.

## Procedures / reports (TYPE=P / R)

Named Form Prep does **not** prepare procedures. `EFORM` search returns form-not-found for `TYPE=P` (e.g. `ZCLA_BUILD`). Use **priority-procedure-prep** (`EXEC` → `REPPREPDIRECT2`, runner `src\Prepare-NamedProcedure.ps1`). Gate on `UPD=N` and `system\prep\d{T$EXEC}.prp` mtime — `LASTPREPDATE` may stay 0.

## WCF compile warnings (2026-09-28)

SDK step `messagetype=error` with text:

`Variable with two different types : SORT`

is a **trigger :VAR type clash** (see **priority-procedure-style**). Fix the trigger, then re-prep. Prep may still print “successfully completed” after the error — **do not trust that toast**; require UPD=N + LASTPREPDATE↑ and a clean errors list.

### `formStart` still “unprepared” after SQL gate (FR #1159)

`FORMPREPDRCT2` runs `RMFORMPREP -T` (direct `.p` rewrite). `EXECPREPLOCK.UPD=N` +
advanced `LASTPREPDATE` does **not** clear the web “form is unprepared” message.
Full **Form Preparation** (`RMFORMPREP` without `-T`) is required for web open.
Playbook: `docs/skill-sources/programming/FORM_PREP_WEB_DIRECT_REPREP.md`.

On CE DEV, stock forms (`PART`, `LOGPART`) may open after direct reprep; many
`ZCLA_*` still return *unprepared* on **direct** `formStart`.

**Workaround for UAT/smoke:** open the **parent** that works (`PART`) then `startSubForm('ZCLA_PARTLONGDESC')` / `ZCLA_PARTLONGDREV` / child `ZCLA_PARTLONGDHIST`. See **priority-uat-wcf**.

## On-prem formprep and the parent `.crs`

A console helper that prepares procedures returns `not_type_p` for TYPE=F. Interactive prepare is `formprep.exe -g <ENAME>` or Form Generator.

Preparing a subform rewrites `system\prep\d{parent T$EXEC}.crs`. `access is denied (5)` means the Windows user (often an unelevated Administrators member) cannot create that file because Users have only read and execute on `system\prep`. Grant that user Modify with object and container inherit, then start prepare again. Do not flip `UPD`. Detail: `FORMPREP_SHADOW_TABLES.md`.

## Session 0 / LocalSystem (WINACTIV)

WINACTIV / headed Form Prep from airc **LocalSystem Session 0** does not complete Form Prep (hangs). Use an interactive unlocked desktop session, Named Form Prep Web SDK (`Prepare-NamedForm.ps1` / CredMan), or another non-Session-0 path. Do not treat a Session 0 hang as a dictionary compile failure.

## Not this catalog

Do not call `prepare_form` on `mcp-priority.ntsa.uk`. That host has no ERP SQL. Write runner files from `get_runner_files` (or use the Grok plugin) and run them where WCF and dictionary SQL are reachable.

## Related Medatech lessons (lazy)

For install/SSL/bin_95/ops prose from the Medatech network dump, resolve via **priority-skill-dag** (do not load the whole corpus):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\priority-skill-dag\Resolve-SkillDag.ps1 -Query "<intent>"
```


## After a move: unprepared forms (SC263320, SC263343)

Issue type: after a cloud or test move, users hit an unprepared-form message. Preparing the entities restored access. These examples enrich this skill. They are not a second preparation skill.

SC263320, 2026-10-22 11:52 BST: support recorded that all forms were prepared and the customer confirmed on the phone that it was resolved.

SC263343: on 2026-10-26 13:40 GMT the technician had not reproduced the message, and prepared all forms and procedures anyway. On 2026-10-28 13:15 GMT the customer said it looked okay.

The exact menu clicks and command options were not recorded. Do not invent them. Named form success here is still `EXECPREPLOCK.UPD=N` and `LASTPREPDATE` advanced. A batch of forms is **prepare-all-unprepared-priority-forms**. Procedures are not prepared by this skill. SC263343 also prepared procedures: use **priority-procedure-prep** (`UPD=N` and `system/prep/d{T$EXEC}.prp` mtime). Do not flip `UPD` in SQL.

Not every outage is an unprepared form. Capture the message and whether it followed a move. Global preparation needs an approved window. No direct edits of compiled files or the dictionary to fake a prepare.

Not proven: compile output and a full regression matrix. Phone confirmation and "looks okay" are the recorded checks, not a matrix.
