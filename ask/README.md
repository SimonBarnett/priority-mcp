# ask.ntsa.uk (D0 foundation)

HTTP activation surface for Priority service-call (SC) numbers. Deeper digests (context, Cursor, writeback) build on this tree.

| Path | Purpose |
|------|---------|
| `ask_ntsa/` | Pure-Python routes + config reader (unit-testable without IIS) |
| `web.config.example` | Deploy keys for Medatech OData URL, credentials, Cursor model |
| `edge/` | Cloudflare Worker stub + DNS notes |
| `../docs/ask/` | Priority direct-activation contract |

## Routes

- `GET /health` — liveness JSON
- `POST /v1/sc` — accept SC from JSON body `{"sc":"..."}` or query `?sc=...`; refuse empty

Run locally (stdlib only):

```powershell
python -m ask_ntsa.serve --port 8787
```

Copy `web.config.example` to `web.config` on the host; never commit `web.config`.

See `docs/feature-request-ask-ntsa-vision-2026-11-26.md` for the full product vision.