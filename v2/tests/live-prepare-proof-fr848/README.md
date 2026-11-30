# FR #848 — live prepare proof evidence

Committed JSON here is **redacted machine proof** from `v2/apps/priority-saas-wcf/scripts/priority-live-prepare-proof.mjs`.

## Generate (machine-pinned; not portable CI)

On a host with:

- `~\.priority-saas-wcf\instances.json` rows for tabula DEV (`ce-priority-dev` or env override) and SaaS Bearer (`saas-dev` or override)
- `allowLive: true` on both rows
- Secrets only under `C:\passwords` or CredMan (never git)

```powershell
cd v2\apps\priority-saas-wcf
node scripts\priority-live-prepare-proof.mjs run --instances $env:USERPROFILE\.priority-saas-wcf\instances.json
```

Dry-run (CI / npm test):

```powershell
node scripts\priority-live-prepare-proof.mjs run --dry-run --instances <fixture-allowlist.json>
```

Evidence file path is printed as `evidencePath` on stdout. Commit only redacted JSON; `npm test` fails when a committed `evidence*.json` under this folder contains JWTs, Bearer tokens, or raw password keys.