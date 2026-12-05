# ask.ntsa.uk — deterministic SC context (D1)

Builds a fixed-shape JSON pack from Medatech OData for one service call (`DOCUMENTS_Q`, type `Q`).

## CLI

From repo root (deploy host copies `web.config` beside the ask app):

```powershell
cd ask
python -m ask_ntsa.build_context --sc SC263625 --config web.config --log-safe
```

Exit codes: `0` success; `2` config/usage; `3` SC not found.

## Context JSON

| Key | Source |
|-----|--------|
| `header` | `DOCUMENTS_Q` filtered by `DOCNO` + `TYPE=Q` (fixed `$select`) |
| `customer` | `CUSTOMERS` for header `CUSTNAME` when present |
| `internal_text` | `INTERNALDIALOGTEXT_SUBFORM` (HTML stripped) |
| `customer_text` | `EXTERNALDIALOGTEXT_SUBFORM` (HTML stripped) |
| `attachments` | `EXTFILES_SUBFORM` metadata (`EXTFILENAME`, `EXTFILEDES`, …) only |

Passwords and deploy placeholders are never echoed; use `ask_ntsa.redact` for log-safe dumps.

## Tests

```powershell
python -m pytest -q tests/test_fr862_ask_d1.py
```

Uses an injectable OData fetcher (no live Medatech in CI).

## Issues

Digest SimonBarnett/priority-mcp#862; children #871, #872, #873.