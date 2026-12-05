"""FR #862 digest D1: deterministic SC context builder (children #871–#873)."""
from __future__ import annotations

import json
import tempfile
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
import sys

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.config import AskConfigError, load_ask_config  # noqa: E402
from ask_ntsa.odata_client import ODataClient  # noqa: E402
from ask_ntsa.redact import redact_for_log, redact_mapping  # noqa: E402
from ask_ntsa.sc_context import (  # noqa: E402
    ScContextError,
    build_sc_context,
    build_sc_context_from_config,
    normalize_sc,
)
from ask_ntsa.config import AskDeployConfig  # noqa: E402

SAMPLE_HEADER = {
    "DOCNO": "SC99",
    "TYPE": "Q",
    "CUSTNAME": "CS000001",
    "CDES": "Example customer",
    "DETAILS": "Printer jam",
    "CALLSTATUSCODE": "7",
}

SAMPLE_CUSTOMER = {
    "CUSTNAME": "CS000001",
    "CUSTDES": "Example customer",
    "EMAIL": "support@example.invalid",
}

DEPLOY_WEB_CONFIG = """<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="AskMedatechODataUrl" value="https://odata.test.invalid/odata/Priority/"/>
    <add key="AskMedatechUsername" value="ci_user"/>
    <add key="AskMedatechPassword" value="ci_secret_password"/>
    <add key="AskCursorModel" value="test-model"/>
  </appSettings>
</configuration>
"""


def _config() -> AskDeployConfig:
    return AskDeployConfig(
        medatech_odata_url="https://odata.test.invalid/odata/Priority/",
        medatech_username="ci_user",
        medatech_password="ci_secret_password",
        cursor_model="test-model",
    )


def _fixture_fetcher():
    def fetch(url: str, headers: dict[str, str]) -> bytes:
        assert "Authorization" in headers
        assert "ci_secret_password" not in headers["Authorization"]
        if "DOCUMENTS_Q?$filter=" in url and "$select=" in url:
            return json.dumps({"value": [SAMPLE_HEADER]}).encode()
        if "CUSTOMERS?$filter=" in url:
            return json.dumps({"value": [SAMPLE_CUSTOMER]}).encode()
        if "INTERNALDIALOGTEXT_SUBFORM" in url:
            return json.dumps({"TEXT": "<p>Internal <b>note</b></p>"}).encode()
        if "EXTERNALDIALOGTEXT_SUBFORM" in url:
            return json.dumps({"TEXT": "<p>Customer sees this</p>"}).encode()
        if "EXTFILES_SUBFORM" in url:
            return json.dumps(
                {
                    "value": [
                        {
                            "EXTFILENUM": 1,
                            "EXTFILENAME": "../../system/mail/invoice.pdf",
                            "SUFFIX": "pdf",
                            "EXTFILEDES": "invoice.pdf",
                        }
                    ]
                }
            ).encode()
        raise AssertionError(f"unexpected OData URL {url}")

    return fetch


def test_fr871_missing_config_fails_closed():
    with tempfile.TemporaryDirectory() as tmp:
        missing = Path(tmp) / "web.config"
        with pytest.raises(AskConfigError, match="missing"):
            load_ask_config(missing)


def test_fr871_fixture_returns_structured_context():
    client = ODataClient(_config().medatech_odata_url, "ci_user", "ci_secret_password", fetcher=_fixture_fetcher())
    ctx = build_sc_context("99", _config(), client=client)
    assert ctx["ok"] is True
    assert ctx["sc"] == "SC99"
    assert ctx["header"]["DOCNO"] == "SC99"
    assert ctx["customer"]["CUSTNAME"] == "CS000001"
    assert ctx["odata_user"] == "ci_user"
    assert "ci_secret_password" not in json.dumps(ctx)


def test_fr871_config_reader_from_deploy_file():
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / "web.config"
        path.write_text(DEPLOY_WEB_CONFIG, encoding="utf-8")
        cfg = load_ask_config(path)
        client = ODataClient(
            cfg.medatech_odata_url,
            cfg.medatech_username,
            cfg.medatech_password,
            fetcher=_fixture_fetcher(),
        )
        ctx = build_sc_context("SC99", cfg, client=client)
        assert ctx["sc"] == "SC99"
        assert ctx["header"]["DETAILS"] == "Printer jam"


def test_fr872_attachments_metadata_only():
    client = ODataClient(_config().medatech_odata_url, "ci_user", "x", fetcher=_fixture_fetcher())
    ctx = build_sc_context("SC99", _config(), client=client)
    assert len(ctx["attachments"]) == 1
    att = ctx["attachments"][0]
    assert att["EXTFILENAME"] == "../../system/mail/invoice.pdf"
    assert att["EXTFILEDES"] == "invoice.pdf"


def test_fr873_internal_and_customer_text_keys():
    client = ODataClient(_config().medatech_odata_url, "ci_user", "x", fetcher=_fixture_fetcher())
    ctx = build_sc_context("SC99", _config(), client=client)
    assert "internal_text" in ctx
    assert "customer_text" in ctx
    assert ctx["internal_text"] == "Internal note"
    assert ctx["customer_text"] == "Customer sees this"


def test_fr873_redaction_tests():
    sample = {"password": "sekret", "nested": {"AskMedatechPassword": "x"}, "note": "ok"}
    red = redact_mapping(sample)
    assert red["password"] == "<redacted>"
    assert red["nested"]["AskMedatechPassword"] == "<redacted>"
    assert red["note"] == "ok"
    assert "Basic <redacted>" in redact_for_log("Authorization: Basic YWJjMTIz")


def test_normalize_sc_requires_digits():
    assert normalize_sc(" sc42 ") == "SC42"
    with pytest.raises(ScContextError):
        normalize_sc("")


def test_sc_not_found():
    def empty(_url: str, _headers: dict[str, str]) -> bytes:
        return json.dumps({"value": []}).encode()

    client = ODataClient(_config().medatech_odata_url, "u", "p", fetcher=empty)
    with pytest.raises(ScContextError, match="not found"):
        build_sc_context("SC404", _config(), client=client)