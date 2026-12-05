"""Harvest tip in_ens_abd844f3a1ff: Priority form-load lesson before eof marker."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_ens_abd844f3a1ff"
BULLET = (
    "Priority form-load SQL rejects SELECT table.* and indented statements."
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    eof = text.index("<!-- harvest-lessons-eof -->")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    assert text.index(TIP) < eof
    assert text.index(BULLET) < eof
    assert text[eof:].strip() == "<!-- harvest-lessons-eof -->"