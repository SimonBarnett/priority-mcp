# Form prep: column CHOOSE-FIELD query shape (FR #1080)

## Symptom

Form preparation fails with a **parse error** on a line that looks like a
three-column `UNION` in a choose list, for example:

```text
ZMED_RPTPARAMS/INSERT, line 7: parse error at or near symbol ,
```

`tmp\prep.err` (on-prem) shows a cursor named `FILL_CHOOSE_*`, not an INSERT trigger:

```sql
DECLARE FILL_CHOOSE_F118651_PARAMTYPE CURSOR FOR
SELECT 'CHAR', 'Char', '1' FROM DUMMY
UNION
SELECT 'INT', 'Int', '2' FROM DUMMY
```

The failure is on the **third** literal in the first `SELECT` (the sort value from
Form Generator / design notes). Priority training docs allow three columns for
some builds; **this on-prem compiler accepts two columns only**.

## Where the code lives

| Kind | System DB table | Notes |
|------|-----------------|-------|
| Row / form triggers | `FORMTRIGTEXT` | PRE/POST-INSERT, etc. |
| Column triggers | **FORMCLTRIGTEXT** | CHOOSE-FIELD is **TRIG = -1** on the column |

For a column choose list, read and edit **`FORMCLTRIGTEXT`** (`FORM`, `NAME`,
`TRIG`, `TEXT`, `TEXTLINE`, …). A form can have **no** `FORMTRIGTEXT` rows and
still fail on a **column** CHOOSE-FIELD body.

```sql
SELECT c.NAME, c.TRIG, t.TEXTLINE, LEFT(t.TEXT, 68) AS snippet
FROM FORMCLTRIGTEXT t
JOIN FORMCLMNS c ON c.FORM = t.FORM AND c.NAME = t.NAME
WHERE t.FORM = @exec AND c.NAME = 'PARAMTYPE'
ORDER BY t.TEXTLINE;
```

(`@exec` = `EXEC` for the form ENAME, `TYPE = 'F'`.)

## Fix

1. Open **Form Column Triggers - Text** (or SQL on `FORMCLTRIGTEXT`) for the
   failing column.
2. Change the CHOOSE query to **two** expressions per `SELECT` (stored value +
   display text). Drop the third sort literal.
3. Re-run Named Form Prep; success remains `EXECPREPLOCK.UPD = 'N'` and
   `LASTPREPDATE` advanced.

Example (two columns):

```sql
SELECT 'CHAR', 'Char' FROM DUMMY
UNION
SELECT 'INT', 'Int' FROM DUMMY
```

## Misleading `/INSERT` in FORMPREPERRS

Prep errors may label the step as **`FORM/INSERT`** even when `prep.err` names a
`FILL_CHOOSE_*` cursor. Treat that as **CHOOSE-FIELD compile**, not POST/PRE-INSERT.

SaaS WCF / Named Form Prep clients relabel `/INSERT` → `/CHOOSE-FIELD` in scraped
`errors[]` when walk or `prep.err` text includes `FILL_CHOOSE_*` (FR #1080).

## Related skills

- **priority-form-engineering** — generator / column triggers
- **priority-form-prep-after-sql-change** — re-prep after `FORMCLTRIGTEXT` edits
- **priority-read-procedure-code** — reading trigger text from system DB
- **priority-wcf-onprem** — on-prem prepare walk notes