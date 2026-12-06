"""POST Bobiverse intake (ask.ntsa.uk harvest); dry-run and offline outbox without secrets in logs."""
from __future__ import annotations

import hashlib
import json
import os
import re
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any, Callable

DEFAULT_INTAKE_URL = "https://bob.ntsa.uk/bob/v1/intake"
DEFAULT_PRODUCT_REPO = "SimonBarnett/priority-mcp"

_SECRET_RX = re.compile(
    r"(ghp_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|"
    r"xox[abpr]-[A-Za-z0-9-]{10,}|-----BEGIN [A-Z ]*PRIVATE KEY-----|"
    r"(?i:(password|passwd|secret|token|apikey|api_key)\s*[:=]\s*[A-Za-z0-9/+_.-]{8,}))"
)

FetchFn = Callable[
    [str, dict[str, str], bytes | None],
    tuple[int, bytes],
]


class IntakeClientError(ValueError):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code


def contains_secret_text(text: str) -> bool:
    return bool(text and _SECRET_RX.search(text))


def idempotency_digest(*parts: str) -> str:
    raw = "|".join(parts)
    digest = hashlib.sha256(raw.encode("utf-8")).hexdigest()[:24]
    return digest


def build_intake_payload(
    *,
    kind: str,
    repo: str,
    title: str,
    body: str,
    agent: str,
    skill_book: str = "harvest-priority-skills",
    idempotency_key: str | None = None,
    machine: str | None = None,
) -> dict[str, Any]:
    title_trim = (title or "").strip()
    body_trim = (body or "").strip()
    if not title_trim:
        raise IntakeClientError("title_empty", "Intake title is empty.")
    if not body_trim:
        raise IntakeClientError("body_empty", "Intake body is empty.")
    if len(title_trim) > 200:
        raise IntakeClientError("title_too_long", "Intake title exceeds 200 characters.")
    if kind not in {"issue", "fr", "skill", "harvest"}:
        raise IntakeClientError("bad_kind", f"Unsupported intake kind: {kind}")
    if not re.fullmatch(r"[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+", repo):
        raise IntakeClientError("bad_repo", f"Repo must be owner/name (got {repo!r}).")
    combined = title_trim + "\n" + body_trim
    if contains_secret_text(combined):
        raise IntakeClientError(
            "secret_refused",
            "Refusing intake: title/body looks like it contains a secret.",
        )
    mach = (machine or os.environ.get("BOB_MACHINE_ID") or os.environ.get("COMPUTERNAME") or "ask").strip()
    mach = mach[:64]
    agent_trim = (agent or "ask-ntsa").strip()[:64]
    book = (skill_book or "harvest-priority-skills").strip()[:64]
    idem = idempotency_key
    if not idem:
        idem = "ask-" + idempotency_digest(kind, repo, title_trim, body_trim)
    return {
        "kind": kind,
        "repo": repo,
        "title": title_trim,
        "body": body_trim,
        "idempotency_key": idem,
        "source": {
            "machine": mach,
            "agent": agent_trim,
            "skill_book": book,
            "version": "",
        },
    }


def _default_fetch(url: str, headers: dict[str, str], body: bytes | None) -> tuple[int, bytes]:
    req = urllib.request.Request(url, data=body, headers=headers, method="POST")
    try:
        with urllib.request.urlopen(req, timeout=30) as resp:
            return int(resp.status), resp.read()
    except urllib.error.HTTPError as exc:
        return int(exc.code), exc.read()


def post_intake_payload(
    payload: dict[str, Any],
    *,
    intake_url: str = DEFAULT_INTAKE_URL,
    dry_run: bool = False,
    fetcher: FetchFn | None = None,
    outbox_dirs: list[Path] | None = None,
) -> dict[str, Any]:
    payload_json = json.dumps(payload, separators=(",", ":"), ensure_ascii=False)
    if contains_secret_text(payload_json):
        raise IntakeClientError(
            "secret_refused",
            "Refusing intake: serialized payload looks like it contains a secret.",
        )
    if dry_run:
        return {
            "ok": True,
            "dry_run": True,
            "kind": payload.get("kind"),
            "repo": payload.get("repo"),
            "idempotency_key": payload.get("idempotency_key"),
            "payload_json": payload_json,
        }
    headers = {"Content-Type": "application/json; charset=utf-8"}
    intake_key = os.environ.get("BOB_INTAKE_KEY", "").strip()
    if intake_key:
        headers["X-Bob-Intake-Key"] = intake_key
    do_fetch = fetcher or _default_fetch
    try:
        status, raw = do_fetch(intake_url, headers, payload_json.encode("utf-8"))
    except OSError as exc:
        queued = _write_outbox(payload, payload_json, outbox_dirs)
        return {
            "ok": False,
            "queued": bool(queued),
            "error": "network_error",
            "message": str(exc),
            "outbox_paths": queued,
        }
    if status < 200 or status >= 300:
        queued = _write_outbox(payload, payload_json, outbox_dirs)
        return {
            "ok": False,
            "queued": bool(queued),
            "error": "http_error",
            "status": status,
            "body": raw.decode("utf-8", errors="replace")[:500],
            "outbox_paths": queued,
        }
    try:
        parsed = json.loads(raw.decode("utf-8"))
    except json.JSONDecodeError:
        parsed = {"raw": raw.decode("utf-8", errors="replace")[:500]}
    return {
        "ok": True,
        "posted": True,
        "intake_id": parsed.get("intake_id"),
        "idempotency_key": payload.get("idempotency_key"),
        "response": parsed,
    }


def _write_outbox(
    payload: dict[str, Any],
    payload_json: str,
    outbox_dirs: list[Path] | None,
) -> list[str]:
    dirs = outbox_dirs or _default_outbox_dirs()
    idem = str(payload.get("idempotency_key") or "unknown")
    digest = idem[:16]
    name = f"harvest-{digest}.json"
    written: list[str] = []
    for directory in dirs:
        if not directory:
            continue
        try:
            directory.mkdir(parents=True, exist_ok=True)
            path = directory / name
            path.write_text(payload_json + "\n", encoding="utf-8")
            written.append(str(path))
        except OSError:
            continue
    return written


def _default_outbox_dirs() -> list[Path]:
    ask_root = Path(__file__).resolve().parents[1]
    repo_root = ask_root.parent
    home = Path(os.environ.get("USERPROFILE") or os.environ.get("HOME") or ".")
    return [
        repo_root / "harvest-outbox",
        repo_root / "report-outbox",
        home / ".grok" / "bob" / "harvest-outbox",
    ]