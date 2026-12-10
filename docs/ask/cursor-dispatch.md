# ask.ntsa.uk — Cursor Cloud dispatch (FR #876)

Build a Cursor Cloud session request that pins Priority MCP at **https://priority-mcp.ntsa.uk/mcp** and takes the model from deploy `web.config` (`AskCursorModel` via `read_cursor_model`).

```python
from ask_ntsa.config import load_ask_config
from ask_ntsa.cursor_dispatch import build_cursor_session_request

config = load_ask_config("web.config")
dispatch = build_cursor_session_request(config, d1_context)
```

`dispatch` includes:

| Field | Source |
|-------|--------|
| `model` | `AskCursorModel` in web.config (fail closed) |
| `mcp_servers[0].url` | `https://priority-mcp.ntsa.uk/mcp` |
| `mcp_servers[0].origin` | `https://priority-mcp.ntsa.uk` |
| `context_bundle` | D1 SC context without secrets (FR #875) |

## Tests

```powershell
python -m pytest -q tests/test_fr876_ask_cursor_dispatch.py
```

CI: `v2/tests/test-fr876-ask-cursor-dispatch.ps1` (CAT-T81).