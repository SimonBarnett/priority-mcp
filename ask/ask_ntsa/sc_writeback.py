"""OData writeback of ask.ntsa.uk agent text to SC internal comments only (digest D3)."""
from __future__ import annotations

import html
import re
from pathlib import Path
from typing import Any

from .config import AskConfigError, AskDeployConfig, load_ask_config
from .odata_client import ODataClient, odata_string_literal
from .sc_context import ScContextError, normalize_sc

INTERNAL_SUBFORM = "INTERNALDIALOGTEXT_SUBFORM"
EXTERNAL_SUBFORM = "EXTERNALDIALOGTEXT_SUBFORM"

_DEDUPE_RE = re.compile(r"<!--\s*ask-ntsa-dedupe:([^>]+?)\s*-->")


class ScWritebackError(ValueError):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code


def dedupe_marker(dedupe_key: str) -> str:
    key = (dedupe_key or "").strip()
    if not key:
        raise ScWritebackError("dedupe_required", "dedupe_key is empty")
    if "-->" in key or "<!--" in key:
        raise ScWritebackError("dedupe_invalid", "dedupe_key must not contain HTML comment markers")
    return f"<!-- ask-ntsa-dedupe:{key} -->"


def internal_dialog_path(sc_id: str) -> str:
    literal = odata_string_literal(sc_id)
    return f"DOCUMENTS_Q(DOCNO={literal},TYPE='Q')/{INTERNAL_SUBFORM}"


def contains_dedupe_key(text: str | None, dedupe_key: str) -> bool:
    if not text:
        return False
    marker = dedupe_marker(dedupe_key)
    if marker in text:
        return True
    for match in _DEDUPE_RE.finditer(text):
        if match.group(1).strip() == dedupe_key.strip():
            return True
    return False


def _plain_to_html_block(body: str) -> str:
    text = (body or "").strip()
    if not text:
        raise ScWritebackError("response_empty", "agent response body is empty")
    escaped = html.escape(text)
    escaped = escaped.replace("\r\n", "\n").replace("\r", "\n")
    parts = [f"<p>{line}</p>" if line else "<p>&nbsp;</p>" for line in escaped.split("\n")]
    return "".join(parts)


def build_appended_internal_text(existing_html: str | None, dedupe_key: str, response_body: str) -> str:
    marker = dedupe_marker(dedupe_key)
    block = _plain_to_html_block(response_body)
    suffix = f"<hr/>{marker}{block}"
    base = existing_html or ""
    return f"{base}{suffix}" if base else f"{marker}{block}"


def _dialog_text(payload: Any) -> str | None:
    if isinstance(payload, dict):
        text = payload.get("TEXT")
        return text if isinstance(text, str) else None
    return None


def write_agent_internal_comment(
    sc: str,
    response_body: str,
    dedupe_key: str,
    config: AskDeployConfig,
    *,
    client: ODataClient | None = None,
) -> dict[str, Any]:
    """Append agent response to INTERNALDIALOGTEXT_SUBFORM; never writes customer-facing fields."""
    sc_id = normalize_sc(sc)
    dedupe_marker(dedupe_key)  # validate early
    odata = client or ODataClient(
        config.medatech_odata_url,
        config.medatech_username,
        config.medatech_password,
    )
    path = internal_dialog_path(sc_id)
    current = odata.get_json(path)
    existing = _dialog_text(current)
    if contains_dedupe_key(existing, dedupe_key):
        return {
            "ok": True,
            "sc": sc_id,
            "written": False,
            "skipped": "dedupe",
            "entity": INTERNAL_SUBFORM,
        }
    new_text = build_appended_internal_text(existing, dedupe_key, response_body)
    odata.patch_json(path, {"TEXT": new_text})
    return {
        "ok": True,
        "sc": sc_id,
        "written": True,
        "entity": INTERNAL_SUBFORM,
        "dedupe_key": dedupe_key.strip(),
    }


def write_agent_internal_from_config(
    sc: str,
    response_body: str,
    dedupe_key: str,
    config_path: Path,
) -> dict[str, Any]:
    try:
        config = load_ask_config(config_path)
    except AskConfigError as exc:
        raise ScWritebackError("config_invalid", str(exc)) from exc
    try:
        return write_agent_internal_comment(sc, response_body, dedupe_key, config)
    except ScContextError as exc:
        raise ScWritebackError(exc.code, str(exc)) from exc


def assert_internal_write_path(relative_path: str) -> None:
    normalized = relative_path.upper()
    if EXTERNAL_SUBFORM in normalized:
        raise ScWritebackError(
            "customer_field_forbidden",
            f"refusing write to customer-facing subform in path {relative_path!r}",
        )
    if INTERNAL_SUBFORM not in normalized:
        raise ScWritebackError(
            "internal_path_required",
            f"write path must target {INTERNAL_SUBFORM}; got {relative_path!r}",
        )