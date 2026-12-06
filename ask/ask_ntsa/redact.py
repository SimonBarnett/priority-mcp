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
_INLINE_SECRET_RE = re.compile(
    r"(?i)((?:password|passwd|secret|token|apikey|api_key)\s*[:=]\s*)[A-Za-z0-9/+_.-]{8,}"
)


def _redact_secret_text(text: str) -> str:
    if "REPLACE_AT_DEPLOY" in text:
        return "<redacted>"
    text = _BASIC_AUTH_RE.sub("Basic <redacted>", text)
    return _INLINE_SECRET_RE.sub(r"\1<redacted>", text)


def redact_value(value: Any) -> Any:
    if value is None:
        return value
    if isinstance(value, str):
        return _redact_secret_text(value)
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