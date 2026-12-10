---
name: priority-saas-wcf
description: >
  Allowlist-gated Priority SaaS Web SDK (WCF) client for PriorityAgent:
  Bearer accessToken login, tenant probe, form start/rows/set/save/subform,
  prepare form|procedure|report|interface, FORMPREPERRS, proc start, whoami USERLOGIN,
  table exists|columns, interface list|run, SaaS OData gate.
  Use when: SaaS WCF, Cloud Web SDK, priority-wcf.mjs, formStart SaaS,
  connect SaaS Priority, accessToken WCF, prepare SaaS, whoami, /priority-saas-wcf.
---

# Thin WCF CLI (`priority-saas-wcf` skill)

**Source of truth:** https://github.com/SimonBarnett/priority-mcp — implement verbs only under `v2/apps/priority-saas-wcf/`. **Bobiverse** vendors a pin into `airc/priority-worker`; never fork a second prepare client.

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Runner: `v2/apps/priority-saas-wcf/` (`bin/priority-wcf.mjs`).
Contract: `docs/wcf-cli-verb-contract.md`.
Long form: `docs/skill-sources/programming/SAAS_WCF_CLIENT.md`.
Grab from catalog MCP (`get_skill` with `name=priority-saas-wcf`).

## When

Need a **deterministic** Web SDK session against Priority **SaaS / Cloud**
(`p.priority-connect.online` or regional host) to **open/edit business forms**
or **prepare form/procedure/report/interface** / run `proc start` / **table** /
**interface** verbs. On-prem CredMan password
path stays `priority-formprep` / `src/Prepare-NamedForm.ps1`.

For Cloud **dictionary / trigger** archaeology (`EFORM`, `FORMTRIG`, SEARCH-ALL-FIELD
bodies), prefer **REST PAT + OData** (`priority-odata-dev`) or **Priority Cloud MCP**
(`priority-mcp-forms`) first — do not start MFA solely for that.

## Hard rules

