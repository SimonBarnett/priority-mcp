---
name: priority-procedure-prep
description: >
  Prepare one Priority procedure or report by internal name (ENAME) via Web SDK
  (EXEC + REPPREPDIRECT2). SQL/file-gate on EXECPREPLOCK.UPD=N and
  system/prep/d{T$EXEC}.prp mtime advanced. Use when the user says prepare a
  procedure, reprepare procedure, REPPREPDIRECT2, TYPE=P prep, or
  /priority-procedure-prep. User allowlists instances; never invent a WCF URL.
---

# Priority named-procedure prep

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Authoritative procedure: `docs/skill-sources/programming/PREPARE_PROCEDURE.md`.

Grab this skill from catalog MCP `https://mcp-priority.ntsa.uk/mcp` (`get_skill`). Compile **locally** against an instance the **user** listed. This catalog does not call SQL or WCF.

Repo runner (CE DEV1 pack): `src\Prepare-NamedProcedure.ps1` + `src\sdk\run-repprep-via-exec.mjs`.

Portable path (customer / airc box): same `run-repprep-via-exec.mjs` with `--name --url --company --user` and env `PRIORITY_SDK_PASSWORD`; SQL-gate `EXECPREPLOCK` + `PrepDir\d{T$EXEC}.prp` yourself. Do not retarget frozen CE `AllowedComputer` pins.

## Hard rules

1. Never report prepared unless `ok=true` **and** `UPD='N'` **and** `d{T$EXEC}.prp` mtime advanced on **that instance**.
2. Never `UPDATE … SET UPD='N'` to fake success.
3. Never invent `webBaseUrl`, SQL instance, or company. Only ids from the user’s allowlist.
4. Never log the web password. CredMan or a local cred file outside git only.
5. One name per call. SDK toast alone is not success. `PREPMSG` severity Info can still be an Errors Report HTML URL. Fetch that URL text. Do not treat Info as success when the path is an errors report. SQL-gate `UPD=N` and `.prp` mtime.
6. If `instances.json` is missing or empty: **stop** and tell the user to fill it.
7. Do **not** use Named Form Prep (`EFORM` / `FORMPREPDRCT2`) for `TYPE=P` — it returns form-not-found.
8. `formStart(EXEC)` needs **API Licence** (`USERSB.REST='Y'`) — see **priority-api-licence-wcf**.
9. `prepare form` (`FORMPREPDRCT2`) on a `TYPE=P` name can return `formprepErrs` 0 and still leave `d{T$EXEC}.prp` untouched. Use `prepare procedure` (`REPPREPDIRECT2`).
10. Vendor CLI `--no-gate` (FR #1198): stdout `ok: true` when `compileOk` is true (`formprepErrs` 0 and walk reached end); `gateSkipped: true` and `preparedClaim` false. Gate proof is separate — SQL `UPD` / `.prp` mtime when you need CAST IRON prepared. Procedure walks may show walk `Blocker` rows for `:$.` unresolved identifiers while `compileOk` is still true. Set `EXECPREPLOCK.UPD='Y'` only to force the next prepare. Never SQL-set `UPD='N'`.

## Allowlist

`%USERPROFILE%\.priority-formprep\instances.json`  
Override: env `PRIORITY_FORMPREP_INSTANCES`.

Same allowlist as `priority-formprep`. Passwords stay in CredMan (`credentialTarget`).

## Loop

1. Confirm instance id (ask if more than one and user did not name it).
2. Prepare:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File src\Prepare-NamedProcedure.ps1 -Name <ENAME> -Environment DEV -ForceUnprepared
```

3. Report `ok`, `reason`, upd before→after, `.prp` before→after, every `errors[]` line.
4. `no_cred` → stop; human sets CredMan.
5. `ok=false` → return errors. Do not SQL-flip. Do not blind-loop without a dictionary change.

## Success / errors

| `ok` | `reason` | Meaning |
|------|----------|---------|
| true | prepared | UPD=N and `.prp` mtime advanced |
| false | still_unprepared | Still UPD=Y |
| false | prp_unchanged | UPD=N but `.prp` did not move |
| false | name_missing | ENAME not in T$EXEC/EXECPREPLOCK for TYPE=P (or `-ExecType R`) |
| false | walk_incomplete | WCF walk did not reach `end` |
| false | no_cred | CredMan missing |

`LASTPREPDATE` may stay `0` for TYPE=P on some estates — do not require it to advance when `.prp` did.

## WCF shape

`EXEC` (Entity Titles) → search ENAME → `activateStart(REPPREPDIRECT2)`.  
Bare `procStart(REPPREPDIRECT2)` without the EXEC row often cannot fill the FILE `PAR` link.

## Related

- T-SQL procedure bootstrap (`sqlcmd -I`, `IDENTITY_INSERT PROGRAMS`): **priority-dictionary-sql** / `DICTIONARY_SQL.md`
- Forms: **priority-formprep** (`FORMPREPDRCT2`)
- API Licence: **priority-api-licence-wcf** / `API_LICENCE_WCF.md`
- Report form links: **priority-report-form-zooms** / `REPORT_FORM_ZOOMS.md`
- Shell AFTERPREP: **priority-version-revision-discipline** / **priority-shell-compile**
