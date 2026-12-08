---
name: priority-wcf-onprem
description: >
  On-prem tabula setup for the priority-wcf.mjs Web SDK client: allowlist
  path, wcfUrl, instance id, passwordFile, whoami, and form prepare lookup.
  Use when: on-prem WCF, tabula.ini, Airc priority-worker, apidev,
  instances.json, EFORM name_missing, EXEC form lookup, already connected,
  /priority-wcf-onprem.
---

# On-prem WCF (`priority-wcf-onprem`)

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Same CLI as `priority-saas-wcf`: `v2/apps/priority-saas-wcf/bin/priority-wcf.mjs`.
Bobiverse vendors a pin under `airc/priority-worker`. Do not start a second client.

Learned on an on-prem IIS host, company `demo`, tabulaini `tabula.ini`, 2026-12-08.
Do not copy that host's names into another allowlist. Fill only what the operator named.

## Allowlist

Default file: `%USERPROFILE%\.priority-saas-wcf\instances.json`.
Override with `PRIORITY_SAAS_WCF_INSTANCES` or `--instances`.

The Airc console runs as LocalSystem. It does not see a logged-on user's profile.
Its file is:

`C:\Windows\system32\config\systemprofile\.priority-saas-wcf\instances.json`

Required fields: `id`, `host`, `tenant`, `company`, `user`.
Password login also needs `auth: "password"`, `passwordFile` under `C:\passwords`, and `tabulaini` (`tabula.ini` on tabula).
`allowLive` stays false until the operator allows writes.
Never put the password in the JSON, the IRC line, or a commit.

`id` must match `^[A-Za-z0-9][A-Za-z0-9._@-]{0,63}$`. A backslash or slash is rejected (`instance id is not usable`). The SQL instance name is not the CLI `--instance` id.

`host` is the public hostname. `wcfUrl` must be the `service.svc` that answers. Password login does not probe. A host-only URL gets `/wcf/wcf/Service.svc` appended and fails with `Can't connect to server` when that path is wrong.
On one IIS site, `https://127.0.0.1/wcf/service.svc` was HTTP 404 and `https://127.0.0.1/wcf/wcf/service.svc` was HTTP 200. Loopback and the short host name still failed login. The working URL used the public host plus the path that returned 200.
The example row in `instances.example.json` uses `/wcf/service.svc`. Confirm the path on the site. Do not assume the example path.

The user must have an API licence. `whoami` must return `ok: true` and `userLogin` before any prepare.

## Form lookup

`prepare form` searches catalog `EFORM` and runs `FORMPREPDRCT2`.
`lib/form.mjs` calls `formStart(..., 0)`. With that flag, `getRows` can come back empty even though the form exists. An empty read is reported as `name_missing`.

`EXEC` can return the row when `EFORM` does not. On this host `ZMED_RPTOUTPUT` was type `F` in `T$EXEC` and visible on `EXEC` with a blank module name. `EFORM` still returned no row after the forms were linked in `EXECMODULE` to the same module as a form `EFORM` does list. Do not treat that as prepared.

`logout` does not always drop the server session. The next call can say the user is already connected on another device and return no rows. That is also reported as `name_missing` when the message list is empty. Recycle the IIS pool that hosts WCF only to clear a stuck session. Do not recycle it as a prepare step.

Prepared means `EXECPREPLOCK.UPD = N` and `LASTPREPDATE` moved. Never SQL-update `UPD`.

## When `ok` is false

Stop. File an issue on SimonBarnett/priority-mcp with the verb, instance id, and redacted JSON. Use `tools/Report-FomprepIntakeIssue.ps1`. No passwords, tokens, or password-file contents.

## Related

- `priority-saas-wcf`
- `priority-formprep`
- `priority-saas-oidc-login`
