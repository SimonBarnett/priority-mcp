"""FR #878: Priority SDK docs search origin allowlist."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.sdk_search import (  # noqa: E402
    PRIORITY_SDK_DOCS_ORIGIN,
    SdkSearchUrlError,
    assert_sdk_search_url,
    priority_sdk_search_url,
)


def test_fr878_allowlist_accepts_priority_sdk_docs():
    url = assert_sdk_search_url("https://prioritysoftware.github.io/odata/latest/")
    assert url.startswith(PRIORITY_SDK_DOCS_ORIGIN)


def test_fr878_rejects_other_hosts():
    with pytest.raises(SdkSearchUrlError):
        assert_sdk_search_url("https://example.invalid/docs")
    with pytest.raises(SdkSearchUrlError):
        assert_sdk_search_url("https://prioritysoftware.github.io.evil.com/")


def test_fr878_build_path():
    assert priority_sdk_search_url("mcp/setup/") == (
        "https://prioritysoftware.github.io/mcp/setup/"
    )


def test_fr878_cli_refuses_foreign_host():
    proc = subprocess.run(
        [
            sys.executable,
            "-m",
            "ask_ntsa.sdk_search",
            "--url",
            "https://evil.example/sdk",
        ],
        cwd=ASK,
        capture_output=True,
        text=True,
        check=False,
    )
    assert proc.returncode == 2
    assert "evil.example" in proc.stderr or "origin must be" in proc.stderr