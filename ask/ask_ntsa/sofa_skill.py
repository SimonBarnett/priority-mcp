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
        "note": (
            "Load bob-sofa once bobiverse#9143 is released. "
            "Until then, skip SOFA search and file gaps via Bob intake; do not invent API answers."
        ),
    }
    if sofa_available is False:
        req["status"] = "skipped"
        req["skip_reason"] = "bob-sofa skill not installed (blocked on #9143)"
    elif sofa_available is True:
        req["status"] = "load"
    else:
        req["status"] = "depends-on-open"
    return req