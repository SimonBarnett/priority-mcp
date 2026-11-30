"""Harvest tip in_5c4c43867377476f: procSmokeReply stdout whitelist."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_5c4c43867377476f"
BULLET = (
    "procSmokeReply whitelist keeps walkSteps off agent stdout; dump files hold full walk"
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    eof = text.index("<!-- harvest-lessons-eof -->")
    assert text.index(TIP) < eof
    assert text.index(BULLET) < eof