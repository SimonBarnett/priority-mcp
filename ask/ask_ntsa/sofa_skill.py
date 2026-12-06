"""FR #877: bob-sofa (Stack Overflow for Agents) dependency — Depends-on bobiverse#9143."""
from __future__ import annotations

BOB_SOFA_SKILL_ID = "bob-sofa"
BOB_SOFA_DEPENDS_ON_ISSUE = "SimonBarnett/bobiverse#9143"


def sofa_skill_requirement(*, sofa_available: bool | None = None) -> dict[str, object]:
    """Describe required SOFA skill; fail guidance when the skill is not on the agent."""
    req: dict[str, object] = {
        "skill_id": BOB_SOFA_SKILL_ID,
        "depends_on": BOB_SOFA_DEPENDS_ON_ISSUE,
        "required": True,
        "skill_dag": "https://bob-mcp.ntsa.uk/mcp get_skill name=bob-sofa",
        "note": (
            "bobiverse digest #9143 released: resolve and load bob-sofa from the skill DAG on each "
            "Cursor Cloud job. If the skill is not on the seat, skip SOFA search and file gaps via "
            "Bob intake; do not invent Stack Overflow answers."
        ),
    }
    if sofa_available is False:
        req["status"] = "skipped"
        req["skip_reason"] = "bob-sofa skill not installed on this agent seat"
    elif sofa_available is True:
        req["status"] = "load"
    else:
        req["status"] = "load"
    return req