"""Harvest tip in_ens_1c26cdabbd1a: retarget HostedMcpUrl with PRI-03 evidence doc."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_ens_1c26cdabbd1a"
BULLET = (
    "When retargeting HostedMcpUrl, update docs/pri-03-mcp-ntsa-evidence.md "
    "in the same PR or FR743 config test fails before live smoke."
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    assert text.index(TIP) < text.index("<!-- harvest-lessons-eof -->")
    assert text.index(BULLET) < text.index("<!-- harvest-lessons-eof -->")