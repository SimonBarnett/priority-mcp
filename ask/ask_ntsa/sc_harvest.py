"""Per-SC-iteration skill harvest to SimonBarnett/priority-mcp via Bobiverse intake (D5 / FR #884)."""
from __future__ import annotations

from typing import Any

from .intake_client import (
    DEFAULT_INTAKE_URL,
    DEFAULT_PRODUCT_REPO,
    build_intake_payload,
    idempotency_digest,
    post_intake_payload,
)
from .sc_context import normalize_sc

ASK_HARVEST_AGENT = "ask-ntsa-harvest"
ASK_HARVEST_SKILL_BOOK = "harvest-priority-skills"


class ScHarvestError(ValueError):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code


def build_harvest_body(
    sc: str,
    *,
    summary: str,
    lesson: str | None = None,
    iteration_id: str | None = None,
) -> str:
    sc_id = normalize_sc(sc)
    lesson_line = (lesson or "").strip() or "(playbook learned; flesh out in harvest PR)"
    iter_line = f"Iteration: {iteration_id}" if iteration_id else "Iteration: (unspecified)"
    return (
        f"Service call: {sc_id}\n"
        f"{iter_line}\n\n"
        "## Session summary\n"
        f"{summary.strip()}\n\n"
        "## Lesson\n"
        f"- {lesson_line}\n\n"
        "File follow-up PR via harvest-priority-skills when the playbook is ready to land."
    )


def build_harvest_title(summary: str) -> str:
    text = summary.strip()
    if len(text) <= 80:
        return f"harvest: {text}"
    return f"harvest: {text[:77]}..."


def build_sc_harvest_payload(
    sc: str,
    *,
    summary: str,
    lesson: str | None = None,
    iteration_id: str | None = None,
    repo: str = DEFAULT_PRODUCT_REPO,
) -> dict[str, Any]:
    if not summary.strip():
        raise ScHarvestError("summary_required", "Harvest summary is required when a playbook was learned.")
    title = build_harvest_title(summary)
    body = build_harvest_body(sc, summary=summary, lesson=lesson, iteration_id=iteration_id)
    sc_id = normalize_sc(sc)
    raw_key = "|".join(
        [
            "ask-harvest",
            repo,
            sc_id,
            iteration_id or "",
            summary.strip(),
            (lesson or "").strip(),
        ]
    )
    idem = "ah-" + idempotency_digest(raw_key)
    return build_intake_payload(
        kind="harvest",
        repo=repo,
        title=title,
        body=body,
        agent=ASK_HARVEST_AGENT,
        skill_book=ASK_HARVEST_SKILL_BOOK,
        idempotency_key=idem,
    )


def post_sc_harvest(
    sc: str,
    *,
    summary: str,
    lesson: str | None = None,
    iteration_id: str | None = None,
    repo: str = DEFAULT_PRODUCT_REPO,
    intake_url: str = DEFAULT_INTAKE_URL,
    dry_run: bool = False,
    fetcher: Any = None,
) -> dict[str, Any]:
    payload = build_sc_harvest_payload(
        sc,
        summary=summary,
        lesson=lesson,
        iteration_id=iteration_id,
        repo=repo,
    )
    result = post_intake_payload(
        payload,
        intake_url=intake_url,
        dry_run=dry_run,
        fetcher=fetcher,
    )
    result["sc"] = normalize_sc(sc)
    result["kind"] = "harvest"
    return result


def complete_sc_iteration_harvest(
    sc: str,
    *,
    learned_playbook: bool,
    summary: str = "",
    lesson: str | None = None,
    iteration_id: str | None = None,
    dry_run: bool = False,
    **post_kwargs: Any,
) -> dict[str, Any]:
    """Completion-path hook: intake harvest only when this iteration learned a playbook."""
    sc_id = normalize_sc(sc)
    if not learned_playbook:
        return {
            "ok": True,
            "sc": sc_id,
            "harvest": {
                "skipped": True,
                "reason": "no_playbook_learned",
            },
        }
    harvest = post_sc_harvest(
        sc_id,
        summary=summary,
        lesson=lesson,
        iteration_id=iteration_id,
        dry_run=dry_run,
        **post_kwargs,
    )
    return {
        "ok": bool(harvest.get("ok")),
        "sc": sc_id,
        "harvest": harvest,
    }