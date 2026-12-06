"""FR #874: Cursor model from web.config AskCursorModel (fail closed; no hard-coded pins)."""
from __future__ import annotations

import sys
import tempfile
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
ASK_NTSA = ASK / "ask_ntsa"

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.config import AskConfigError, AskDeployConfig, load_ask_config  # noqa: E402
from ask_ntsa.cursor_model import CursorModelError, read_cursor_model  # noqa: E402

DEPLOY_WEB_CONFIG = """<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="AskMedatechODataUrl" value="https://odata.test.invalid/odata/Priority/"/>
    <add key="AskMedatechUsername" value="ci_user"/>
    <add key="AskMedatechPassword" value="ci_secret_password"/>
    <add key="AskCursorModel" value="deploy-model-from-config"/>
  </appSettings>
</configuration>
"""

PIN_FORBIDDEN_MODEL_STRINGS = (
    "composer-2.5",
    "gpt-5",
    "claude-",
    "deploy-model-from-config",
)


def test_fr874_missing_model_fails_closed():
    cfg = AskDeployConfig(
        medatech_odata_url="https://x/",
        medatech_username="u",
        medatech_password="p",
        cursor_model="   ",
    )
    with pytest.raises(CursorModelError):
        read_cursor_model(cfg)


def test_fr874_present_model_from_config():
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / "web.config"
        path.write_text(DEPLOY_WEB_CONFIG, encoding="utf-8")
        cfg = load_ask_config(path)
        assert read_cursor_model(cfg) == "deploy-model-from-config"


def test_fr874_missing_ask_cursor_model_key_fails_closed():
    partial = """<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="AskMedatechODataUrl" value="https://odata.test.invalid/odata/Priority/"/>
    <add key="AskMedatechUsername" value="ci_user"/>
    <add key="AskMedatechPassword" value="ci_secret_password"/>
  </appSettings>
</configuration>
"""
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / "web.config"
        path.write_text(partial, encoding="utf-8")
        with pytest.raises(AskConfigError, match="AskCursorModel"):
            load_ask_config(path)


def test_fr874_no_hard_coded_model_in_production_modules():
    py_files = [p for p in ASK_NTSA.glob("*.py") if p.name != "__init__.py"]
    combined = ""
    for path in py_files:
        if path.name.startswith("test_"):
            continue
        combined += path.read_text(encoding="utf-8")
    for needle in PIN_FORBIDDEN_MODEL_STRINGS:
        assert needle not in combined, f"hard-coded model pin {needle!r} in ask_ntsa"