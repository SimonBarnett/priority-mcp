---
name: priority-winhtml-download
description: >
  WINHTML last-arg path conventions on Priority SaaS vs on-prem: prefer
  ../../system/mail/<name> when a DOWNLOAD or MAILMSG step follows; PDF vs
  MHTML/HTML flags; Excel is WINACTIVF not WINHTML. Use when empty DOWNLOAD
  after WINHTML, cloud-move document procedures, or /priority-winhtml-download.
---

# WINHTML output paths + DOWNLOAD

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Grab from catalog MCP `https://mcp-priority.ntsa.uk/mcp` (`get_skill` with `name=priority-winhtml-download`).

Authority: `docs/skill-sources/programming/WINHTML_DOWNLOAD_PATHS.md`.

## When

Authoring or diagnosing procedures that `EXECUTE WINHTML` then DOWNLOAD or MAILMSG, especially after a SaaS / cloud move when the user sees empty output.

## Hard rules

1. **Read the real last path arg.** Empty DOWNLOAD after WINHTML usually means the write path is bare `../../<file>` (Priority root) while delivery expects an attachable location.
2. **Prefer `../../system/mail/<name>`** when a DOWNLOAD or MAILMSG `DATA` step must surface the file to the user. Keep the same basename/extension the DOWNLOAD step names.
3. **Paths are Priority-root relative** (`../../…`). Do not invent absolute drive letters in SaaS SQLI for WINHTML output.
4. **WINHTML format flags:** `-pdf` (PDF), `-pdfsign` with `-pdf` (signed PDF), `-m` (MHTML `.mht`), `-o` (HTML). Match the extension in the path to the flag.
5. **Excel is not WINHTML.** Report Excel export uses `WINACTIVF … '-X', …`. Use that path when the deliverable is `.xls` / `.xlsx`, then still place the file where DOWNLOAD / MAILMSG can see it.
6. **SaaS is stricter than on-prem.** Root-relative files that worked on a LAN share often fail user DOWNLOAD after cloud move; re-test delivery after host changes.
7. **A standard report (TYPE=R) is not a WINHTML document.** `EXECUTE WINHTMLH` on the report name writes a short "Press F5 to refresh the page." file and a synchronous `EXECUTE` does not return. `WINACTIVF '-H'` is an illegal option. `WINACTIVF '-x'` writes tab text. `WINACTIVF '-o'` can return without a file. Web display files for a report with `englishHTML` 0 are fixed-width text.
8. **Report HTML** is a procedure step, not a shell-out. Set every variable the report SQL reads in the calling procedure (a null variable is `\0` and mode H errors). Add a `PROGRAMS` step whose `EXECRUN` is the report `T$EXEC`. On that step the ASCII output parameter (often `O1`) has `EXPR` `OUTPUT` with no quotes; the report's other inputs are repeated with an empty `EXPR` so they take the procedure variables of the same name. The web report step then writes UTF-16 HTML (`<!DOCTYPE HTML PUBLIC "-//W3C//DTD HTML 4.01`) under the Priority tmp directory as `e*o1`. `WINACTIVF` and `WINHTMLH` do not see the caller's variables.
9. **Identity insert 8106 stops the web walk.** An `INSERT` into a table that is not IDENTITY makes Priority emit `SET IDENTITY_INSERT`. The Web SDK surfaces that as a message and does not continue to a later report step. Comment those inserts out, or give the table an IDENTITY key, before expecting the HTML file.

## Related

- Authority doc: `docs/skill-sources/programming/WINHTML_DOWNLOAD_PATHS.md`
- Procedure step text: `PROC_TEXT_VIA_EPROG_SUBFORM.md` / `priority-saas-wcf` `proc text`
- Procedure style: **priority-procedure-style**
- SaaS client: **priority-saas-wcf**
