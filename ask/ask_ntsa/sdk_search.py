"""FR #878: Priority SDK doc search allowlist — https://prioritysoftware.github.io/ only."""
from __future__ import annotations

import argparse
import json
import sys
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


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Allowlist-gated Priority SDK documentation URLs (FR #878)."
    )
    parser.add_argument(
        "--url",
        help="Validate an absolute URL before fetch (must be prioritysoftware.github.io).",
    )
    parser.add_argument(
        "--path",
        default="/",
        help="Build an allowed URL for this site path (default /).",
    )
    args = parser.parse_args(argv)

    if args.url:
        try:
            allowed = assert_sdk_search_url(args.url)
        except SdkSearchUrlError as exc:
            print(str(exc), file=sys.stderr)
            return 2
        sys.stdout.write(json.dumps({"ok": True, "url": allowed}) + "\n")
        return 0

    built = priority_sdk_search_url(args.path)
    sys.stdout.write(json.dumps({"ok": True, "url": built}) + "\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())