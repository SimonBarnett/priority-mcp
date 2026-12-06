"""FR #998: POST /v1/sc refuses JSON array/object sc values (D1 sc_route)."""
from __future__ import annotations

import json
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.sc_route import handle_post_v1_sc  # noqa: E402


def test_fr998_json_sc_array_rejected():
    body = json.dumps({"sc": []}).encode()
    status, payload = handle_post_v1_sc(body=body, query="")
    assert status == 400
    assert payload["ok"] is False
    assert payload["error"] == "sc_invalid"


def test_fr998_json_sc_object_rejected():
    body = json.dumps({"sc": {"id": "SC99"}}).encode()
    status, payload = handle_post_v1_sc(body=body, query="")
    assert status == 400
    assert payload["error"] == "sc_invalid"


def test_fr998_service_call_alias_array_rejected():
    body = json.dumps({"serviceCall": ["SC1"]}).encode()
    status, payload = handle_post_v1_sc(body=body, query="")
    assert status == 400
    assert payload["error"] == "sc_invalid"


def test_fr998_string_sc_still_accepted():
    body = json.dumps({"sc": "SC42"}).encode()
    status, payload = handle_post_v1_sc(body=body, query="")
    assert status == 202
    assert payload["sc"] == "SC42"