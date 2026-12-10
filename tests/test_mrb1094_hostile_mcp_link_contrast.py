"""MRB #1094: MCP catalog nav contrast + GitHub mark on bob.ntsa.uk fleet shell."""
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
CSS = (REPO / "v2" / "apps" / "mcp-catalog" / "app" / "globals.css").read_text(encoding="utf-8")
FRAME = (REPO / "v2" / "apps" / "mcp-catalog" / "components" / "SiteFrame.tsx").read_text(
    encoding="utf-8"
)


def test_mrb1094_pre_blocks_use_ink_on_light_background():
    assert "color: var(--ink); background: #f4f6f8" in CSS


def test_mrb1094_dark_header_nav_hover_stays_light():
    assert ".nav a:hover, .nav a[aria-current=\"page\"]" in CSS
    assert "color: #fff" in CSS
    assert ".hero-panel a:hover { color: #fff; }" in CSS


def test_mrb1094_github_mark_not_text_label():
    assert 'className="git-mark"' in FRAME
    assert "github-mark.png" in FRAME
    assert 'aria-label="Git repository"' in FRAME
    assert ">GitHub</a>" not in FRAME