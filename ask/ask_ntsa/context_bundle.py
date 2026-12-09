"""FR #875: Cursor Cloud prompt/context bundle from D1 SC context JSON (no secrets)."""
from __future__ import annotations

from typing import Any

from .redact import redact_mapping

SECRET_CONTEXT_KEYS = frozenset(
    {
        "odata_user",
        "AskMedatechPassword",
        "AskMedatechUsername",
        "password",
        "authorization",
    }
)

BUNDLE_BODY_KEYS = (
    "sc",
    "header",
    "customer",
    "internal_text",
    "customer_text",
    "attachments",
)


def strip_secret_keys(mapping: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {}
    for key, val in mapping.items():
        if key in SECRET_CONTEXT_KEYS:
            continue
        out[key] = val
    return out


def build_cursor_context_bundle(d1_context: dict[str, Any]) -> dict[str, Any]:
    if not isinstance(d1_context, dict):
        raise ValueError("d1_context must be a mapping")
    if not d1_context.get("ok"):
        raise ValueError("d1_context.ok must be true")
    sc = d1_context.get("sc")
    if not sc:
        raise ValueError("d1_context.sc is required")

    body = {key: d1_context.get(key) for key in BUNDLE_BODY_KEYS}
    body = strip_secret_keys(body)
    body = redact_mapping(body)

    return {
        "kind": "ask.ntsa.uk/cursor-context",
        "sc": sc,
        "instructions": (
            "You are supporting a Medatech Priority service call. "
            "Use Priority MCP at priority-mcp.ntsa.uk, bob-sofa when available, and "
            "Priority SDK docs at https://prioritysoftware.github.io/ only. "
            "Reply with structured fix, suggestions, and clarifying questions."
        ),
        "context": body,
    }