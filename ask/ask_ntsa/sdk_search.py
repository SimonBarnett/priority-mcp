"""FR #878: Priority SDK doc search allowlist — https://prioritysoftware.github.io/ only."""
from __future__ import annotations

from urllib.parse import urlparse

PRIORITY_SDK_DOCS_ORIGIN = "https://prioritysoftware.github.io"


class SdkSearchUrlError(ValueError):
    """Raised when a search URL targets a disallowed host."""


def _normalized_origin(url: str) -> str:
    try:
        parsed = urlparse(url.strip())
    except ValueError as exc:
        raise SdkSearchUrlError("invalid SDK search URL") from exc
    if parsed.scheme not in ("http", "https") or not parsed.netloc:
        raise SdkSearchUrlError("invalid SDK search URL")
    host = parsed.hostname or parsed.netloc.split("@")[-1]
    if not host:
        raise SdkSearchUrlError("invalid SDK search URL")
    return f"{parsed.scheme}://{host}".rstrip("/")


def assert_sdk_search_url(url: str) -> str:
    origin = _normalized_origin(url)
    if origin != PRIORITY_SDK_DOCS_ORIGIN:
        raise SdkSearchUrlError(
            f"SDK search origin must be {PRIORITY_SDK_DOCS_ORIGIN}; disallowed origin"
        )
    return url.strip()


def priority_sdk_search_url(path: str = "/") -> str:
    path = path if path.startswith("/") else f"/{path}"
    return f"{PRIORITY_SDK_DOCS_ORIGIN}{path}"