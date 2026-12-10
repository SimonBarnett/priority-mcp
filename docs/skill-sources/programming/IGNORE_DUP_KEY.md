# Priority SQL unique indexes: IGNORE_DUP_KEY = ON

CAST IRON. Harvest 2026-09-28 from CE DEV Tabula login error (Day Works WP3). Confirmed 2026-12-10: a unique index added later to an existing custom table, without this option, blocks Tabula with the same dialog. The quoted name is the table.

## CAST IRON

Every unique index Priority opens, including one added after the table already exists, is created with `WITH (IGNORE_DUP_KEY = ON)`. `CREATE UNIQUE INDEX` without that clause stores `ignore_dup_key = 0`. Tabula then refuses to open:

```
You have defined tables with unique indexes but have not allowed the
"Ignore Duplicate Values" option. This is inconsistent with the
application's functionality. Please rebuild the indexes in SQL Server
and mark the "Ignore Duplicate values" box. The first table in which
the problem was encountered is "<name>".
```

When `<name>` is a table, rebuild that table's unique index. When `<name>` is a company, scan that company's unique indexes for `ignore_dup_key = 0`.

Dedupe key collisions first. `IGNORE_DUP_KEY` does not let you build the index over rows that already clash. Drop the index and recreate it with the option. Confirm `sys.indexes.ignore_dup_key = 1`. Close Tabula and open it again.

This is not the Form Preparation button labelled Ignore Duplicate Values. Do not click that. Fix the index.

## Tabula error

```
You have defined tables with unique indexes but have not allowed the
'Ignore Duplicate Values' option... The first table in which the problem
was encountered is 'system'.
```

The quoted name is whichever object Tabula hit first. A company name such as `system` means scan that company, `base`, and `pritempdb`. A table name means that table's unique index has `ignore_dup_key = 0`.

## Rule

Every **unique** SQL Server index / PK that Priority owns must be created with:

```sql
WITH (IGNORE_DUP_KEY = ON)
```

Stock Priority indexes (e.g. `PART#1#PART`) use this. SSMS / bare `PRIMARY KEY` / `CREATE UNIQUE INDEX` defaults to OFF and Tabula rejects the company at login.

## Confirm

```sql
SELECT
    OBJECT_SCHEMA_NAME(i.object_id) AS schema_name,
    OBJECT_NAME(i.object_id)        AS table_name,
    i.name                          AS index_name,
    i.ignore_dup_key,
    i.is_primary_key
FROM sys.indexes i
JOIN sys.tables t ON t.object_id = i.object_id
WHERE i.is_unique = 1
  AND i.ignore_dup_key = 0
  AND i.index_id > 0
  AND t.is_ms_shipped = 0
ORDER BY table_name, index_name;
```

## Rebuild pattern

1. Backup.
2. If creating the unique index fails with duplicate-key error, **dedupe first** (`IGNORE_DUP_KEY` does not allow building over existing duplicates).
3. Drop the unique index / PK constraint.
4. Recreate with `WITH (IGNORE_DUP_KEY = ON)`.
5. Fully log out of Priority and log back in.

Apply the same rule to `pritempdb` `T$$` shadow unique indexes.

## Two different "Ignore Duplicate" concepts

| Context | Action |
|---------|--------|
| Physical unique index option `IGNORE_DUP_KEY` | **Must be ON** for Priority tables |
| Headed Form Prep dialog "Ignore Duplicate Values" | **Never click** (agent blocked-run); fix data / indexes instead |

## Related

- Child Unique / Origin Table: prefer Automatic (TYPE A) surrogate + FORMJOINS; see FORMCLMNSA join expressions below / Day Works `docs/fixes/logrem-unique-origin-20260928.md`.
- Shadows: `FORMPREP_SHADOW_TABLES.md`
- Dictionary: `DICTIONARY_SQL.md`
