# ask.ntsa.uk (D0 + D1 + D2; D3–D5)

HTTP activation surface for Priority service-call (SC) numbers. D1 adds deterministic Medatech OData context JSON. D2 adds Cursor Cloud dispatch (MCP, SOFA, SDK search, agent output schema). D3 appends agent responses to internal SC comments only; D4 posts billable hours as SimonB; D5 harvests skills each iteration that learns a playbook.

**CAST IRON:** **harvest every ask iteration** that learns a repeatable Priority playbook in the **same turn** as SC completion (Bobiverse intake to `SimonBarnett/priority-mcp`; branch + PR via [`harvest-priority-skills`](../.grok/skills/harvest-priority-skills/SKILL.md)). Do not leave lessons only in chat.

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

## Cursor model (FR #874)

`AskCursorModel` in deploy `web.config` — use `ask_ntsa.cursor_model.read_cursor_model` (fail closed). See `docs/ask/cursor-model.md`.

## Cursor context bundle (FR #875)

From D1 SC context JSON, build a secret-free bundle for Cursor Cloud:

```python
from ask_ntsa.context_bundle import build_cursor_context_bundle
bundle = build_cursor_context_bundle(d1_context)
```

See `docs/ask/cursor-context-bundle.md`.

## Cursor Cloud dispatch (FR #876)

Session envelope: Priority MCP pinned to `https://priority-mcp.ntsa.uk/mcp`, model from `AskCursorModel`:

```python
from ask_ntsa.config import load_ask_config
from ask_ntsa.cursor_dispatch import build_cursor_session_request
dispatch = build_cursor_session_request(load_ask_config("web.config"), d1_context)
```

See `docs/ask/cursor-dispatch.md`.

## Priority SDK docs search (FR #878)

Allowlisted origin `https://prioritysoftware.github.io` only:

```powershell
python -m ask_ntsa.sdk_search --path /mcp/setup/
python -m ask_ntsa.sdk_search --url https://prioritysoftware.github.io/odata/latest/
```

See `docs/ask/priority-sdk-docs-search.md` and catalog skill `priority-sdk-docs-search`.

## Internal writeback (D3)

```powershell
python -m ask_ntsa.write_response --sc SC99 --dedupe-key "ask-run-id" --body "Suggested fix..."
```

See `docs/ask/sc-writeback.md`.

## Hours (D4)

```powershell
python -m ask_ntsa.post_hours --sc SC99 --wall-minutes 7
```

See `docs/ask/sc-hours.md`.

## Skill harvest (D5)

```powershell
python -m ask_ntsa.complete_iteration --sc SC99 --learned-playbook --summary "..." --lesson "..."
```

See `docs/ask/sc-harvest.md`.

## Routes

- `GET /health` — liveness JSON
- `POST /v1/sc` — accept SC from JSON body `{"sc":"..."}` or query `?sc=...`; refuse empty

Run locally (stdlib only):

```powershell
python -m ask_ntsa.serve --port 8787
```

Copy `web.config.example` to `web.config` on the host; never commit `web.config`.

See `docs/feature-request-ask-ntsa-vision-2026-11-26.md` for the full product vision.