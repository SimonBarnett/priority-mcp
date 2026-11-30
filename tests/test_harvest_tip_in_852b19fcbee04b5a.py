"""Harvest tip in_852b19fcbee04b5a: SDK pin + bobiverse vendor doc pointer."""
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1] / ".grok" / "skills" / "harvest-agent-skills" / "SKILL.md"
TIP = "harvest-tip:intake-in_852b19fcbee04b5a"
BULLET = (
    "Pin priority-web-sdk exact semver in package.json; bobiverse vendors from "
    "tagged priority-mcp SHA per docs/wcf-cli-vendor-bobiverse.md"
)


def test_harvest_tip_marker_and_bullet():
    text = SKILL.read_text(encoding="utf-8")
    assert TIP in text
    assert BULLET in text
    assert text.count(BULLET) == 1
    assert text.index(TIP) < text.index("<!-- harvest-lessons-eof -->")
    assert text.index(BULLET) < text.index("<!-- harvest-lessons-eof -->")