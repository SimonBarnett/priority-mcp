"""MRB #990: harvest-lessons-eof must be the last lesson block (no bullets after)."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
WINBI = "GENERALLOAD is the system load table"


def test_winbi_lesson_before_eof():
    text = SKILL.read_text(encoding="utf-8")
    eof = text.index("<!-- harvest-lessons-eof -->")
    assert WINBI in text
    assert text.index(WINBI) < eof
    assert text[eof:].strip() == "<!-- harvest-lessons-eof -->"