1. Never invent host, tenant, company DNAME, or WCF URL. Allowlist only.
2. Never commit or log tokens, passwords, or OTPs.
3. OIDC + MFA first for Web SDK: `priority-saas-oidc-login` -> token file under `C:\passwords\` (UTF-8 no BOM; `expires_in` + `obtained_at` ok).
4. This client reads `PRIORITY_SAAS_TOKEN` or `instance.tokenFile` (`access_token`); login URL = probed `wcf` (`…/service.svc`).
5. **On-prem password rows:** set allowlist `wcfUrl` to the **`service.svc` URL that returns HTTP 200** on that IIS site. The example `…/wcf/service.svc` is a sample only — nested paths like `…/wcf/wcf/service.svc` are valid when that is what answers. Use the **public hostname** the site expects; loopback and short names often yield `login_connect` even with the right path. Password login **skips probe**, so wrong `wcfUrl` shows up only as `login_connect` — verify the URL before password sessions (HTTP GET or Bearer `probe` on the same host).
6. Live writes need `allowLive: true` and explicit operator approval.
7. REST `…/service.svc/formStart` 404 on SaaS is not proof auth failed; use this SDK.
8. OIDC user needs API License (`USERSB.REST`) for WCF login; otherwise use PAT/MCP fallback (see `SAAS_WCF_CLIENT.md`).
9. One thin CLI only: extend `bin/priority-wcf.mjs` / `lib/prepare.mjs` here; bobiverse copies the pin — do not add a parallel prepare implementation.

## CLI `ok: false` playbook (FR #858) — CAST IRON

When `priority-wcf.mjs` (or an MCP tool that shells it) prints **`"ok": false`** on stdout:

1. **Stop.** Treat `reason`, `errors[]`, and the process exit code as the authoritative failure. Do not retry by guessing.
2. **Do not hand-walk SOAP** or invent WCF envelopes — no manual `SOAPAction`, raw `service.svc` POST bodies, WINRUN/WINACTIV, ad-hoc `priority-web-sdk` calls outside this CLI, bobiverse `airc/scripts/priority_wcf.py`, or curl/fetch "one more try".
3. **`no_instances_file` under LocalSystem?** The default path is that process's
   profile (often `systemprofile`), not `%USERPROFILE%` of the logged-on user.
   Follow `message` on stdout: copy the allowlist there or set
   `PRIORITY_SAAS_WCF_INSTANCES` / `--instances`.
4. **File an FR or issue on `SimonBarnett/priority-mcp` in the same turn** via `tools\Report-FomprepIntakeIssue.ps1 -Kind fr|issue` with verb, allowlisted `instance` id, redacted stdout JSON, exit code, and the business goal — never secrets.
5. **Missing or wrong verb?** Open a branch + PR that extends `v2/apps/priority-saas-wcf/` — never bypass the thin CLI.

## Loop

1. Copy `v2/apps/priority-saas-wcf/instances.example.json` to
   `%USERPROFILE%\.priority-saas-wcf\instances.json` and fill real allowlist rows.
   **LocalSystem / Airc console** does not see a logged-on user profile — use
   `C:\Windows\system32\config\systemprofile\.priority-saas-wcf\instances.json`
   or set `PRIORITY_SAAS_WCF_INSTANCES` / `--instances` (skill `priority-wcf-onprem`).
2. `cd v2/apps/priority-saas-wcf && npm ci` (once).
3. Obtain token (skill `priority-saas-oidc-login`); store JSON with `access_token`.
4. `node bin/priority-wcf.mjs probe --instance <id>`
5. `node bin/priority-wcf.mjs session --instance <id>`
6. `node bin/priority-wcf.mjs whoami --instance <id>` -> `{ok,userLogin,source}` (`login` or `users`); never OS user; exit 3 = `user_unidentified`.
7. `--dry-run` on any verb: prints `instanceId`, `verb`, `write` without login
   (unknown instance still exits 2 / `instance_unknown`). Does not write last-user.json.
8. Form verbs: `form start|rows|set|save|subform|action` with `--form <ENAME>`
   (`form action --name <activation>` needs `allowLive`; returns message list).
   `form subform --set --fields-file <path>` writes the child only (`allowLive`
   required; refuse before login). Bare `form subform` without `--set` stays read-only.
9. Prefer `--request <path>` (UTF-8 JSON) for `fields` / `filter` / `inputs` / `name` /
   `form` / `subform` so Windows quoting is not required. Invalid JSON exits 2
   (`request_invalid`) before login. Keep request files outside the repo.
10. Prepare: `prepare form|procedure|report` and `prepare interface --name <ENAME>` (needs `allowLive`).
   Success = walk ended **and** independent gate (`odataBase` OData UPD/LASTPREPDATE
   when SQL unavailable). Without gate, `preparedClaim` stays false.
    **FR #1043 — `prepare form`:** tries `EFORM` first; when empty but `EXEC` has
    the same `ENAME` with `TYPE=F`, runs `FORMPREPDRCT2` from `EXEC` (`eformAbsent:
    true`). If `EXEC` shows the form but prep cannot start, `reason` is
    `form_on_exec_not_eform` (not `name_missing`).
11. Proc: `proc start --name <ENAME> [--ptype P]`.
12. Table: `table exists|columns --name <TNAME>` (reads). Writes: `table column add`, `table create` (SQL `sqlProfile` or `dictionaryForms.tableCreate` SDK walk — FR #852).
13. Interface: `interface list` (read) and `interface run --name <ENAME>` (write; `allowLive`).
14. `proc start` and `prepare` JSON include `urls: string[]` from SDK displayUrl
    steps (`displayUrlOf`). Missing URLs are `[]`. Do not download those URLs.

## Related

- OIDC: `priority-saas-oidc-login`
- UAT walk notes: `priority-uat-wcf`
- OData/PAT: `priority-odata-dev`
- On-prem formprep: `priority-formprep`
- On-prem WCF allowlist and EFORM lookup: `priority-wcf-onprem`
