"""FR #933: agent reads one booking project via Get-MedatechWork.ps1; no WBS on PR."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "Get-MedatechWork.ps1"
AGENT = ROOT / "launcher" / "agent-rules.md"
DOC = ROOT / "docs" / "medatech-work.md"


def _script_text() -> str:
    return SCRIPT.read_text(encoding="utf-8")


def test_fr933_script_exists():
    assert SCRIPT.is_file()


def test_fr933_pr_branch_does_not_set_wbs():
    text = _script_text()
    pr_start = text.index("'PR' {")
    switch_end = text.index("if ($projectId -and", pr_start)
    pr_block = text[pr_start:switch_end]
    assert "$projectId = $Id" in pr_block
    assert "ZEMG_WBS" not in pr_block
    assert "$wbs = $work" not in pr_block


def test_fr933_project_select_no_wbs_column():
    text = _script_text()
    project_line = next(l for l in text.splitlines() if "projectSelect" in l and "=" in l)
    assert "ZEMG_WBS" not in project_line
    assert "DOCUMENTS_p" in text
    assert "TYPE eq 'p'" in text


def test_fr933_id_validation_accepts_pr():
    text = _script_text()
    assert "PR)[0-9]+$" in text.replace(" ", "")


def test_fr933_stdout_json_shape_pr():
    text = _script_text()
    assert "kind               = $kind" in text
    assert "priority_project   = " in text
    assert "wbs                = $wbs" in text
    assert "projects have no WBS" in text or "projects have no WBS column" in text


def test_fr933_agent_rules_document_pr_step():
    rules = AGENT.read_text(encoding="utf-8")
    assert "FR #933" in rules
    assert "Get-MedatechWork.ps1" in rules
    assert "PR<digits>" in rules or "-Id PR" in rules
    assert "wbs" in rules.lower()
    assert "null" in rules.lower()


def test_fr933_medatech_doc_agent_step():
    doc = DOC.read_text(encoding="utf-8")
    assert "FR #933" in doc
    assert "Get-MedatechWork.ps1" in doc
    assert "PR" in doc
    assert "wbs" in doc.lower()