# Form prep: FORMPREPDRCT2 vs web-open readiness (FR #1159)

## Symptom

`priority-wcf.mjs prepare form` (or Named Form Prep) finishes with `walkOk: true`,
`formprepErrs: 0`, and OData/SQL shows `EXECPREPLOCK.UPD = N` with `LASTPREPDATE`
advanced — yet **formStart** / the web UI still returns:

> The form is unprepared. To prepare it, run the Form Preparation program.

## Cause

Default named form prep walks **FORMPREPDRCT2** (Reprepare Form). That procedure
runs `EXECUTE RMFORMPREP '-T', :$.FNM` — a **direct** rewrite of the compiled `.p`
file. It updates dictionary lock rows but is **not** the full Form Preparation
compile (`RMFORMPREP` **without** the `-T` switch) that the web client requires.

Evidence (apidev `demo`, December 2026): sibling custom forms failed in the web
client while `EXECPREPLOCK` looked prepared; compiled `.p` header byte at offset 39
was `0` on rejected forms and non-zero on forms the web opened. Hand-editing that
byte did not clear the error after an app-service restart.

**Do not** treat `UPDATE EXECPREPLOCK SET UPD = 'N'` or flipping `T$EXEC.UPD` as a prepare.

## Client behaviour (priority-wcf / CAST IRON)

After FR #1159:

| Field | Meaning for default `prepare form` (FORMPREPDRCT2) |
|--------|-----------------------------------------------------|
| `walkOk` | WCF walk ended with no blocker errors |
| `gate.dictPreparedClaim` | OData/SQL gate saw `UPD=N` and `LASTPREPDATE` advanced |
| `preparedClaim` | **false** for FORMPREPDRCT2 until full web FORMPREP exists |
| `ok` | `walkOk && preparedClaim` — so **false** when only direct reprep ran |
| `reason` | `form_direct_reprep_not_web_prepared` when dict gate passed but web claim withheld |

`--no-gate` still sets `reason: prepare_gate_skipped` and never sets `preparedClaim`.

## What actually prepares for the web

1. Interactive **Form Preparation** (Unprepared Forms / selected forms) on an
   unlocked desktop, or
2. A future **WCF walker** that drives the full Form Preparation program
   (not FORMPREPDRCT2 alone — see FR #1158).

Until (2) ships, use (1) after dictionary-only reprep, or accept that automation
can prove dictionary compile state but not web form action.

## Related

- Digest FR #1157 (parent)
- FR #1158 (walker must send CHOOSE value for Form Preparation Selected Forms)
- `docs/wcf-cli-verb-contract.md` — prepare family fields
- Skills: `priority-formprep`, `priority-wcf-onprem`