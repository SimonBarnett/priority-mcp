# ask.ntsa.uk — Cursor Cloud context bundle (FR #875)

Build a prompt-safe JSON bundle from the D1 deterministic SC context pack (`ask_ntsa.sc_context`). The bundle is what Cursor Cloud dispatch sends to the agent. **No secrets** in the bundle: strip credential fields and run `redact_mapping` on the body.

## API

```python
from ask_ntsa.context_bundle import build_cursor_context_bundle
from ask_ntsa.sc_context import build_sc_context_from_config

d1 = build_sc_context_from_config("SC99", config_path)
bundle = build_cursor_context_bundle(d1)
```

`build_cursor_context_bundle` requires `d1["ok"] is True` and a non-empty `d1["sc"]`. Top-level credential keys such as `odata_user` are dropped; nested secret-shaped keys are redacted to `<redacted>`.

## Tests

```powershell
python -m pytest -q tests/test_fr875_ask_context_bundle.py
```

CI: `v2/tests/test-fr875-ask-context-bundle.ps1` (CAT-T80).