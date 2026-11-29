"""MRB #940 hostile pin: agent-rules forbid a second launcher OData session (FR #929)."""
from pathlib import Path

AGENT_RULES = Path(__file__).resolve().parents[1] / "launcher" / "agent-rules.md"


def test_mrb940_agent_rules_forbid_second_http_odata_client():
    text = AGENT_RULES.read_text(encoding="utf-8")
    needle = "Do not add a second HTTP OData client in the launcher"
    assert needle in text, needle
    section = text.split("## Medatech OData (agent-owned", 1)[-1]
    assert needle in section


def test_mrb940_agent_rules_documents_exit_3_for_http():
    text = AGENT_RULES.read_text(encoding="utf-8")
    assert "| 3 |" in text
    assert "OData HTTP failure" in text