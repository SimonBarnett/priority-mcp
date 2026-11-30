"""FR #845: priority-web-sdk exact pin + bobiverse vendor procedure doc."""
from __future__ import annotations

import json
import re
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
WCF_PKG = REPO / "v2" / "apps" / "priority-saas-wcf"
DOC = REPO / "docs" / "wcf-cli-vendor-bobiverse.md"

EXACT_SEMVER = re.compile(r"^\d+\.\d+\.\d+$")


def _read_json(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8"))


def test_fr845_vendor_doc_exists():
    text = DOC.read_text(encoding="utf-8")
    assert "airc/priority-worker" in text
    assert "priority-web-sdk" in text
    assert "wcf-cli-vendor-bobiverse.md" in text
    assert "#10026" in text
    assert "tag" in text.lower()


def test_fr845_package_json_pins_exact_priority_web_sdk():
    pj = _read_json(WCF_PKG / "package.json")
    ver = (pj.get("dependencies") or {}).get("priority-web-sdk")
    assert isinstance(ver, str), "priority-web-sdk dependency missing"
    assert EXACT_SEMVER.match(ver), f"priority-web-sdk must be exact semver, got {ver!r}"
    assert not ver.startswith(("^", "~", ">", "<", "="))


def test_fr845_package_lock_matches_package_json_pin():
    pj = _read_json(WCF_PKG / "package.json")
    lock = _read_json(WCF_PKG / "package-lock.json")
    want = pj["dependencies"]["priority-web-sdk"]
    root_dep = (lock.get("packages") or {}).get("", {}).get("dependencies", {})
    assert root_dep.get("priority-web-sdk") == want
    sdk = lock["packages"].get("node_modules/priority-web-sdk") or {}
    assert sdk.get("version") == want