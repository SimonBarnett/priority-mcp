---
name: priority-sdk-docs-search
description: >
  Search and fetch official Priority SDK documentation at
  https://prioritysoftware.github.io/ only. Refuse other hosts and invented
  SDK URLs. Use when ask.ntsa.uk, Priority SDK web docs, developer portal, or
  /priority-sdk-docs-search.
---

# Priority SDK docs search (allowlisted)

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

**FR #878:** only `https://prioritysoftware.github.io` is an allowed documentation origin.

## When

- Priority Web SDK, OData REST, MCP server, installation, or customization docs on the official site
- ask.ntsa.uk Cursor jobs need SDK references (not Medatech network mirrors alone)

## Allowlist

| Allowed | Refused |
|---------|---------|
| `https://prioritysoftware.github.io/...` | Any other host (including typosquat subdomains) |
| Paths under that origin | Hard-coded unofficial SDK bases |

Before `WebFetch` or HTTP GET, run:

```powershell
python -m ask_ntsa.sdk_search --url "<absolute-url>"
```

Or build a path:

```powershell
python -m ask_ntsa.sdk_search --path /mcp/setup/
```

Python API: `ask_ntsa.sdk_search.assert_sdk_search_url(url)` raises `SdkSearchUrlError` when refused.

## Common entry points

- MCP: https://prioritysoftware.github.io/mcp/setup/
- SDK customizations: https://prioritysoftware.github.io/sdk/Installing-Customizations
- OData: https://prioritysoftware.github.io/odata/latest/

## Success

Agent cites live official docs from the allowlisted origin only.

## Do not

- Invent `prioritysoftware.*` URLs not validated by the allowlist helper
- Substitute third-party wikis or local mirrors when the job requires official SDK wording