---
name: priority-screen-ascii
description: >
  Print Priority SQLI to the screen with ASCII. ASCII ADDTO writes
  mail/ENAME-TYPE.txt on the server. That file is not a /primail URL.
  Use when a form dump finished and the browser cannot find the file,
  or /priority-screen-ascii.
---

# Screen ASCII and the mail export

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Authority: `docs/skill-sources/programming/SCREEN_ASCII_AND_MAIL.md`.

## When

Someone ran a form or trigger dump, the procedure finished, and the file is not at a `/primail/` or `html/priority/primail/` URL.

## Rules

1. To show rows in the SQLI window, end with `ASCII`. Do not use `ASCII ADDTO` when the operator cannot open server files.
2. `ASCII ADDTO` of `STRCAT('../../mail/', ENAME, '-', TYPE, '.txt')` writes `mail/<ENAME>-<TYPE>.txt` on the server. Example for a form: `mail/LOGPART-F.txt`.
3. Unauthenticated GET of `/primail/<file>`, `/html/priority/primail/<file>`, or `/html/priority/primail/<tabulaini>/<file>` is the web UI HTML shell (about 16 KB), not the export. A real web upload is a dated hash under `html/priority/primail/<tabulaini>/yy/mm/…` and opens only in a logged-in browser.
4. Read the export by SFTP: host `files.p.priority-connect.online`, user the tenant code, directory `mail/`. Password stays in the local connection file.

## Related

- **priority-format-addto-debug** — `FORMAT ADDTO` probes inside a trigger
- **priority-winhtml-download** — `../../system/mail/` for WINHTML and DOWNLOAD
