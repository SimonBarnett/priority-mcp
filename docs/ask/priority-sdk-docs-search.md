# Priority SDK web docs search (FR #878)

**Issue:** SimonBarnett/priority-mcp#878  
**Origin allowlist:** `https://prioritysoftware.github.io` only.

Agents answering ask.ntsa.uk jobs must use official Priority SDK / MCP documentation on that host. Do not fetch invented SDK URLs or third-party mirrors.

## Library API

Module `ask_ntsa.sdk_search`:

| Function | Purpose |
|----------|---------|
| `assert_sdk_search_url(url)` | Accept when origin is allowlisted; else `SdkSearchUrlError` |
| `priority_sdk_search_url(path)` | Build `https://prioritysoftware.github.io` + path |

## CLI

```powershell
python -m ask_ntsa.sdk_search --path /mcp/setup/
python -m ask_ntsa.sdk_search --url https://prioritysoftware.github.io/odata/latest/
```

Refused example (exit 2):

```powershell
python -m ask_ntsa.sdk_search --url https://example.invalid/docs
```

## Catalog skill

Load `priority-sdk-docs-search` from the Priority skill catalog for agent instructions.

## Tests

```powershell
python -m pytest -q tests/test_fr878_ask_sdk_search.py
powershell -NoProfile -File .\v2\tests\test-fr878-ask-sdk-search.ps1
```