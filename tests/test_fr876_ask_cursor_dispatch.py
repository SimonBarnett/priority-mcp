"""FR #876: Cursor session loads priority-mcp.ntsa.uk with configured model."""
from __future__ import annotations

import sys
import tempfile
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.config import AskDeployConfig, load_ask_config  # noqa: E402
from ask_ntsa.cursor_dispatch import (  # noqa: E402
    MCP_NTSA_MCP_URL,
    MCP_NTSA_ORIGIN,
    build_cursor_session_request,
)
from ask_ntsa.cursor_model import read_cursor_model  # noqa: E402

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

SAMPLE_D1 = {
    "ok": True,
    "sc": "SC99",
    "odata_user": "ci_user",
    "header": {"DOCNO": "SC99", "DETAILS": "Printer jam"},
    "customer": {"CUSTNAME": "CS000001"},
    "internal_text": "Internal note",
    "customer_text": "Customer text",
    "attachments": [],
}


def _config() -> AskDeployConfig:
    return AskDeployConfig(
        medatech_odata_url="https://odata.test.invalid/",
        medatech_username="ci_user",
        medatech_password="secret",
        cursor_model="pin-test-model",
    )


def test_fr876_mcp_origin_and_model_from_config():
    dispatch = build_cursor_session_request(_config(), SAMPLE_D1)
    assert dispatch["provider"] == "cursor-cloud"
    assert dispatch["model"] == "pin-test-model"
    assert dispatch["mcp_servers"][0]["origin"] == MCP_NTSA_ORIGIN
    assert dispatch["mcp_servers"][0]["url"] == MCP_NTSA_MCP_URL
    assert MCP_NTSA_ORIGIN == "https://priority-mcp.ntsa.uk"
    assert dispatch["context_bundle"]["sc"] == "SC99"


def test_fr876_model_from_web_config_path():
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / "web.config"
        path.write_text(DEPLOY_WEB_CONFIG, encoding="utf-8")
        cfg = load_ask_config(path)
        assert read_cursor_model(cfg) == "deploy-model-from-config"
        dispatch = build_cursor_session_request(cfg, SAMPLE_D1)
        assert dispatch["model"] == "deploy-model-from-config"


def test_fr876_mcp_url_pin_constant_in_module():
    text = (ASK / "ask_ntsa" / "cursor_dispatch.py").read_text(encoding="utf-8")
    assert 'MCP_NTSA_ORIGIN = "https://priority-mcp.ntsa.uk"' in text
    assert MCP_NTSA_MCP_URL == "https://priority-mcp.ntsa.uk/mcp"