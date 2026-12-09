"""FR #863 digest D2: Cursor Cloud context, MCP pin, SOFA, SDK search, agent output."""
from __future__ import annotations

import json
import tempfile
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
ASK_NTSA = ASK / "ask_ntsa"
import sys

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.agent_output import AgentOutputError, parse_agent_output, validate_agent_output  # noqa: E402
from ask_ntsa.config import AskDeployConfig, AskConfigError, load_ask_config  # noqa: E402
from ask_ntsa.context_bundle import build_cursor_context_bundle  # noqa: E402
from ask_ntsa.cursor_dispatch import (  # noqa: E402
    MCP_NTSA_MCP_URL,
    MCP_NTSA_ORIGIN,
    build_cursor_session_request,
)
from ask_ntsa.cursor_model import CursorModelError, read_cursor_model  # noqa: E402
from ask_ntsa.sdk_search import (  # noqa: E402
    PRIORITY_SDK_DOCS_ORIGIN,
    SdkSearchUrlError,
    assert_sdk_search_url,
)
from ask_ntsa.sofa_skill import BOB_SOFA_SKILL_ID, sofa_skill_requirement  # noqa: E402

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

PIN_FORBIDDEN_MODEL_STRINGS = (
    "composer-2.5",
    "gpt-5",
    "claude-",
    "deploy-model-from-config",
)


def _config() -> AskDeployConfig:
    return AskDeployConfig(
        medatech_odata_url="https://odata.test.invalid/",
        medatech_username="ci_user",
        medatech_password="secret",
        cursor_model="pin-test-model",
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


def test_fr874_no_hard_coded_model_in_production_modules():
    py_files = [p for p in ASK_NTSA.glob("*.py") if p.name != "__init__.py"]
    combined = ""
    for path in py_files:
        if path.name.startswith("test_"):
            continue
        combined += path.read_text(encoding="utf-8")
    for needle in PIN_FORBIDDEN_MODEL_STRINGS:
        assert needle not in combined, f"hard-coded model pin {needle!r} in ask_ntsa"


def test_fr875_bundle_strips_secrets():
    bundle = build_cursor_context_bundle(SAMPLE_D1)
    blob = json.dumps(bundle)
    assert "ci_user" not in blob
    assert "odata_user" not in bundle["context"]
    assert bundle["sc"] == "SC99"
    assert bundle["context"]["header"]["DOCNO"] == "SC99"


def test_fr876_mcp_origin_and_model_from_config():
    dispatch = build_cursor_session_request(_config(), SAMPLE_D1)
    assert dispatch["model"] == "pin-test-model"
    assert dispatch["mcp_servers"][0]["origin"] == MCP_NTSA_ORIGIN
    assert dispatch["mcp_servers"][0]["url"] == MCP_NTSA_MCP_URL
    assert MCP_NTSA_ORIGIN == "https://priority-mcp.ntsa.uk"


def test_fr877_sofa_depends_on_9143():
    doc = (REPO / "docs" / "ask" / "cursor-cloud-d2.md").read_text(encoding="utf-8")
    assert "#9143" in doc
    assert BOB_SOFA_SKILL_ID in doc
    req = sofa_skill_requirement()
    assert req["skill_id"] == "bob-sofa"
    assert "#9143" in str(req["depends_on"])
    assert req["status"] == "load"
    skip = sofa_skill_requirement(sofa_available=False)
    assert skip["status"] == "skipped"


def test_fr878_allowlist_accepts_priority_sdk_docs():
    url = assert_sdk_search_url("https://prioritysoftware.github.io/odata/latest/")
    assert url.startswith(PRIORITY_SDK_DOCS_ORIGIN)


def test_fr878_rejects_other_hosts():
    with pytest.raises(SdkSearchUrlError):
        assert_sdk_search_url("https://example.invalid/docs")
    with pytest.raises(SdkSearchUrlError):
        assert_sdk_search_url("https://prioritysoftware.github.io.evil.com/")


def test_fr878_malformed_url_raises_sdk_search_error():
    with pytest.raises(SdkSearchUrlError, match="invalid"):
        assert_sdk_search_url("http://[::1")


def test_fr879_schema_validation():
    good = {
        "fix": "Restart Priority App service",
        "suggestions": ["Check Redis service"],
        "clarifying_questions": ["Is this on-prem or cloud?"],
    }
    out = validate_agent_output(good)
    assert out["fix"] == good["fix"]

    with pytest.raises(AgentOutputError):
        validate_agent_output({"fix": "", "suggestions": [], "clarifying_questions": []})

    parsed = parse_agent_output(json.dumps(good))
    assert parsed["suggestions"][0] == "Check Redis service"