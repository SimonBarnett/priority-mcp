"""Harvest tip in_ens_37a191f07194: OData timeout lesson landed before eof marker."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_ens_37a191f07194"
BULLET = (
    "PriorityAgent OData: PRIORITY_AGENT_ODATA_TIMEOUT_SEC + IsTimeoutFailure "
    "+ odataPrecheck retry loop"
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    assert text.index(TIP) < text.index("<!-- harvest-lessons-eof -->")
    assert text.index(BULLET) < text.index("<!-- harvest-lessons-eof -->")