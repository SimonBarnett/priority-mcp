# Form prep: missing ERRMSG / WRNMSG dictionary rows (FR #1070)

## Symptom

Form preparation (FORMPREP / FORMPREPDRCT2 / Named Form Prep) reports in
**FORMPREPERRS** or the Errors Report:

> There is no message number **N** for **FORM** form (appears in **TRIGGER** trigger).

Trigger compile treats missing ERRMSG/WRNMSG text as a **major** error; prep
does not succeed until the message exists for that form and number.

## Not these tables

| Table | Role |
|-------|------|
| **EXTMSG** | Procedure/document print formats and related text — **not** form ERRMSG/WRNMSG bodies |
| **PROCMSG** | Procedure step messages — **not** form triggers |
| **ERRMSGS** | Runtime stack during interface/load — **not** dictionary prep |

A raw `INSERT INTO TRIGMSG` that returns one row does **not** clear the error
when prep is validating a **column** trigger or **FORMMSG** rows — see below.

## Where dictionary text lives (system database)

All tables below are in the **system** database (same as `FORMTRIGTEXT`,
`T$EXEC`, `EXECPREPLOCK`). Not the company database.

Use the form’s internal id:

```sql
SELECT EXEC FROM EXEC WHERE ENAME = 'MYFORM' AND TYPE = 'F';
-- legacy alias: T$EXEC
```

| Trigger source | Program text table | Message table | Continuation lines |
|----------------|-------------------|---------------|-------------------|
| Row / form | `FORMTRIGTEXT` | **TRIGMSG** | **TRIGMSGTEXT** |
| Column | `FORMCLTRIGTEXT` | **TRIGCLMSG** | **TRIGCLMSGTEXT** |
| Form Generator → Error & Warning Messages (FORMMSG sub-level) | — | **FORMMSG** | FORMMSG sub-level continuation |

Priority exposes three UI paths (FORMMSG, TRIGMSG, TRIGCLMSG sub-forms); prep
resolves the **trigger that contains the ERRMSG line** and expects a row in the
matching **message** table for that form `EXEC` and message **NUM**.

### Evidence (FR #1070, 2026-12-08)

On-prem demo: `ERRMSG 1` on a new form still failed after `TRIGMSG` insert.
Standard **ACT** uses `ERRMSG 1` with **zero** rows in `TRIGMSG`, `TRIGMSGTEXT`,
or `EXTMSG` for `NUM = 1` — prep is not satisfied by `TRIGMSG` alone when the
command sits in a column trigger or when the row belongs in **FORMMSG**.

## Fix workflow

1. Open the trigger named in the prep error (`FORMTRIGTEXT` vs `FORMCLTRIGTEXT`
   by trigger kind: CHECK-FIELD / POST-FIELD → column).
2. Note the **NUM** in `ERRMSG N` / `WRNMSG N`.
3. Add message **N** on the matching path:
   - **Form Generator** → retrieve form → Error & Warning Messages (FORMMSG), or
   - Row & Form Triggers - Text → TRIGMSG sub-level, or
   - Form Column Triggers - Text → TRIGCLMSG sub-level.
4. Prefer **NUM > 500** for custom messages (Priority customization rules).
5. Re-run Named Form Prep; success remains `EXECPREPLOCK.UPD = 'N'` and
   `LASTPREPDATE` advanced — **never** `UPDATE EXECPREPLOCK SET UPD = 'N'`.

## Verify before re-prep

```sql
DECLARE @exec INT = (SELECT EXEC FROM EXEC WHERE ENAME = 'MYFORM' AND TYPE = 'F');

SELECT 'TRIGMSG' AS src, NUM, MESSAGE FROM TRIGMSG WHERE EXEC = @exec AND NUM = 1
UNION ALL
SELECT 'TRIGCLMSG', NUM, MESSAGE FROM TRIGCLMSG WHERE EXEC = @exec AND NUM = 1
UNION ALL
SELECT 'FORMMSG', NUM, MESSAGE FROM FORMMSG WHERE EXEC = @exec AND NUM = 1;
```

Adjust `NUM` and `ENAME` for the failing form.

## Trigger compile: EXISTS checks (FR #1072)

Use a **numbered** `ERRMSG` / `WRNMSG` with an optional `WHERE` — not a string
literal, and not `GOTO` as a stand-in for conditional failure.

### Pattern form prep accepts

Row/form or column trigger that must fail when a lookup row is missing (e.g.
named procedure not in `EXEC`):

```text
ERRMSG 1 WHERE NOT EXISTS
(SELECT 'X' FROM EXEC WHERE ENAME = :$.PROCNAME AND TYPE = 'P');
```

- **`ERRMSG` / `WRNMSG` take a message number only** (`ERRMSG 1`, not
  `ERRMSG 'Unknown procedure'`). A quoted literal yields a **parse error** at
  prepare time (message tail often shows `sy` when the lexer hits the string).
- **`ERRMSG n WHERE NOT EXISTS (SELECT …)`** is valid Priority trigger syntax
  (same shape as estate `WRNMSG` / `ERRMSG` guards in the SDK BPM example).
- Keep each `FORMTRIGTEXT` / `FORMCLTRIGTEXT` line within the usual **~68**
  character limit; continue the `SELECT` on the next line.

Pair the trigger with dictionary text for that **NUM** (see tables above). For
**message 1** on a new form, add the row via **Form Generator → Error &
Warning Messages (FORMMSG)** when the `ERRMSG` sits in a row/form trigger such
as POST-INSERT / POST-UPDATE; use **TRIGCLMSG** only when the command is in a
column trigger. Estate forms such as **ACT** ship `ERRMSG 1` with no
`TRIGMSG` row — prep still resolves message **1** from **FORMMSG** when present.

### Patterns that do not compile (on-prem evidence 2026-12-08)

| Attempt | Result |
|---------|--------|
| `ERRMSG '…' WHERE NOT EXISTS (SELECT …)` | Parse error (invalid `ERRMSG` operand) |
| `GOTO 90 WHERE NOT EXISTS (SELECT …)` then `LABEL 90;` `ERRMSG 1;` | Parse error on the `GOTO` line — **GOTO** `WHERE` does not accept `NOT EXISTS (SELECT …)` on this compiler; use **`ERRMSG n WHERE NOT EXISTS`** directly |
| `ERRMSG 1` with no **FORMMSG** / **TRIGMSG** / **TRIGCLMSG** row | `There is no message number 1 for … form` (dictionary gap, not a syntax error) |

Simple scalar guards on **GOTO** remain valid (`GOTO 90001 WHERE :WOIN = '';`).
For “fail when subquery returns no row”, prefer **`ERRMSG n WHERE NOT EXISTS`**.

## Related skills

- **priority-formprep** — FORMPREPERRS scrape and SQL gate
- **priority-form-engineering** — generator / trigger edits
- **priority-dictionary-sql** — `EXEC` / `T$EXEC` bootstrap only when appropriate
- Official SDK: [Errors and Warnings](https://prioritysoftware.github.io/sdk/Errors-and-Warnings), [Trigger Errors](https://prioritysoftware.github.io/sdk/Trigger-Errors)