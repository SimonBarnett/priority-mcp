"""FR #875: Cursor Cloud context bundle from D1 JSON (strip secrets; CI-safe)."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
ASK_NTSA = ASK / "ask_ntsa"

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.context_bundle import (  # noqa: E402
    SECRET_CONTEXT_KEYS,
    build_cursor_context_bundle,
    strip_secret_keys,
)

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

FORBIDDEN_IN_BUNDLE = (
    "ci_secret_password",
    "ci_user",
    "odata_user",
    "AskMedatechPassword",
)


def test_fr875_bundle_shape_and_kind():
    bundle = build_cursor_context_bundle(SAMPLE_D1)
    assert bundle["kind"] == "ask.ntsa.uk/cursor-context"
    assert bundle["sc"] == "SC99"
    assert "instructions" in bundle
    assert bundle["context"]["header"]["DOCNO"] == "SC99"


def test_fr875_strips_secret_keys_from_bundle():
    bundle = build_cursor_context_bundle(SAMPLE_D1)
    blob = json.dumps(bundle)
    for needle in FORBIDDEN_IN_BUNDLE:
        assert needle not in blob, f"secret marker {needle!r} leaked into bundle"
    assert "odata_user" not in bundle["context"]


def test_fr875_strip_secret_keys_helper():
    sample = dict(SAMPLE_D1)
    sample["password"] = "sekret"
    sample["authorization"] = "Bearer token"
    stripped = strip_secret_keys(sample)
    for key in SECRET_CONTEXT_KEYS:
        assert key not in stripped
    assert stripped["header"]["DOCNO"] == "SC99"


def test_fr875_redacts_nested_password_like_keys():
    d1 = dict(SAMPLE_D1)
    d1["header"] = {"DOCNO": "SC99", "AskMedatechPassword": "nested-secret"}
    bundle = build_cursor_context_bundle(d1)
    assert bundle["context"]["header"]["AskMedatechPassword"] == "<redacted>"
    assert "nested-secret" not in json.dumps(bundle)


def test_fr875_scrubs_inline_secrets_in_internal_text():
    d1 = dict(SAMPLE_D1)
    d1["internal_text"] = "Reset OData password=SuperSecret12345 for user."
    bundle = build_cursor_context_bundle(d1)
    text = bundle["context"]["internal_text"]
    assert "SuperSecret12345" not in text
    assert "<redacted>" in text
    assert "password=" in text


def test_fr875_requires_ok_context():
    bad = dict(SAMPLE_D1)
    bad["ok"] = False
    with pytest.raises(ValueError, match="ok"):
        build_cursor_context_bundle(bad)


def test_fr875_requires_sc():
    bad = dict(SAMPLE_D1)
    bad["sc"] = ""
    with pytest.raises(ValueError, match="sc"):
        build_cursor_context_bundle(bad)


def test_fr875_no_secret_key_names_in_production_module():
    text = (ASK_NTSA / "context_bundle.py").read_text(encoding="utf-8")
    assert "ci_secret_password" not in text
    assert "REPLACE_AT_DEPLOY" not in text


SECRET_KEY_PATTERN = re.compile(
    r'"(?:password|access_token|authorization|AskMedatechPassword)"\s*:\s*"(?!<redacted)[^"]{3,}"',
    re.IGNORECASE,
)


def test_fr875_bundle_json_has_no_literal_secret_values():
    bundle = build_cursor_context_bundle(SAMPLE_D1)
    blob = json.dumps(bundle)
    assert SECRET_KEY_PATTERN.search(blob) is None