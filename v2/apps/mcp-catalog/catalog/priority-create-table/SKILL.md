---
name: priority-create-table
description: >
  Create Priority custom tables the Tabula-safe way: physical CREATE + unique
  index IGNORE_DUP_KEY=ON, COLUMNS.SIZE never 0 (CHAR SIZE=WIDTH; REAL/INT=8),
  WINDBI table/column titles <= 20 chars, add columns with FOR TABLE INSERT,
  then CATALOG/INDEXES/T$EXEC bootstrap. Use when Form Generator says "Table X
  is missing column Y", Ignore Duplicate Values names a new table, SQL table
  bootstrap, FOR TABLE INSERT, or /priority-create-table.
---

# Priority create table (Tabula-safe)

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Grab from catalog MCP `https://mcp-priority.ntsa.uk/mcp` (`get_skill` with `name=priority-create-table`).

## Hard rules

1. **CAST IRON.** Every unique index, including one added later on an existing table, uses `WITH (IGNORE_DUP_KEY = ON)`. Bare `PRIMARY KEY` or `CREATE UNIQUE INDEX` leaves `ignore_dup_key = 0` and Tabula will not open. The dialog names the table. Dedupe, drop, recreate with the option, confirm `ignore_dup_key = 1`. See `IGNORE_DUP_KEY.md`.
2. **`COLUMNS.SIZE` must never be 0.**
   - CHAR / DATE / TIME / DAY -> `SIZE = WIDTH`
   - REAL -> `SIZE = 8`
   - INT -> `SIZE = 8`
3. Form Generator **"Table T is missing column C"** with a visible `COLUMNS`
   row almost always means CHAR `SIZE=0` (or client cache - log out/in after heal).
4. Tabula **"Ignore Duplicate Values"** naming table T -> that table's unique
   index has `ignore_dup_key=0`. Rebuild with ON.
5. Dictionary inserts stay IDENTITY-safe (`priority-dictionary-sql`).
6. After physical+dict: Form Generator FCLMN paint, then Named Form Prep
   (`UPD=N` + `LASTPREPDATE` advanced).
7. **WINDBI / DBI titles <= 20 characters** for the table title and every
   column title (quoted labels).
8. **Add a column** on an existing table in WINDBI with
   `FOR TABLE <T> INSERT` + column line(s). Do **not** use `CHANGE TABLE ... ADD`.
9. **Special system tables cannot be revised.** `FOR TABLE USERS INSERT`
   fails: `CE_H??s is a special system table. It cannot be revised.`
   Put the custom column on the customer extension table, not on `USERS`.

## Minimal physical + SIZE

```sql
CREATE TABLE dbo.ZCLA_EXAMPLE (
  EDITID bigint NOT NULL,
  GUID nvarchar(64) NOT NULL
);
CREATE UNIQUE CLUSTERED INDEX [ZCLA_EXAMPLE#1#EDITID#GUID]
  ON dbo.ZCLA_EXAMPLE (EDITID, GUID)
  WITH (IGNORE_DUP_KEY = ON);

INSERT INTO COLUMNS ([T$TABLE], POS, CNAME, TYPE, WIDTH, SIZE, TITLE)
VALUES (@tab, 1, N'EDITID', N'INT', 13, 8, N'Edit (ID)');
INSERT INTO COLUMNS ([T$TABLE], POS, CNAME, TYPE, WIDTH, SIZE, TITLE)
VALUES (@tab, 2, N'GUID', N'CHAR', 64, 64, N'GUID');
```

## WINDBI add column (existing table)

```
FOR TABLE ORDERITEMS INSERT
ZPVL_PREFORIGINUK(CHAR,1,'Pref Origin UK?');
```

Title <= 20 chars. Then Form Generator paint + Form Prep.

## Related

`priority-dictionary-sql`, `priority-formprep-shadow-tables`, `priority-formprep`,
`priority-version-revision-discipline`.

Sources: `docs/skill-sources/programming/CREATE_TABLE.md`, `IGNORE_DUP_KEY.md`,
`DICTIONARY_SQL.md`.
