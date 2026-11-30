"""Harvest tip in_537e245ac0d747bc: dictionary stub create verb."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_537e245ac0d747bc"
BULLET = (
    "Dictionary stub create = stub create --type form|procedure|report|interface "
    "on generator catalog form via formInsertRow; Z-prefix enforced before login"
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    eof = text.index("<!-- harvest-lessons-eof -->")
    assert text.index(TIP) < eof
    assert text.index(BULLET) < eof