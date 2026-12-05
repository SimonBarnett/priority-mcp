"""FR #878: Priority SDK doc search allowlist — https://prioritysoftware.github.io/ only."""
from __future__ import annotations

from urllib.parse import urlparse

PRIORITY_SDK_DOCS_ORIGIN = "https://prioritysoftware.github.io"


class SdkSearchUrlError(ValueError):
    """Raised when a search URL targets a disallowed host."""


def _normalized_origin(url: str) -> str:
    parsed = urlparse(url.strip())
    if parsed.scheme not in ("http", "https") or not parsed.netloc:
        raise SdkSearchUrlError(f"invalid SDK search URL: {url!r}")
    return f"{parsed.scheme}://{parsed.netloc}".rstrip("/")


def assert_sdk_search_url(url: str) -> str:
    origin = _normalized_origin(url)
    if origin != PRIORITY_SDK_DOCS_ORIGIN:
        raise SdkSearchUrlError(
            f"SDK search origin must be {PRIORITY_SDK_DOCS_ORIGIN}; got {origin}"
        )
    return url


def priority_sdk_search_url(path: str = "/") -> str:
    path = path if path.startswith("/") else f"/{path}"
    return f"{PRIORITY_SDK_DOCS_ORIGIN}{path}"