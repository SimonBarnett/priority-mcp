"""POST /v1/sc — accept SC; refuse empty."""
from __future__ import annotations

import json
from typing import Any
from urllib.parse import parse_qs


def _normalize_sc(value: Any) -> str | None:
    if value is None:
        return None
    if isinstance(value, (int, float)):
        text = str(int(value)) if isinstance(value, float) and value.is_integer() else str(value)
    else:
        text = str(value).strip()
    return text or None


def extract_sc_from_json(body: bytes) -> str | None:
    if not body:
        return None
    try:
        payload = json.loads(body.decode("utf-8"))
    except (json.JSONDecodeError, UnicodeDecodeError):
        return None
    if not isinstance(payload, dict):
        return None
    for key in ("sc", "SC", "serviceCall", "service_call"):
        if key in payload:
            return _normalize_sc(payload.get(key))
    return None


def extract_sc_from_query(query: str) -> str | None:
    if not query:
        return None
    if query.startswith("?"):
        query = query[1:]
    params = parse_qs(query, keep_blank_values=False)
    for key in ("sc", "SC"):
        if key in params and params[key]:
            return _normalize_sc(params[key][0])
    return None


def handle_post_v1_sc(*, body: bytes, query: str = "") -> tuple[int, dict[str, Any]]:
    sc = extract_sc_from_json(body) or extract_sc_from_query(query)
    if not sc:
        return 400, {
            "ok": False,
            "error": "sc_required",
            "message": "POST /v1/sc requires a non-empty SC in JSON body or query.",
        }
    return 202, {
        "ok": True,
        "sc": sc,
        "status": "accepted",
    }


def handle_health() -> tuple[int, dict[str, Any]]:
    return 200, {"ok": True, "service": "ask.ntsa.uk", "route": "/health"}