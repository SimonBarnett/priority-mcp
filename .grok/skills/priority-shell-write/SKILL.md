---
name: priority-shell-write
description: >
  Write one install-ready Priority upgrade shell (.sh) offline with
  priority-shell.exe. The agent supplies a JSON spec; the exe emits UTF-16 LE
  with BOM. Use when the user says write a shell, author NN.sh, priority-shell,
  or /priority-shell-write. Does not compile, install, or book UPGRADES.
---

# Priority shell write

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Grab this skill from catalog MCP `https://mcp-priority.ntsa.uk/mcp` (`get_skill` with `name=priority-shell-write`). The exe is offline. It does not call SQL or WCF.

This is not Prepare Upgrade and not Install Upgrade. After the file exists, install with **priority-shell-install**. Booking `UPGRADES` / `UPGNOTES` stays **priority-version-revision-discipline** and **priority-shell-compile**.

## Hard rules

1. One `.sh` per run. Pass `--spec` and `--out` every time.
2. Trust exit code and stdout JSON. Exit 0 plus one JSON object is success. Any other exit is failure.
3. On failure the exe deletes `--out` when it can. Do not install a leftover file.
4. Do not hand-write the `.sh` as UTF-8. The install binary is the exe output (UTF-16 LE, bytes `FF FE`).
5. Do not put a line that is exactly `EOF` inside a step body. The exe writes the closing `EOF` itself.
6. `upgradeId` is a safe token (`^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$`, no slash, backslash, colon, or `..`). It is returned in the JSON. The envelope text does not repeat it.
7. Step `kind` is only `dbi` or `bring`. The body is the inside of the block, not the `DBI` / `BRING` header.
8. Do not invent a company, a WCF URL, or an upgrade number. The operator supplies `upgradeId` and the step text.

## Spec

```json
{
  "upgradeId": "8363",
  "title": "short title",
  "note": "optional",
  "steps": [
    { "kind": "dbi", "body": "FOR TABLE EXAMPLE INSERT\nFLAG(CHAR,1,'Active');" },
    { "kind": "bring", "body": "24 3 10 PRE-DELETE70" }
  ]
}
```

`note` may be omitted. `title` and at least one step are required. Property names are case-insensitive.

## Envelope the exe writes

Decoded text, CRLF, then stored as UTF-16 LE with BOM:

```
echo Begin of Upgrade
echo Title
<title>
echo NOTE
<note>
DBI <<\EOF
<body>
EOF
echo End of Upgrade
```

`BRING` steps use `BRING << \EOF` (space before the backslash). `echo NOTE` is omitted when `note` is empty.

Checked-in shapes: `tests/fixtures/shell-writer/dbi-min.spec.json` and `bring-min.spec.json`.

## Run

From a clone of `SimonBarnett/priority-mcp`, with the .NET 8 SDK:

```powershell
dotnet run --project launcher/shell-writer-cli/PriorityShell.Cli.csproj -- --spec spec.json --out NN.sh
```

The assembly name is `priority-shell`, so a publish produces `priority-shell.exe`. Same flags: `--spec` and `--out`.

Stdout on success is one JSON object: `path`, `sha256`, `bytes`, `upgradeId`. Record `sha256` before install. A UTF-8 `.sh.txt` copy is for review only. Never pass that copy to Install Upgrade.

## Refuse

Exit 2 and no output file when:

- `--spec` or `--out` is missing, or a flag is unknown
- `upgradeId` is unsafe
- `title` is empty
- there are no steps
- `kind` is not `dbi` or `bring`
- a step body is empty
- `--out` contains a `..` segment

Exit 1 is any other failure (the message is on stderr). Do not retry by editing the `.sh` bytes. Fix the spec and run again.

## Not this skill

Do not call this exe against a live company. It never books a Version Revision. Compile from an existing revision with **priority-shell-compile**. Install the bytes this exe wrote with **priority-shell-install** (`allow_dbi` must be true when the shell contains DBI).
