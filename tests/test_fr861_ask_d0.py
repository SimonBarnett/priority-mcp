"""FR #861 digest D0: SC route, web.config.example, Cloudflare pin, activation docs."""
from __future__ import annotations

import json
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
ASK_NTSA = ASK / "ask_ntsa"
sys_path_inserted = False


def _ensure_ask_import():
    global sys_path_inserted
    import sys

    if str(ASK) not in sys.path:
        sys.path.insert(0, str(ASK))
        sys_path_inserted = True


_ensure_ask_import()
from ask_ntsa.config import AskConfigError, load_ask_config  # noqa: E402
from ask_ntsa.sc_route import handle_post_v1_sc  # noqa: E402


def test_fr867_empty_sc_refused():
    status, payload = handle_post_v1_sc(body=b"{}", query="")
    assert status == 400
    assert payload["ok"] is False
    assert payload["error"] == "sc_required"


def test_fr867_valid_sc_accepted_json():
    body = json.dumps({"sc": " SC99 "}).encode()
    status, payload = handle_post_v1_sc(body=body, query="")
    assert status == 202
    assert payload == {"ok": True, "sc": "SC99", "status": "accepted"}


def test_fr867_valid_sc_accepted_query():
    status, payload = handle_post_v1_sc(body=b"", query="sc=8001")
    assert status == 202
    assert payload["sc"] == "8001"


def test_fr869_web_config_example_present():
    example = ASK / "web.config.example"
    assert example.is_file()
    root = ET.parse(example).getroot()
    keys = {n.attrib["key"] for n in root.findall(".//appSettings/add")}
    assert "AskMedatechODataUrl" in keys
    assert "AskCursorModel" in keys
    gitignore = (ASK / ".gitignore").read_text(encoding="utf-8")
    assert "web.config" in gitignore


def test_fr869_config_reader_fails_without_real_deploy_file():
    with tempfile.TemporaryDirectory() as tmp:
        missing = Path(tmp) / "web.config"
        with pytest.raises(AskConfigError, match="missing"):
            load_ask_config(missing)


def test_fr869_config_reader_fails_on_placeholder_example():
    with pytest.raises(AskConfigError, match="placeholder"):
        load_ask_config(ASK / "web.config.example")


def test_fr868_cloudflare_edge_pins():
    edge_readme = (ASK / "edge" / "README.md").read_text(encoding="utf-8")
    worker = (ASK / "edge" / "worker.mjs").read_text(encoding="utf-8")
    cf_doc = (REPO / "docs" / "ask" / "cloudflare-edge.md").read_text(encoding="utf-8")
    assert "ask.ntsa.uk" in edge_readme
    assert "CNAME" in edge_readme
    assert "ask.ntsa.uk" in worker
    assert "Cloudflare" in cf_doc


def test_fr870_activation_doc_and_readme_link():
    act = (REPO / "docs" / "ask" / "priority-direct-activation.md").read_text(encoding="utf-8")
    assert "POST https://ask.ntsa.uk/v1/sc" in act
    assert '"sc"' in act or "`sc`" in act
    root_readme = (REPO / "README.md").read_text(encoding="utf-8")
    assert "ask/" in root_readme or "ask.ntsa.uk" in root_readme