"""FR #999: .bobiverse/build.yml packs Priority Agent release artifacts only."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RECIPE = ROOT / ".bobiverse" / "build.yml"
PACK = ROOT / "scripts" / "Pack-PriorityAgentRelease.ps1"
SUITE = ROOT / "scripts" / "Invoke-PriorityAgentLauncherBuildSuite.ps1"


def test_fr999_recipe_exists_and_targets_agent_pack_only():
    assert RECIPE.is_file(), "missing .bobiverse/build.yml on main breaks !build catalog row"
    text = RECIPE.read_text(encoding="utf-8-sig")
    assert "machine: flamingo" in text
    assert "Pack-PriorityAgentRelease.ps1" in text
    assert "PriorityAgent.exe" in text
    assert "PriorityAgent.exe.sha256" in text
    assert "priority-agent-AGENTS.md" in text
    assert "PriorityAgent.MANIFEST.json" in text
    assert "github-prerelease" in text
    assert "test_fr999_bobiverse_build_yml.py" in text
    assert "jeeves-{{version}}.msi" not in text
    assert "bob-{{version}}.msi" not in text
    assert "airc-{{version}}.msi" not in text
    assert "JeevesAgent.exe" not in text
    assert "Invoke-BobiverseReleasePack.ps1" not in text


def test_fr999_pack_and_launcher_suite_scripts_present():
    assert PACK.is_file()
    pack_body = PACK.read_text(encoding="utf-8-sig")
    assert "PriorityAgent.csproj" in pack_body
    assert "dotnet publish" in pack_body
    assert "priority-agent-AGENTS.md" in pack_body
    assert "FR" in pack_body and "999" in pack_body
    assert SUITE.is_file()
    suite_body = SUITE.read_text(encoding="utf-8-sig")
    assert "PriorityAgent.Tests" in suite_body
    assert "FakeCli" in suite_body