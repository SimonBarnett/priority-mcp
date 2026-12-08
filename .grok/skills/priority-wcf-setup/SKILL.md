---
name: priority-wcf-setup
description: >
  Fill the priority-saas-wcf allowlist for on-prem or SaaS, including the Airc
  LocalSystem profile. Use when instances.json is missing, whoami returns
  no_instances_file or login_connect, or the operator names a Priority host,
  company, and user. /priority-wcf-setup.
---

# Set up the WCF allowlist

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

The client is `v2/apps/priority-saas-wcf/bin/priority-wcf.mjs`. Verbs stay in **priority-saas-wcf**. This skill only fills the allowlist the operator named. Never invent host, tenant, company, or a WCF URL.

## Where the file goes

Default path: `%USERPROFILE%\.priority-saas-wcf\instances.json`.

Override: `PRIORITY_SAAS_WCF_INSTANCES` or `--instances`.

Airc's console runs as LocalSystem. That account's profile is `C:\Windows\system32\config\systemprofile`, so the default file is:

`C:\Windows\system32\config\systemprofile\.priority-saas-wcf\instances.json`

A file under a logged-on user's profile is invisible to that console. `no_instances_file` with that systemprofile path means the service account has no allowlist yet.

Copy the shape from `v2/apps/priority-saas-wcf/instances.example.json`. Required fields: `id`, `host`, `tenant`, `company`, `user`.

## Secrets

The allowlist rejects password, token, and secret keys (`instances_secret_key_forbidden`).

- SaaS: `tokenFile` under `C:\passwords\`, or `PRIORITY_SAAS_TOKEN`. OIDC is **priority-saas-oidc-login**.
- On-prem tabula: `"auth": "password"` and `passwordFile` under `C:\passwords\` (one line, no BOM). `PRIORITY_SDK_PASSWORD` is read first and overrides the file. `tabulaini` is `tabula.ini`. The example row uses `tenant` `tabula`.
- Never put the password on an IRC line, in argv, or in a commit. Do not print the password file.

`allowLive` stays false until the operator has said this instance may be written.

## Host and wcfUrl

`host` is the public hostname the operator gave. The client builds `https://<host>` and, when that URL does not end in `.svc`, priority-web-sdk appends `/wcf/wcf/Service.svc`. That wrong path comes back as `login_connect` / `Can't connect to server`.

Set `wcfUrl` to the `service.svc` URL that answers on that host. Check with `curl.exe -k -s -o NUL -w %{http_code}` before writing the row. On the apidev IIS site, `https://127.0.0.1/wcf/service.svc` was 404 and `https://127.0.0.1/wcf/wcf/service.svc` was 200. The operator host for that box is `apidev.medatecherp.co.uk`, not the short machine name and not `127.0.0.1`.

## Check

```powershell
node bin\priority-wcf.mjs whoami --instance <id>
```

`probe` on the Node shipped with the Airc priority-worker can exit `reason=crash`, `message=fetch is not defined`. That is a CLI bug. File it on SimonBarnett/priority-mcp. Do not treat it as a bad allowlist.

`whoami` must return `ok: true` before `prepare`. Prepare success is still `EXECPREPLOCK.UPD=N` and `LASTPREPDATE` advanced. Do not flip `UPD` in SQL.

On `ok: false`, stop and file an issue with `tools\Report-FomprepIntakeIssue.ps1 -Kind issue`. Include the verb, instance id, redacted JSON, and exit code. No secrets.

## Related

- Client verbs: **priority-saas-wcf**
- On-prem CredMan prep: **priority-formprep**
- OIDC: **priority-saas-oidc-login**
