# Priority SaaS WCF / Web SDK client (generic)

Authoritative companion to catalog skill `priority-saas-wcf`.
Phase 1: allowlist + Bearer `accessToken` + probe/session/form verbs.
Phase 2 (FR #339): `prepare form|procedure|report`, `FORMPREPERRS`, `proc start`, SaaS OData gate.

## Why

On-prem formprep uses CredMan password + `priority-web-sdk`. SaaS tenants
usually need an OIDC Bearer for WCF. This client consumes that token and drives
the same SDK so PriorityAgent can open and edit forms without inventing hosts.

OIDC + MFA remains `priority-saas-oidc-login` / `SAAS_OIDC_LOGIN.md`.

## Allowlist

Path: `%USERPROFILE%\.priority-saas-wcf\instances.json` or
`PRIORITY_SAAS_WCF_INSTANCES` or `--instances`. Example in
`v2/apps/priority-saas-wcf/instances.example.json`.

LocalSystem / Airc console (not the logged-on user): default file is
`C:\Windows\system32\config\systemprofile\.priority-saas-wcf\instances.json`.
`no_instances_file` includes an override hint when the process profile is
`systemprofile`. See skill `priority-wcf-onprem`.

Required per row: `id`, `host`, `tenant`, `company` (DNAME), `user`.
Optional: `tokenFile`, `tabulaini`, `wcfUrl`, `language`, `allowLive`, **`devicename`** (stable WCF seat; default `priority-saas-wcf-<id>`).

On-prem **password** rows (`auth: password` / `passwordFile` / `credentialTarget`):
set **`wcfUrl`** to the full `https://…/service.svc` that returns **HTTP 200** on
that IIS installation. The checked-in example uses `…/wcf/service.svc` as a
sample only; some sites answer only at `…/wcf/wcf/service.svc`. Use the **public
hostname** IIS is bound for — loopback and short internal names often fail with
`login_connect` even when the path is correct. Password login does not run tenant
probe, so a bad `wcfUrl` appears only as `login_connect` until you fix the URL.

Refuse: missing file, empty list, unknown id, secret keys in JSON, writes when
`allowLive` is false.

## Token

- Env `PRIORITY_SAAS_TOKEN`, or
- JSON file with `access_token` (path on the allowlist row).

Never log the token. CLI redacts JWT-shaped strings in dumps.

## SDK login

```js
await priority.login({
  // MUST be the probed WCF URL ending in .svc on SaaS, e.g.
  // https://p.priority-connect.online/wcf/service.svc
  // Host-only URL makes priority-web-sdk append /wcf/wcf/Service.svc (wrong).
  url: 'https://<host>/wcf/service.svc',
  tabulaini: 'tab<tenant>.ini', // from POST /webui/<tenant> (_tabulaini=)
  language: 3,
  profile: { company: '<DNAME>' },
  appname: 'priority-saas-wcf-<run>',
  username: '<user>',
  accessToken: '<bearer>',
  // FR #1044: stable per allowlist id so the next CLI login can take over the seat.
  // Set a unique devicename per parallel seat; do not use a fresh random name every run.
  devicename: 'priority-saas-wcf-<instance-id>',
  appid: '',
  appkey: '',
});
```

When `accessToken` is set, the SDK uses it as the WCF UsernameToken password.

`priority-web-sdk` 3.0.x exports **no server `logout`**. `withSession` still calls
`logout` in `finally`; it is a no-op. Session cleanup relies on the next login
reusing the same `devicename` (or operator disconnect in the UI).

This client resolves `url` from tenant probe `wcf` (preferred) before login.
A successful probe stores `wcf` and `tabulaini` in `%USERPROFILE%\.priority-agent\probe-cache.json` keyed by instance id with `cachedAt` (FR-041). Later logins within 60 minutes reuse that cache and skip the network probe. The cache never stores a token.

## Failure / fallback (field-proven)

| Symptom | Cause | What to do |
|---------|--------|------------|
| `Can't connect to server.` | Host-only `url` → SDK hits `/wcf/wcf/Service.svc` | Use probed `…/wcf/service.svc` (client does this after probe) |
| `To enter the system via the API, you must flag the user as having an API License.` | OIDC user lacks `USERSB.REST` / API License | Tick API License on that user (approved env), **or** for dictionary/trigger reads use **REST PAT** + OData / Priority Cloud MCP |
| OData `You cannot run API with the type of license…` | Same licence class on Bearer TabulaUser | Prefer PAT Basic (`token` / `PAT`) |
| OData empty HTTP 500 without language segment | Some SaaS tenants need `tab….ini,3/<DNAME>` | Try `,2` / `,3` language segment (FR #226 still applies for wrong DNAME) |
| `token_file_invalid_json` | UTF-8 BOM from PowerShell `Set-Content` | Client strips BOM; write tokens UTF-8 **no BOM** |
| `token_expired` | OIDC `expires_in` ~1800s elapsed | Re-run `priority-saas-oidc-login` (`retryable: false`) |
| `login_connect` | `Can't connect to server.` | URL must end in `.svc` (probed `wcf` on Bearer rows; explicit `wcfUrl` on password rows). Wrong IIS path or non-public host → fix `wcfUrl` / hostname (`retryable: true` on fail JSON; caller retries, not this client) |
| `api_licence` | API License flag missing | Tick USERSB.REST (`retryable: false`, hint on fail JSON) |
| `login_already_connected` (exit 3) | Prior WCF session still registered; empty catalog rows after `ipwarning` | Use default stable `devicename` per id, or set distinct `devicename` per parallel seat; not `name_missing` |
| `name_missing` on `prepare form` but form runs in UI | Row on `EXEC` with `TYPE=F` but no `EFORM` generator row (FR #1043) | Client retries on `EXEC` and runs `FORMPREPDRCT2` there (`catalog=EXEC`, `eformAbsent: true`). If `EXEC` has the form but activation fails, `reason` is `form_on_exec_not_eform` — not a second `name_missing` |
| `form_on_exec_not_eform` | `EXEC` shows `TYPE=F` but `FORMPREPDRCT2` activate/walk failed | Read `errors[]`, `detail`, `activateMessage`; fix dictionary/prep on tenant — do not SQL-flip `UPD` |

**Scope:** use this client for **Web SDK form walks** (and Phase 2 prepare). For Cloud **dictionary / FORMTRIG / EFORM** archaeology, prefer `priority-odata-dev` (PAT) or `priority-mcp-forms` first — do not burn MFA on WCF when PAT already works.

## CLI

See `v2/apps/priority-saas-wcf/README.md`.

### Phase 2 CLI

- `prepare form|procedure|report --instance <id> --name <ENAME>`
- **FR #1043 — `prepare form`:** search order is `EFORM` then `EXEC` (`TYPE=F` only). Success JSON may show `catalog=EXEC` and `eformAbsent: true`. Contract: `docs/wcf-cli-verb-contract.md`; tests: `fr-1043-prepare-eform-exec.test.mjs`.
- `proc start --instance <id> --name <ENAME> [--ptype P|R]`
- Optional allowlist `odataBase` (+ env `PRIORITY_SAAS_ODATA_PAT`) for independent UPD/LASTPREPDATE re-read when local SQL is unavailable.
- Never claim prepared without gate (`preparedClaim`); `walkOk` alone is not Form Prep success.

## Related

- airc fleet Priority verbs (on-prem CredMan / SOAP): bobiverse `airc/priority-worker`
- On-prem named form prep: `src/Prepare-NamedForm.ps1`
- UAT walk notes: `priority-uat-wcf`
- OData / PAT: `priority-odata-dev`, `ODATA_REST_CLOUD.md`
- MCP forms: `priority-mcp-forms`, `priority-mcp-setup`