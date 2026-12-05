"""FR #953: login OData precheck uses a longer timeout and retry/cancel on timeout."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FETCHER = ROOT / "launcher" / "ODataCustomerFetcher.cs"
PROGRAM = ROOT / "launcher" / "Program.cs"


def test_fr953_odata_timeout_seconds_default():
    text = FETCHER.read_text(encoding="utf-8")
    assert "PRIORITY_AGENT_ODATA_TIMEOUT_SEC" in text
    assert "fallbackSeconds: 60" in text
    assert "FromSeconds(20)" not in text


def test_fr953_program_retry_cancel_pick():
    src = PROGRAM.read_text(encoding="utf-8")
    assert "odataPrecheck:" in src
    assert "OData timed out:" in src
    assert '"Retry", "Cancel"' in src
    assert "IsTimeoutFailure" in src
    assert "OData check attempt " in src
    assert "elapsed_ms " in src
    assert "timeout_s " in src
    assert "CompanyServiceUrl" in src


def test_fr953_non_timeout_exits_2_before_retry_pick():
    """Non-timeout OData failures must not offer Retry/Cancel (FR #953)."""
    src = PROGRAM.read_text(encoding="utf-8")
    fail_idx = src.index('Err("OData connection failed:')
    retry_idx = src.index('"Retry", "Cancel"', fail_idx)
    segment = src[fail_idx:retry_idx]
    assert "IsTimeoutFailure" in segment
    assert "return 2" in segment