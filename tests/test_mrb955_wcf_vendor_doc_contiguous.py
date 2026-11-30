"""MRB #955 hostile pin: vendor doc retag rule stays contiguous (FR #845)."""
from pathlib import Path

DOC = Path(__file__).resolve().parents[1] / "docs" / "wcf-cli-vendor-bobiverse.md"

RETAG_LINE = "Do not retag an old commit after the pin moves forward."


def test_mrb955_vendor_doc_retag_warning_contiguous():
    text = DOC.read_text(encoding="utf-8")
    assert RETAG_LINE in text