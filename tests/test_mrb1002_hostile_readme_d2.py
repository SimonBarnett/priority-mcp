"""MRB #1002: keep-both fold — README documents D2 Cursor Cloud beside D1 on ask/README."""
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
README = (REPO / "ask" / "README.md").read_text(encoding="utf-8")


def test_mrb1002_readme_covers_d1_and_d2_sections():
    assert "D0 + D1 + D2" in README
    assert "python -m ask_ntsa.build_context" in README
    assert "python -m ask_ntsa.run_cursor_job" in README
    assert "cursor-cloud-d2.md" in README