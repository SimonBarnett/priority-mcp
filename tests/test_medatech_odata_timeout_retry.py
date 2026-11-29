"""OData GET retries only when the connection times out."""
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "tools" / "Get-MedatechWork.ps1"


def test_timeout_retries_then_fails():
    text = SCRIPT.read_text(encoding="utf-8")
    start = text.index("function Invoke-MedatechGet")
    end = text.index("function Get-FirstRow", start)
    body = text[start:end]
    assert "$attempts = 3" in body
    assert "Test-MedatechODataTimeout" in body
    assert "retrying" in body
    assert "WebExceptionStatus]::Timeout" in text
    # HTTP failures still exit without a retry loop around the status write.
    assert "OData GET failed HTTP" in body
