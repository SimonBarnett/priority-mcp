# Form prep: dictionary TYPE A key must be one column (FR #1083)

## Symptom

Form preparation reaches trigger compile (or reports zero FORMPREPERRS rows) but
the walk still fails. On-prem `tmp\prep.err` shows duplicate-key logic with
**two arguments to `MAX`**:

```text
SELECT MAX( ID, KLINE)
INTO  :ZMED_RPTPARAMS.ID, :ZMED_RPTPARAMS.KLINE
```

FORMPREPERRS / the walk may report:

```text
ZMED_RPTPARAMS/INSERT, line 7: parse error at or near symbol ,
```

The physical table can still require **ID + KLINE** uniqueness at the SQL
layer. The failure is the **dictionary form A key** the preparer reads, not the
absence of a composite unique index on the table.

## Cause

Priority Form Preparation builds duplicate checks from dictionary **`INDEXES`**
where **`TYPE = 'A'`** and **`PRIO = 1`** (the form autounique / A key), plus
child rows in **`INDCLMNS`**.

On this build, when **more than one** column is registered on that A key, prep
emits `SELECT MAX(col1, col2) INTO …`, which **does not parse**. A single-column
A key emits a legal `MAX` of one column (or equivalent) for the duplicate probe.

## Rule (on-prem prepare)

| Layer | What to register |
|-------|------------------|
| **Form prep (TYPE A, PRIO 1)** | **One column only** in `INDCLMNS` — typically the surrogate `ID` (or the one column the form exposes as its key with `FORMCLMNS.IDCOLUMN = 0` and `ORD = 0`). |
| **Composite uniqueness (e.g. ID + KLINE)** | Physical unique index (`IGNORE_DUP_KEY=ON` where Tabula expects it) and dictionary **TYPE U** (or site-approved unique key), **not** extra columns on TYPE A PRIO 1. |

Do not add a second `INDCLMNS` row on TYPE A PRIO 1 to mirror a two-column SQL
unique key until prep on your build emits a legal multi-column duplicate check.

## Diagnose

```sql
-- Replace @table with CATALOG.T$TABLE for the base table
SELECT i.T$KEY, i.TYPE, i.PRIO, c.T$COLUMN, c.PRIO AS col_prio
FROM INDEXES i
JOIN INDCLMNS c ON c.T$KEY = i.T$KEY
WHERE i.T$TABLE = @table AND i.TYPE = 'A' AND i.PRIO = 1
ORDER BY c.PRIO;
```

More than one row here on an unprepared custom form is a suspect for the
`MAX( … , … )` parse error.

## Fix

1. Leave the **physical** composite unique index as the operator requires
   (ID + KLINE).
2. On **TYPE A PRIO 1**, keep **one** `INDCLMNS` row (the form key column).
   Remove any extra A-key column rows that were added only to match the
   composite SQL key.
3. Ensure the form key column has **`FORMCLMNS.IDCOLUMN = 0`** and **`ORD = 0`**
   (see **priority-wcf-onprem** prepare walk).
4. Re-run Named Form Prep; success remains `EXECPREPLOCK.UPD = 'N'` and
   `LASTPREPDATE` advanced.

## Related skills

- **priority-wcf-onprem** — on-prem prepare walk (A key, IDCOLUMN, prep.err)
- **priority-dictionary-sql** — `INDEXES` / `INDCLMNS` inserts
- **priority-create-table** / **IGNORE_DUP_KEY.md** — physical unique indexes
- **INDEXES_TYPE_A_IDENTITY.md** — TYPE A vs U for identity surrogates
- **FORM_PREP_CHOOSE_FIELD.md** — another `line 7` comma parse on the same form