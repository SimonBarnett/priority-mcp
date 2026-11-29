"""FR #929: OData session stays out of launcher; agent uses Get-MedatechWork.ps1."""
from __future__ import annotations

import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "Get-MedatechWork.ps1"
AGENT_RULES = ROOT / "launcher" / "agent-rules.md"
PROGRAM = ROOT / "launcher" / "Program.cs"


def test_fr929_agent_rules_use_get_medatech_work_only():
    text = AGENT_RULES.read_text(encoding="utf-8")
    assert "Get-MedatechWork.ps1" in text
    assert "--credential-handoff" in text
    assert "ODataCustomerFetcher" in text
    assert "exit 3" in text.lower() or "| 3 |" in text


def test_fr929_credential_handoff_skips_launcher_odata_precheck():
    src = PROGRAM.read_text(encoding="utf-8")
    assert "SkipODataLoginPrecheck" in src
    assert "CredentialHandoffOnly" in src


def test_fr929_missing_credman_target_exits_2_without_secret():
    assert SCRIPT.is_file()
    proc = subprocess.run(
        [
            "powershell",
            "-NoProfile",
            "-ExecutionPolicy",
            "Bypass",
            "-File",
            str(SCRIPT),
            "-Id",
            "CS000243",
            "-CredTarget",
            "CE/Priority/Medatech/FR929-OFFLINE-MISSING",
        ],
        capture_output=True,
        text=True,
        timeout=60,
        cwd=str(ROOT),
    )
    assert proc.returncode == 2
    combined = (proc.stdout or "") + (proc.stderr or "")
    assert "CredMan" in combined
    assert "EXAMPLE" not in combined
    assert "Bearer " not in combined