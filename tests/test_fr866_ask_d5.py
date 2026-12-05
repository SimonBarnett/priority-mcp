"""FR #866 digest D5: per-iteration harvest (children #884–#885)."""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.intake_client import (  # noqa: E402
    IntakeClientError,
    build_intake_payload,
    contains_secret_text,
    post_intake_payload,
)
from ask_ntsa.sc_harvest import (  # noqa: E402
    ASK_HARVEST_SKILL_BOOK,
    build_sc_harvest_payload,
    complete_sc_iteration_harvest,
    post_sc_harvest,
)


def test_fr884_hook_skips_without_playbook():
    result = complete_sc_iteration_harvest("SC44", learned_playbook=False)
    assert result["ok"] is True
    assert result["harvest"]["skipped"] is True
    assert result["harvest"]["reason"] == "no_playbook_learned"


def test_fr884_dry_run_invokes_learning_path():
    captured: list[tuple[str, dict[str, str], bytes | None]] = []

    def fetcher(url: str, headers: dict[str, str], body: bytes | None) -> tuple[int, bytes]:
        captured.append((url, headers, body))
        return 200, b'{"intake_id":1}'

    result = complete_sc_iteration_harvest(
        "44",
        learned_playbook=True,
        summary="Documented TTS restart",
        lesson="Restart TTS after logon failure",
        iteration_id="iter-1",
        dry_run=True,
        fetcher=fetcher,
    )
    assert result["ok"] is True
    assert result["harvest"]["dry_run"] is True
    assert result["harvest"]["repo"] == "SimonBarnett/priority-mcp"
    assert captured == []


def test_fr884_payload_product_repo_and_skill_book():
    payload = build_sc_harvest_payload(
        "SC77",
        summary="OData limit for Power BI",
        lesson="Raise API record retrieval constant",
        iteration_id="iter-abc",
    )
    assert payload["kind"] == "harvest"
    assert payload["repo"] == "SimonBarnett/priority-mcp"
    assert payload["source"]["skill_book"] == ASK_HARVEST_SKILL_BOOK
    assert "SC77" in payload["body"]
    assert "iter-abc" in payload["body"]


class IntakeRecorder:
    def __init__(self) -> None:
        self.calls: list[bytes] = []

    def __call__(
        self,
        url: str,
        headers: dict[str, str],
        body: bytes | None,
    ) -> tuple[int, bytes]:
        assert body is not None
        self.calls.append(body)
        return 200, json.dumps({"intake_id": 42}).encode()


def test_fr884_mock_post_on_learning_path():
    recorder = IntakeRecorder()
    result = post_sc_harvest(
        "SC88",
        summary="Harvest smoke",
        lesson="line",
        fetcher=recorder,
    )
    assert result["ok"] is True
    assert result["posted"] is True
    assert len(recorder.calls) == 1
    posted = json.loads(recorder.calls[0].decode())
    assert posted["kind"] == "harvest"
    assert posted["repo"] == "SimonBarnett/priority-mcp"


def test_fr884_refuses_secrets():
    with pytest.raises(IntakeClientError, match="secret"):
        build_intake_payload(
            kind="harvest",
            repo="SimonBarnett/priority-mcp",
            title="bad",
            body="password=supersecret123",
            agent="test",
        )


def test_fr884_secret_scanner():
    assert contains_secret_text("password=abcd1234")
    assert not contains_secret_text("no secrets here")


def test_fr884_network_failure_queues(monkeypatch, tmp_path):
    def boom(url: str, headers: dict[str, str], body: bytes | None) -> tuple[int, bytes]:
        raise OSError("offline")

    payload = build_sc_harvest_payload("SC1", summary="offline test")
    result = post_intake_payload(
        payload,
        dry_run=False,
        fetcher=boom,
        outbox_dirs=[tmp_path],
    )
    assert result["ok"] is False
    assert result["queued"] is True
    assert list(tmp_path.glob("harvest-*.json"))


def test_fr885_readme_cast_iron_harvest_every_iteration():
    readme = (ASK / "README.md").read_text(encoding="utf-8")
    lower = readme.lower()
    assert "harvest every ask iteration" in lower
    assert "harvest-priority-skills" in readme
    assert "cast iron" in lower


def test_fr885_sc_harvest_doc_links_skill():
    doc = (REPO / "docs" / "ask" / "sc-harvest.md").read_text(encoding="utf-8")
    assert "harvest every ask iteration" in doc.lower()
    assert "harvest-priority-skills" in doc
    assert "complete_iteration" in doc