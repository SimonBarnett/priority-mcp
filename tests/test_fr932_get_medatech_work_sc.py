"""FR #932: agent reads one service call via Get-MedatechWork.ps1; no WBS on SC."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "Get-MedatechWork.ps1"
AGENT = ROOT / "launcher" / "agent-rules.md"
DOC = ROOT / "docs" / "medatech-work.md"


def _script_text() -> str:
    return SCRIPT.read_text(encoding="utf-8")


def test_fr932_script_exists():
    assert SCRIPT.is_file()


def test_fr932_sc_branch_does_not_set_wbs():
    text = _script_text()
    sc_start = text.index("'SC' {")
    so_start = text.index("'SO' {")
    sc_block = text[sc_start:so_start]
    assert "ZEMG_WBS" not in sc_block
    assert "$wbs = $work.ZEMG_WBS" not in sc_block


def test_fr932_sc_not_found_exit_3():
    text = _script_text()
    assert "Service call $Id was not found" in text
    sc_start = text.index("'SC' {")
    so_start = text.index("'SO' {")
    sc_block = text[sc_start:so_start]
    assert "exit 3" in sc_block


def test_fr932_stdout_json_shape_sc():
    text = _script_text()
    assert "kind               = $kind" in text
    assert "priority_project   = " in text
    assert "wbs                = $wbs" in text
    # SC row select must not pull ZEMG_WBS (WBS is SO-only)
    assert "callSelect" in text
    call_select_line = next(l for l in text.splitlines() if "callSelect" in l and "=" in l)
    assert "ZEMG_WBS" not in call_select_line


def test_fr932_agent_rules_document_sc_step():
    rules = AGENT.read_text(encoding="utf-8")
    assert "Get-MedatechWork.ps1" in rules
    assert "SC<digits>" in rules or "-Id SC" in rules
    assert "wbs" in rules.lower()
    assert "null" in rules.lower()


def test_fr932_medatech_doc_agent_step():
    doc = DOC.read_text(encoding="utf-8")
    assert "FR #932" in doc
    assert "Get-MedatechWork.ps1" in doc
    assert "wbs" in doc.lower()