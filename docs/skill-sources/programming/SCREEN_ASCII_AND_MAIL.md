# Screen SQL (`ASCII`) and the server mail folder

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Confirmed 2026-12-10 on Priority cloud. Customer names stripped. Pairs with `FORMAT_ADDTO_DUMMY_DEBUG.md` (trigger probes) and `WINHTML_DOWNLOAD_PATHS.md` (WINHTML / DOWNLOAD).

## Screen, not a file

When the operator cannot open a server file, end the query with `ASCII`. That prints the result in the SQLI window.

```text
SELECT EXEC, ENAME, TYPE, TITLE
FROM EXEC
WHERE ENAME = :ENAME AND TYPE = 'F'
ASCII;
```

`ASCII ADDTO :OUTFILE` writes a file. It does not show the rows on screen. Use it only when someone can read that file (SFTP or a mapped mail directory).

## Procedure dump path is the mail folder

A dump that sets

```text
:OUTFILE = STRCAT('../../mail/', :ENAME, '-', :TYPE, '.txt');
```

and then `ASCII ADDTO :OUTFILE` writes `mail/<ENAME>-<TYPE>.txt` on the Priority server (for a form, `mail/LOGPART-F.txt`). The path is relative to `bin.95`, same as other `../../` writes.

That file is not a web URL.

| URL shape | What an unauthenticated GET returns |
|-----------|--------------------------------------|
| `https://<host>/primail/<ENAME>-<TYPE>.txt` | Not the export |
| `https://<host>/html/priority/primail/<ENAME>-<TYPE>.txt` | Not the export |
| `https://<host>/html/priority/primail/<tabulaini>/<ENAME>-<TYPE>.txt` | Not the export |

On cloud, those GETs without a logged-in browser returned the same HTML shell as the web UI (about 16 KB, the company Live page), including when the path was a real uploaded image. A 200 is the login shell, not the file.

## Attachments that do open in the web UI

Uploads made in the web UI use a dated hash under the tenant ini, for example:

`https://<host>/html/priority/primail/<tabulaini>/yy/mm/…/<hash>.<ext>`

They open inside a logged-in browser. They are not the `ASCII ADDTO` export, and they are not `mail/<ENAME>-<TYPE>.txt`.

## How to read the export

Priority cloud file transfer is SFTP to `files.p.priority-connect.online`, username the tenant code, directory `mail/`. The password is the tenant file password from the local connection file. Do not put it in a URL, a shortcut, a skill, or a commit.

`../../system/mail/` (WINHTML / DOWNLOAD) and `../../mail/` (this SQL dump) are both server mail trees. Read the path the statement actually writes. Do not rewrite one into the other from a browser guess.
