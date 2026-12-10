# Subform links that survive Form Prep

Proven 2026-12-09 on an on-prem company `demo` after the four forms in `FORM_PREP_FORM_A_KEY.md` were already `UPD=N`. Generic dictionary shape. Do not copy the `T$EXEC` numbers onto another company.

## Parent

The parent is the header form. Children are subforms of that header. A grandchild is a subform of the middle form, not of the header.

Proven tree:

| Parent (`FORMLINKS.FATFORM` / `FORMJOINS.OFORM`) | Child (`SONFORM` / `TFORM`) | Join column |
| --- | --- | --- |
| ZMED_RPTOUTPUT (118650) | ZMED_RPTPARAMS (118651) | ID |
| ZMED_RPTOUTPUT (118650) | ZMED_RPTLOG (118652) | ID |
| ZMED_RPTLOG (118652) | ZMED_RPTLOGPAR (118653) | ID |

`ZMED_RPTOUTPUT` is the parent form.

## Tables

`FORMLINKS` columns: `FATFORM`, `SONFORM`, `POS`. This row is the subform. Stock example: `FATFORM=1215`, `SONFORM=217`, `POS=2`.

`FORMJOINS` columns: `OFORM`, `ONAME`, `TFORM`, `TNAME`, `TCOL`, `WEIGHT`. `OFORM` is the parent. `TFORM` is the child. Stock row for the same child: `1215, ORDI, 217, ORDI, 0, 100`.

`FORMCLMNSA` columns: `FORM`, `NAME`, `DO`, `EXPR`, `TYPE`. A working expression row is `DO=0` and `EXPR` `= :$$.<PARENTCOL>`. `TYPE` may be null.

## What Form Prep deleted

1. `FORMJOINS.TCOL` set to the child `FORMCLMNS` column id (not 0). Prep deleted every `FORMJOINS` row for those parents. `FORMCLMNSA` rows stayed. Stock joins use `TCOL=0`.
2. `FORMJOINS` with `TCOL=0` and weight 100, but no `FORMLINKS` row. Prep deleted the joins again.
3. A second join on `LOGID` (`OFORM` 118652, `ONAME` `LOGID`, `TFORM` 118653). Prep of `ZMED_RPTLOG` removed that row. Hiding the parent `LOGID` column (`HIDE=H`, `EXPRESSION=Y`) did not keep it. The parent automatic key is one column (`ID`). A second `INDCLMNS` column on that A key is the `SELECT MAX(a, b)` failure in `FORM_PREP_FORM_A_KEY.md`. Do not treat a two-column subform join as proven.

## What survived

Insert, then prepare the parent, then each child, then read the rows back.

- `FORMLINKS`: `(118650,118651,1)`, `(118650,118652,2)`, `(118652,118653,1)`.
- `FORMJOINS` weight 100, `TCOL` 0: parent `ID` to child `ID` for the three pairs above.
- `FORMCLMNSA`: child `ID` `DO=0` `EXPR` `= :$$.ID`. The `LOGID` expression `= :$$.LOGID` can remain on the child column while the `FORMJOINS` row for `LOGID` is gone. Assert `FORMJOINS`, not only `FORMCLMNSA`.
- Child join columns `FORMCLMNS.HIDE=H` and `EXPRESSION=Y` for each child `ID`.

After that prepare, all four `EXECPREPLOCK` rows were `UPD=N` and `LASTPREPDATE` was `20480290` (the previous successful prepare had been `20479220`, `20479259`, `20479261`, `20479263`). Each walk was `formprepErrs: 0`. `--no-gate` still leaves `preparedClaim` false. The lock table is the proof. Never `UPDATE` `UPD`.

`EXECPREPLOCK` key column is `T$EXEC`. A query that says `EXEC` is a syntax or invalid-column error. Read `[T$EXEC], UPD, LASTPREPDATE`.

## Order

1. Read current `FORMLINKS` and `FORMJOINS` for those `T$EXEC` values. Do not insert a second copy.
2. Insert missing `FORMLINKS` rows.
3. Insert `FORMJOINS` with `TCOL=0` and `WEIGHT=100`.
4. Insert `FORMCLMNSA` `= :$$.<PARENTCOL>` only where missing.
5. Set the child join-key `FORMCLMNS` to `HIDE=H`, `EXPRESSION=Y`.
6. Prepare the parent, then the children (`prepare form --no-gate`).
7. Select `FORMLINKS` and `FORMJOINS` again. A missing row means prep rejected that join. Do not reinsert it in a loop.
8. Select `[T$EXEC], UPD, LASTPREPDATE`. Success is `UPD=N` and `LASTPREPDATE` advanced.
