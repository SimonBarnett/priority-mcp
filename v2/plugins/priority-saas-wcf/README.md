# priority-saas-wcf (local execute MCP)

Thin stdio MCP that calls `v2/apps/priority-saas-wcf/bin/priority-wcf.mjs` — same JSON contract as the CLI. Allowlist and `C:\passwords` path rules are unchanged.

**Tools:** `list_instances`, `wcf_prepare`, `wcf_form`, `wcf_proc`, `wcf_table`, `wcf_interface`, `get_skill`.

**Allowlist:** copy `v2/apps/priority-saas-wcf/instances.example.json` to `%USERPROFILE%\.priority-saas-wcf\instances.json`.

```powershell
grok plugin install priority-saas-wcf --trust
```

Use `dry_run: true` on verb tools to plan without login (same as CLI `--dry-run`).