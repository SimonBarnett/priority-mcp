"""FR #879: Structured agent output — fix, suggestions, clarifying_questions."""
from __future__ import annotations

import json
from pathlib import Path
from typing import Any


class AgentOutputError(ValueError):
    """Raised when agent output does not match the ask.ntsa.uk schema."""


REQUIRED_TOP_KEYS = frozenset({"fix", "suggestions", "clarifying_questions"})


def agent_output_schema_path() -> Path:
    """Repo-root JSON Schema for agent responses (FR #879)."""
    return Path(__file__).resolve().parents[2] / "schemas" / "ask-agent-output.schema.json"


def _require_str(val: Any, field: str) -> str:
    if not isinstance(val, str) or not val.strip():
        raise AgentOutputError(f"{field} must be a non-empty string")
    return val.strip()


def _require_str_list(val: Any, field: str) -> list[str]:
    if not isinstance(val, list):
        raise AgentOutputError(f"{field} must be a list of strings")
    out: list[str] = []
    for i, item in enumerate(val):
        if not isinstance(item, str) or not item.strip():
            raise AgentOutputError(f"{field}[{i}] must be a non-empty string")
        out.append(item.strip())
    return out


def validate_agent_output(payload: dict[str, Any]) -> dict[str, Any]:
    if not isinstance(payload, dict):
        raise AgentOutputError("agent output must be a JSON object")
    extra = set(payload) - REQUIRED_TOP_KEYS
    missing = REQUIRED_TOP_KEYS - set(payload)
    if missing:
        raise AgentOutputError(f"missing keys: {', '.join(sorted(missing))}")
    if extra:
        raise AgentOutputError(f"unexpected keys: {', '.join(sorted(extra))}")

    return {
        "fix": _require_str(payload["fix"], "fix"),
        "suggestions": _require_str_list(payload["suggestions"], "suggestions"),
        "clarifying_questions": _require_str_list(
            payload["clarifying_questions"], "clarifying_questions"
        ),
    }


def parse_agent_output(text: str) -> dict[str, Any]:
    try:
        raw = json.loads(text)
    except json.JSONDecodeError as exc:
        raise AgentOutputError(f"agent output is not valid JSON: {exc}") from exc
    if not isinstance(raw, dict):
        raise AgentOutputError("agent output JSON root must be an object")
    return validate_agent_output(raw)