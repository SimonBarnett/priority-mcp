# WINHTML output paths + DOWNLOAD / MAILMSG (SaaS and on-prem)

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Harvested 2026-11-18 from empty-DOWNLOAD diagnosis after cloud move (customer identifiers stripped). Pairs with intake harvest tip on Prefer `../../system/mail/<file>`.

## Problem

Custom procedures that `EXECUTE WINHTML … '-pdf', :OUT` (or `-m` / `-o`) then a **DOWNLOAD** or **MAILMSG … DATA** step can finish with **empty user-visible output** after a move to Priority SaaS / cloud. The SQLI often still builds `:OUT = '../../' + NAME + '.pdf'` (Priority **root**). That path is valid in SDK examples for a file that stays on the server, but DOWNLOAD / MAILMSG need a file the mail/attach pipeline can surface.

## Path conventions

Paths in WINHTML’s last file argument are **Priority-root relative** (SDK examples use `../../orders.pdf`, `../../SOMEFILENAME.pdf`).

| Intent | Path pattern | Notes |
|--------|--------------|-------|
| Server-side scratch / root file | `../../<name>.pdf` | SDK document-execution default; may not reach the user via DOWNLOAD on SaaS |
| Attachable / mail / DOWNLOAD | `../../system/mail/<name>.pdf` | Prefer when a DOWNLOAD or MAILMSG step must surface the file |
| Load / interface dirs | `../../system/load/…`, `../../tmpDir` | Other SDK patterns; not a substitute for mail when the user must receive the file |

**Rule:** when diagnosing empty DOWNLOAD after WINHTML, **read the real last path argument** in the SQLI / PROGRAMSTEXT. If it is bare `../../` + name and a DOWNLOAD or MAILMSG follows, change the write target to `../../system/mail/<name>` (same basename/extension the DOWNLOAD step expects).

`../../system/mail` holds form attachments, Priority mail, and their attachments (Medatech ops docs: Empty Mailboxes / Clear “mail” Directory). Do not hand-delete that tree in production maintenance procedures.

## SaaS vs on-prem

- **On-prem:** root-relative `../../file.pdf` often remains reachable for local operators or mapped shares; DOWNLOAD may still work depending on client path mapping.
- **SaaS / cloud:** client DOWNLOAD and mail attach paths are narrower. Prefer **`../../system/mail/<file>`** whenever the next step is DOWNLOAD or MAILMSG. Re-test DOWNLOAD after any host move.

Do not invent absolute Windows drive letters (`C:\…`) in SaaS SQLI for WINHTML output.

## Format flags (WINHTML vs Excel)

WINHTML renders **HTML document** procedures (Procedure Generator HTML Document). Common last-arg flags:

| Flag | Output | Typical extension in path |
|------|--------|---------------------------|
| `-pdf` | PDF | `.pdf` |
| `-pdfsign` | Digitally signed PDF (with `-pdf`) | `.pdf` |
| `-m` | MHTML | `.mht` |
| `-o` | HTML | `.htm` / `.html` |

Example (SDK shape; prefer mail dir when DOWNLOAD follows):

```text
:OUT = '../../system/mail/' + :CERTNO + '.pdf';
EXECUTE WINHTML '-d', 'WWWSHOWORDER', 'ORDERS', :TMPORDERS, '-pdf', :OUT;
MAILMSG 5 TO USER :USER DATA :OUT;
```

**Excel** report export is a different program path: `WINACTIVF … '-X', '<path-without-suffix>', <TEMPLATE>` (SDK). Do not expect WINHTML `-pdf` / `-m` / `-o` to produce `.xls` / `.xlsx`. If the procedure must hand the user an Excel file via DOWNLOAD, write with the Excel exporter and still place the file where DOWNLOAD / MAILMSG can see it (mail dir when that is the delivery step).

## Standard report HTML (TYPE=R)

`WINHTML` / `WINHTMLH` render HTML *procedures* (document steps such as `-d` plus a document name). They do not render a standard report.

| Attempt | Result |
|---------|--------|
| `EXECUTE WINHTMLH '<report>'` | 213-byte page "Press F5 to refresh the page." Synchronous execute does not return. `EXECUTE BACKGROUND` returns and the stub is not replaced. |
| `WINACTIVF '-H'` | Procedure error: Illegal Option : H |
| `WINACTIVF '-o'` | Accepted, no file |
| `WINACTIVF '-x'` | Tab text export |
| Web `ProcNewReport` display modes when `englishHTML` is 0 | Fixed-width text under netfiles, not HTML |
| Web mode `H` while a variable the report SQL reads is null | Empty error. Debug trace shows the variable as `\0` |

The file the report engine writes is UTF-16 HTML (`FF FE`, `<!DOCTYPE HTML PUBLIC "-//W3C//DTD HTML 4.01`). Produce it like this:

1. In the calling procedure, assign every variable the report query reads. A shell (`WINACTIVF`, `WINHTMLH`) does not share those variables.
2. Add a `PROGRAMS` step whose `EXECRUN` is the report `T$EXEC`.
3. On that step, `PROGPARAM` for the report's ASCII output parameter (often `O1`) has `EXPR` `OUTPUT` with no quotes. Repeat the report's other inputs with an empty `EXPR` so they take the procedure variables of the same name.
4. Run the procedure until that report step. The engine writes `e*o1` under the Priority tmp directory. Copy it to `../../system/mail/<name>.html` when a later DOWNLOAD or mail step must see it.

An `INSERT` into a non-IDENTITY table raises SQL 8106 (`SET IDENTITY_INSERT`). The Web SDK stops on that message, so a report step later in the same procedure never runs.

## Related

- SDK document execution: `docs/skill-sources/medatech-network/sop/SDK for Priority.md` (WINHTML `-pdf` / `-m` / `-o`, MAILMSG `DATA`)
- Procedure step archaeology: `PROC_TEXT_VIA_EPROG_SUBFORM.md`
- Procedure style: `priority-procedure-style`
- SaaS WCF client: `priority-saas-wcf`
