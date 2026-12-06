# ask.ntsa.uk (D0 + D1 + D2)

HTTP activation surface for Priority service-call (SC) numbers. D1 adds deterministic Medatech OData context JSON. D2 adds Cursor Cloud dispatch (MCP, SOFA, SDK search, agent output schema).

| Path | Purpose |
|------|---------|
| `ask_ntsa/` | Routes, config reader, SC context builder (unit-testable without IIS) |
| `web.config.example` | Deploy keys for Medatech OData URL, credentials, Cursor model |
| `edge/` | Cloudflare Worker stub + DNS notes |
| `../docs/ask/` | Activation contract + SC context pack |

## SC context (D1)

```powershell
python -m ask_ntsa.build_context --sc SC99 --config web.config --log-safe
```

See `docs/ask/sc-context.md`.

## Cursor Cloud (D2)

```powershell
python -m ask_ntsa.run_cursor_job --sc SC99 --config web.config
```

See `docs/ask/cursor-cloud-d2.md`. Cursor jobs require worker skill **`bob-sofa`** (Depends-on SimonBarnett/bobiverse#9143); resolve via skill DAG `get_skill` when the skill is not in the local book.

## Routes

- `GET /health` — liveness JSON
- `POST /v1/sc` — accept SC from JSON body `{"sc":"..."}` or query `?sc=...`; refuse empty

Run locally (stdlib only):

```powershell
python -m ask_ntsa.serve --port 8787
```

Copy `web.config.example` to `web.config` on the host; never commit `web.config`.

See `docs/feature-request-ask-ntsa-vision-2026-11-26.md` for the full product vision.