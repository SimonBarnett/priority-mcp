"""FR #858: agent playbook on thin WCF CLI ok:false — file FR; no SOAP hand-walk."""
from __future__ import annotations

import re
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]

SKILL = REPO / ".grok" / "skills" / "priority-saas-wcf" / "SKILL.md"
CATALOG_SKILL = REPO / "v2" / "apps" / "mcp-catalog" / "catalog" / "priority-saas-wcf" / "SKILL.md"
CONTRACT = REPO / "docs" / "wcf-cli-verb-contract.md"
AGENTS = REPO / "AGENTS.md"
WCF_SUPPORT = REPO / "launcher" / "WcfSupport.cs"

PLAYBOOK_MARK = re.compile(r"FR\s*#858|ok:\s*false", re.I)
FORBID_SOAP = re.compile(
    r"(do\s+not|never|refuse).{0,80}(hand-?walk|invent).{0,80}(SOAP|WCF\s+envelope)",
    re.I | re.S,
)
FILE_FR = re.compile(
    r"(file|Report-FomprepIntakeIssue|intake).{0,120}(FR|issue).{0,80}priority-mcp",
    re.I | re.S,
)


def _must_exist(path: Path) -> str:
    assert path.is_file(), f"missing pin path: {path.relative_to(REPO)}"
    return path.read_text(encoding="utf-8")


def test_fr858_skill_and_catalog_playbook_pins():
    for path in (SKILL, CATALOG_SKILL):
        text = _must_exist(path)
        assert PLAYBOOK_MARK.search(text), f"{path.name} must cite FR #858 or ok:false playbook"
        assert FORBID_SOAP.search(text), f"{path.name} must forbid SOAP hand-walk"
        assert FILE_FR.search(text), f"{path.name} must say file FR to priority-mcp on CLI fail"


def test_fr858_contract_and_agents_cast_iron():
    contract = _must_exist(CONTRACT)
    agents = _must_exist(AGENTS)
    assert "FR #858" in contract
    assert FORBID_SOAP.search(contract)
    assert FILE_FR.search(contract)
    assert "FR #858" in agents or PLAYBOOK_MARK.search(agents)
    assert FORBID_SOAP.search(agents)


def test_fr858_launcher_wcf_section_playbook():
    src = _must_exist(WCF_SUPPORT)
    assert "FR #858" in src
    assert "hand-walk" in src.lower() or "hand walk" in src.lower()
    assert "ok: false" in src or "ok:false" in src.replace(" ", "")