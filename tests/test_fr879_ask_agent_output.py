"""FR #879: ask.ntsa.uk agent output schema, parser, and validator."""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
SCHEMA = REPO / "schemas" / "ask-agent-output.schema.json"

if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.agent_output import (  # noqa: E402
    REQUIRED_TOP_KEYS,
    AgentOutputError,
    agent_output_schema_path,
    parse_agent_output,
    validate_agent_output,
)

SAMPLE = {
    "fix": "Restart Priority App service",
    "suggestions": ["Check Redis service"],
    "clarifying_questions": ["Is this on-prem or cloud?"],
}


def test_fr879_schema_file_exists_and_matches_required_keys():
    path = agent_output_schema_path()
    assert path == SCHEMA
    assert path.is_file()
    schema = json.loads(path.read_text(encoding="utf-8"))
    assert set(schema["required"]) == set(REQUIRED_TOP_KEYS)
    assert schema.get("additionalProperties") is False
    assert "fix" in schema["properties"]
    assert "clarifying_questions" in schema["properties"]


def test_fr879_validate_accepts_minimal_lists():
    out = validate_agent_output(
        {"fix": "Apply vendor patch", "suggestions": [], "clarifying_questions": []}
    )
    assert out["fix"] == "Apply vendor patch"
    assert out["suggestions"] == []
    assert out["clarifying_questions"] == []


def test_fr879_validate_trims_whitespace():
    out = validate_agent_output(
        {
            "fix": "  Enable plugin  ",
            "suggestions": ["  Step one  "],
            "clarifying_questions": ["  Which browser?  "],
        }
    )
    assert out["fix"] == "Enable plugin"
    assert out["suggestions"] == ["Step one"]
    assert out["clarifying_questions"] == ["Which browser?"]


def test_fr879_rejects_empty_fix():
    with pytest.raises(AgentOutputError, match="fix"):
        validate_agent_output({"fix": "  ", "suggestions": [], "clarifying_questions": []})


def test_fr879_rejects_missing_and_extra_keys():
    with pytest.raises(AgentOutputError, match="missing keys"):
        validate_agent_output({"fix": "x", "suggestions": []})
    with pytest.raises(AgentOutputError, match="unexpected keys"):
        validate_agent_output({**SAMPLE, "notes": "extra"})


def test_fr879_rejects_bad_list_items():
    with pytest.raises(AgentOutputError, match="suggestions"):
        validate_agent_output(
            {
                "fix": "ok",
                "suggestions": ["good", ""],
                "clarifying_questions": [],
            }
        )
    with pytest.raises(AgentOutputError, match="clarifying_questions"):
        validate_agent_output(
            {
                "fix": "ok",
                "suggestions": [],
                "clarifying_questions": [123],
            }
        )


def test_fr879_parse_agent_output_json_errors():
    with pytest.raises(AgentOutputError, match="not valid JSON"):
        parse_agent_output("{")
    with pytest.raises(AgentOutputError, match="object"):
        parse_agent_output("[]")


def test_fr879_parse_round_trip():
    parsed = parse_agent_output(json.dumps(SAMPLE))
    assert parsed == validate_agent_output(SAMPLE)