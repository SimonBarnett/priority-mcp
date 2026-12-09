"""MRB #1088: launcher + synced skills use standardised *-mcp.ntsa.uk hosts."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LAUNCHER = ROOT / "launcher"


def test_mrb1088_hosted_and_plan_constants():
    support = (LAUNCHER / "LauncherSupport.cs").read_text(encoding="utf-8")
    plan_a = (LAUNCHER / "NewSubfolderPlan.cs").read_text(encoding="utf-8")
    plan_b = (LAUNCHER / "PlanSkillDagMcp.cs").read_text(encoding="utf-8")
    assert 'HostedMcpUrl = "https://priority-mcp.ntsa.uk/mcp"' in support
    assert 'PlanMcpUrl = "https://plan-mcp.ntsa.uk/mcp"' in plan_a
    assert 'PlanMcpUrl = "https://plan-mcp.ntsa.uk/mcp"' in plan_b
    assert "plan-mcp.ntsa.uk" in plan_b


def test_mrb1088_launcher_cs_no_legacy_bare_hosts():
    """Scope: launcher C# only; ask/ and plugins may still cite legacy hosts in other FRs."""
    for path in LAUNCHER.rglob("*.cs"):
        text = path.read_text(encoding="utf-8")
        assert "https://mcp.ntsa.uk" not in text, path.name
        assert "https://plan.ntsa.uk" not in text, path.name