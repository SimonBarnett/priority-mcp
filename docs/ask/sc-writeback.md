# ask.ntsa.uk — SC internal comment writeback (D3)

Appends Cursor agent output to the **internal** service-call dialogue only (`INTERNALDIALOGTEXT_SUBFORM`). Customer-facing `EXTERNALDIALOGTEXT_SUBFORM` is never written.

## CLI

From repo root (deploy host copies `web.config` beside the ask app):

```powershell
cd ask
python -m ask_ntsa.write_response --sc SC263625 --dedupe-key "ask-2026-12-05-abc" --body "Suggested fix: ..."
```

Or pipe the response body on stdin:

```powershell
Get-Content agent-response.txt | python -m ask_ntsa.write_response --sc SC263625 --dedupe-key "ask-2026-12-05-abc"
```

Exit codes: `0` success (including dedupe skip); `2` config/validation error.

## Idempotency

Each write carries a caller-supplied `dedupe_key`. The HTML block includes `<!-- ask-ntsa-dedupe:<key> -->`. A retry with the same key returns `written: false` and `skipped: dedupe` without PATCHing again.

## Tests

```powershell
python -m pytest -q tests/test_fr864_ask_d3.py
```

Uses an injectable OData fetcher (no live Medatech in CI).

## Issues

Digest SimonBarnett/priority-mcp#864; children #880, #881.