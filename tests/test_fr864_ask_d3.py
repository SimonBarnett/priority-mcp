"""FR #864 digest D3: SC internal comment writeback (children #880–#881)."""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.config import AskDeployConfig  # noqa: E402
from ask_ntsa.odata_client import ODataClient, ODataPatchForbidden  # noqa: E402
from ask_ntsa.sc_writeback import (  # noqa: E402
    ScWritebackError,
    assert_internal_write_path,
    build_appended_internal_text,
    contains_dedupe_key,
    dedupe_marker,
    internal_dialog_path,
    write_agent_internal_comment,
)

CONFIG = AskDeployConfig(
    medatech_odata_url="https://odata.test.invalid/odata/Priority/",
    medatech_username="ci_user",
    medatech_password="ci_secret_password",
    cursor_model="test-model",
)


class RecordingFetcher:
    def __init__(self) -> None:
        self.calls: list[tuple[str, str, str | None]] = []
        self.internal_text = "<p>Prior internal note</p>"
        self.patched_text: str | None = None

    def __call__(
        self,
        url: str,
        headers: dict[str, str],
        *,
        method: str = "GET",
        body: bytes | None = None,
    ) -> bytes:
        self.calls.append((method, url, body.decode("utf-8") if body else None))
        if method == "GET" and "INTERNALDIALOGTEXT_SUBFORM" in url:
            return json.dumps({"TEXT": self.internal_text}).encode()
        if method == "PATCH" and "INTERNALDIALOGTEXT_SUBFORM" in url:
            assert body is not None
            payload = json.loads(body.decode("utf-8"))
            self.patched_text = payload["TEXT"]
            self.internal_text = self.patched_text
            return b""
        if method == "GET":
            return json.dumps({"TEXT": ""}).encode()
        raise AssertionError(f"unexpected {method} {url}")

    def patch_urls(self) -> list[str]:
        return [url for method, url, _ in self.calls if method == "PATCH"]


def test_fr880_patch_targets_internal_subform_only():
    fetcher = RecordingFetcher()
    client = ODataClient(CONFIG.medatech_odata_url, "u", "p", fetcher=fetcher)
    result = write_agent_internal_comment(
        "SC77",
        "Try reinstalling the Outlook plugin.",
        "run-abc",
        CONFIG,
        client=client,
    )
    assert result["written"] is True
    assert result["entity"] == "INTERNALDIALOGTEXT_SUBFORM"
    patch_urls = fetcher.patch_urls()
    assert len(patch_urls) == 1
    assert "INTERNALDIALOGTEXT_SUBFORM" in patch_urls[0]
    assert "EXTERNALDIALOGTEXT_SUBFORM" not in patch_urls[0]
    assert dedupe_marker("run-abc") in (fetcher.patched_text or "")
    assert "Outlook plugin" in (fetcher.patched_text or "")


def test_fr880_forbids_customer_facing_patch_path():
    with pytest.raises(ScWritebackError, match="customer-facing"):
        assert_internal_write_path(
            "DOCUMENTS_Q(DOCNO='SC1',TYPE='Q')/EXTERNALDIALOGTEXT_SUBFORM"
        )
    client = ODataClient(CONFIG.medatech_odata_url, "u", "p", fetcher=lambda *a, **k: b"")
    with pytest.raises(ODataPatchForbidden, match="customer-facing"):
        client.patch_json(
            "DOCUMENTS_Q(DOCNO='SC1',TYPE='Q')/EXTERNALDIALOGTEXT_SUBFORM",
            {"TEXT": "nope"},
        )


def test_fr881_second_write_same_dedupe_is_no_op():
    fetcher = RecordingFetcher()
    client = ODataClient(CONFIG.medatech_odata_url, "u", "p", fetcher=fetcher)
    first = write_agent_internal_comment(
        "77",
        "First response",
        "idem-key-1",
        CONFIG,
        client=client,
    )
    assert first["written"] is True
    patch_count_after_first = len(fetcher.patch_urls())

    second = write_agent_internal_comment(
        "77",
        "Second response must not appear",
        "idem-key-1",
        CONFIG,
        client=client,
    )
    assert second["written"] is False
    assert second["skipped"] == "dedupe"
    assert len(fetcher.patch_urls()) == patch_count_after_first
    assert "Second response must not appear" not in (fetcher.internal_text or "")


def test_fr881_contains_dedupe_key_helper():
    html = build_appended_internal_text(None, "k1", "Hello")
    assert contains_dedupe_key(html, "k1")
    assert not contains_dedupe_key(html, "k2")


def test_fr881_dedupe_key_required():
    with pytest.raises(ScWritebackError, match="dedupe"):
        dedupe_marker("  ")


def test_internal_dialog_path_normalized():
    assert internal_dialog_path("SC42").startswith("DOCUMENTS_Q(")
    assert "INTERNALDIALOGTEXT_SUBFORM" in internal_dialog_path("SC42")