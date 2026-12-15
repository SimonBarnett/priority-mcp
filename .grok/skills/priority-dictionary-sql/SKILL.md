---
name: priority-dictionary-sql
description: >
  Insert Priority dictionary rows (CATALOG, COLUMNS, T$EXEC, INDEXES, INDCLMNS,
  EXECMODULE, EXECPREPLOCK) with IDENTITY keys via SCOPE_IDENTITY. Use for SQL
  form/table bootstrap, name_missing on Form Prep, or /priority-dictionary-sql.
---

# Priority dictionary SQL (IDENTITY-safe)

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Grab from catalog MCP `https://mcp-priority.ntsa.uk/mcp` (`get_skill` with `name=priority-dictionary-sql`).

## Hard rules

1. Do not insert into identity columns: `CATALOG.T$TABLE`, `COLUMNS.T$COLUMN`, `T$EXEC.T$EXEC`, `INDEXES.T$KEY`.
2. Use `SCOPE_IDENTITY()` on the same batch/connection.
3. `COLUMNS` uses **`CNAME`**; `INDEXES` uses **`T$KEY`** (+ `INDCLMNS`).
4. `CATALOG` (CE DEV) columns: `TNAME`, `T$TABLE`, `SIZE` only.
5. Seed `EXECPREPLOCK` before Named Form Prep or reason=`name_missing`.
6. Link `EXECMODULE` (CE custom forms often MODULE=1).
7. Avoid `Tee-Object` inside PowerShell functions that return ids.
8. **CAST IRON.** Physical unique indexes and primary keys, including an index added later, use **`WITH (IGNORE_DUP_KEY = ON)`**. `ignore_dup_key = 0` makes Tabula refuse to open and name the table (or the company, when the bad index is company-wide). Same for `pritempdb` `T$$` shadows. Dedupe before CREATE. See `IGNORE_DUP_KEY.md`.
9. Child join columns need **FORMCLMNSA** expressions (`= :$$.COL`), a **FORMLINKS** row (`FATFORM` parent, `SONFORM` child, `POS`), and **FORMJOINS** with `TCOL=0` and `WEIGHT=100`. A column id in `TCOL`, or joins without `FORMLINKS`, is deleted by Form Prep. See `FORM_SUBFORM_LINKS.md`.
10. **`COLUMNS.SIZE` must never be 0.** CHAR/DATE -> `SIZE=WIDTH`; REAL/INT -> `SIZE=8`. `SIZE=0` on CHAR -> Form Generator *Table T is missing column C*. Full create playbook: **`priority-create-table`**. **`CATALOG.SIZE` is the table width** (compiled form size). It is not `COLUMNS.SIZE`.
11. **`sqlcmd -I` for generated INSERT scripts.** If the batch builds dictionary `INSERT` text with `FOR XML` `.value()`, run **`sqlcmd -I`** (`QUOTED_IDENTIFIER ON`) or `SET QUOTED_IDENTIFIER ON` first. Without it, **Msg 1934** rolls the batch back.
12. **Explicit `PROGRAMS.PROG` needs `IDENTITY_INSERT`.** Procedure bootstrap/clones that insert explicit `PROG` values require `SET IDENTITY_INSERT dbo.PROGRAMS ON` … `OFF` in that session (**Msg 544** otherwise). Only one identity table at a time; turn OFF before `SCOPE_IDENTITY()` inserts on `CATALOG` / `COLUMNS` / `T$EXEC` / `INDEXES`.
13. **Procedure SQL cannot spell `T$COLUMN`.** `$` starts a variable, so a SELECT of `COLUMNS.T$COLUMN` or `FORMCLMNS.T$JOIN` fails prepare. Use `COLUMNS.COLUMN`, `FORMCLMNS.COLUMN`, `FORMCLMNS.JOIN`, `FORMCLMNS.DEC`. SSMS still shows the `T$` names. `FORMCLMNS` has no `TYPE` column.

## Related

`priority-create-table`, `priority-formprep`, `priority-formprep-shadow-tables`, `priority-version-revision-discipline`.

Sources: `docs/skill-sources/programming/DICTIONARY_SQL.md`, `CREATE_TABLE.md`, `IGNORE_DUP_KEY.md`, `FORMCLMNSA_JOINS.md`.
