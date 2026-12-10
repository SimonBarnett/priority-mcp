"""MRB #1136: Priority launcher weights row drives BaseAgent settings and MCP adds."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LAUNCHER = ROOT / "launcher"


def test_mrb1136_priority_settings_use_baseagent():
    text = (LAUNCHER / "PriorityStartSettings.cs").read_text(encoding="utf-8")
    assert "BaseAgent.Load" in text
    assert "WeightsEnabledMcps" in text


def test_mrb1136_ensure_grok_mcp_weights_branch():
    prog = (LAUNCHER / "Program.cs").read_text(encoding="utf-8")
    assert "EnsureWeightsHostedMcps" in prog
    idx = prog.index("static void EnsureGrokMcp(")
    window = prog[idx : idx + 500]
    assert "LoadWeightsRowIfNeeded" in window
    assert "WeightsEnabledMcps" in window
    assert "DecideGrokMcpAction" not in window
    assert "WeightMcpSentence" in prog


def test_mrb1136_baseagent_grok_name_map():
    base = (LAUNCHER / "BaseAgent.cs").read_text(encoding="utf-8")
    assert "TryGrokRegistration" in base
    assert '"priority-catalog"' in base
    assert '"skill-dag"' in base