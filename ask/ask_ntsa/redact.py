"""Redact secrets from ask.ntsa.uk context and log payloads."""
from __future__ import annotations

import re
from typing import Any

SECRET_KEYS = frozenset(
    {
        "password",
        "askmedatechpassword",
        "authorization",
        "access_token",
        "refresh_token",
        "token",
        "secret",
    }
)


def _is_secret_key(key: str) -> bool:
    low = str(key).lower()
    if low in SECRET_KEYS:
        return True
    return "password" in low or low in {"askmedatechusername"}

_BASIC_AUTH_RE = re.compile(r"Basic\s+[A-Za-z0-9+/=]+", re.IGNORECASE)


def redact_value(value: Any) -> Any:
    if value is None:
        return value
    if isinstance(value, str):
        if "REPLACE_AT_DEPLOY" in value:
            return "<redacted>"
        return _BASIC_AUTH_RE.sub("Basic <redacted>", value)
    if isinstance(value, list):
        return [redact_value(item) for item in value]
    if isinstance(value, dict):
        return redact_mapping(value)
    return value


def redact_mapping(mapping: dict[str, Any]) -> dict[str, Any]:
    out: dict[str, Any] = {}
    for key, val in mapping.items():
        if _is_secret_key(key):
            out[key] = "<redacted>"
        else:
            out[key] = redact_value(val)
    return out


def redact_for_log(text: str) -> str:
    return str(redact_value(text))