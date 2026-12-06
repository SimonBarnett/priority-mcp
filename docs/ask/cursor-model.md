# ask.ntsa.uk — Cursor model from web.config (FR #874)

Deploy key **`AskCursorModel`** in `web.config` (see `ask/web.config.example`). Never hard-code a Cursor model id in application source.

## Read API

```python
from pathlib import Path
from ask_ntsa.config import load_ask_config
from ask_ntsa.cursor_model import read_cursor_model, read_cursor_model_from_path

config = load_ask_config(Path("web.config"))
model = read_cursor_model(config)

# or
model = read_cursor_model_from_path(Path("web.config"))
```

`read_cursor_model` raises `CursorModelError` when the configured model is missing or whitespace-only (fail closed). `load_ask_config` also fails closed when `AskCursorModel` is absent, empty, or still a placeholder.

## Tests

```powershell
python -m pytest -q tests/test_fr874_ask_cursor_model.py
```

CI: `v2/tests/test-fr874-ask-cursor-model.ps1` (CAT-T79).