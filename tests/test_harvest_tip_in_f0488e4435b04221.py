"""Harvest tip in_f0488e4435b04221: conflict-fix MRB when parent PR already on main."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_f0488e4435b04221"
BULLET = (
    "Conflict-fix MRB when PR already merged: re-verify origin/main, hostile-run scoped-prepare pins, "
    "board cites fix-head SHA plus parent merge on main, DONE PASS without merge gate"
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    assert text.index(TIP) < text.index("<!-- harvest-lessons-eof -->")
    assert text.index(BULLET) < text.index("<!-- harvest-lessons-eof -->")