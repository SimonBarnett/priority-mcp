"""FR #1217: sales order contact email via Get-MedatechOrderContact.ps1."""

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "Get-MedatechOrderContact.ps1"
SKILL = ROOT / ".grok" / "skills" / "priority-medatech-work" / "SKILL.md"


def _script_text() -> str:
    return SCRIPT.read_text(encoding="utf-8")


def test_fr1217_script_exists():
    assert SCRIPT.is_file()


def test_fr1217_so_id_only():
    text = _script_text()
    assert "^SO[0-9]+$" in text.replace(" ", "")
    assert "PHONEBOOK" in text
    assert "CUSTPERSONNEL_SUBFORM" in text
    assert "ConvertTo-ODataString" in text
    assert "CE/Priority/Medatech" in text
    assert "Password" not in text or "never printed" in text.lower()


def test_fr1217_skill_mentions_contact_tool():
    skill = SKILL.read_text(encoding="utf-8")
    assert "Get-MedatechOrderContact.ps1" in skill