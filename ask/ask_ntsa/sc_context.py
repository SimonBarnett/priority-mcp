"""Deterministic Medatech OData SC context pack for ask.ntsa.uk (digest D1)."""
from __future__ import annotations

import html
import re
from pathlib import Path
from typing import Any
from urllib.parse import quote

from .config import AskConfigError, AskDeployConfig, load_ask_config
from .odata_client import ODataClient, first_odata_row, odata_string_literal
from .redact import redact_mapping

_SC_RE = re.compile(r"^SC[0-9]+$", re.IGNORECASE)

CALL_SELECT = (
    "DOCNO,TYPE,CUSTNAME,CDES,CALLSTATUSCODE,ACTIVEFLAG,STARTDATE,STATUSDATE,DETAILS,"
    "ZEMG_SVC_DETAILS,SERVTCODE,SERVTDES,CALLTYPECODE,MALFCODE,MALFDES,SUSERLOGIN,NAME,"
    "PHONENUM,TECHNICIANLOGIN,PRIORITY,ZEMG_CALLSOURCEDES,ZEMG_SEVDES,PROJDOCNO,PROJDES,"
    "CONTNUM,CONTSTATDES,ZGEM_DUEDATE,REFERENCE,BRANCHNAME,UDATE,USERLOGIN"
)

CUSTOMER_SELECT = "CUSTNAME,CUSTDES,OWNERLOGIN,STATDES,PHONE,EMAIL,AGENTNAME,CTYPE2NAME"

ATTACHMENT_FIELDS = ("EXTFILENUM", "EXTFILENAME", "SUFFIX", "EXTFILEDES")


def normalize_sc(value: str) -> str:
    text = (value or "").strip()
    if not text:
        raise ScContextError("sc_required", "SC id is empty")
    upper = text.upper()
    if _SC_RE.match(upper):
        return upper
    if text.isdigit():
        return f"SC{text}"
    raise ScContextError("sc_invalid", f"SC id must be SC followed by digits; got {value!r}")


class ScContextError(ValueError):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code


def html_to_plain(text: str | None, *, limit: int | None = 8000) -> str | None:
    if not text:
        return None
    plain = re.sub(r"<[^>]+>", " ", text)
    plain = html.unescape(plain)
    plain = re.sub(r"\s+", " ", plain).strip()
    if not plain:
        return None
    if limit is not None and len(plain) > limit:
        return plain[:limit]
    return plain


def _select_fields(row: dict[str, Any] | None, names: tuple[str, ...]) -> dict[str, Any] | None:
    if row is None:
        return None
    out: dict[str, Any] = {}
    for name in names:
        val = row.get(name)
        if isinstance(val, str):
            val = val.strip() or None
        out[name] = val
    return out


def _attachment_rows(payload: Any) -> list[dict[str, Any]]:
    items: list[Any]
    if isinstance(payload, dict) and "value" in payload:
        items = list(payload.get("value") or [])
    elif isinstance(payload, list):
        items = payload
    else:
        return []
    out: list[dict[str, Any]] = []
    for row in items:
        if not isinstance(row, dict):
            continue
        meta = _select_fields(row, ATTACHMENT_FIELDS)
        if meta and (meta.get("EXTFILENAME") or meta.get("EXTFILEDES")):
            out.append(meta)
    return out


def build_sc_context(
    sc: str,
    config: AskDeployConfig,
    *,
    client: ODataClient | None = None,
) -> dict[str, Any]:
    sc_id = normalize_sc(sc)
    odata = client or ODataClient(
        config.medatech_odata_url,
        config.medatech_username,
        config.medatech_password,
    )
    literal = odata_string_literal(sc_id)
    filter_raw = f"DOCNO eq {literal} and TYPE eq 'Q'"
    header_path = (
        f"DOCUMENTS_Q?$filter={quote(filter_raw, safe='')}&$top=2&$select={CALL_SELECT}"
    )
    header_row = first_odata_row(odata.get_json(header_path))
    if header_row is None:
        raise ScContextError("sc_not_found", f"Service call {sc_id} was not found.")

    entity = f"DOCUMENTS_Q(DOCNO={literal},TYPE='Q')"
    internal_payload = odata.get_json(f"{entity}/INTERNALDIALOGTEXT_SUBFORM")
    customer_payload = odata.get_json(f"{entity}/EXTERNALDIALOGTEXT_SUBFORM")
    attachments_payload = odata.get_json(f"{entity}/EXTFILES_SUBFORM")

    internal_text = html_to_plain(_dialog_html(internal_payload))
    customer_text = html_to_plain(_dialog_html(customer_payload))
    attachments = _attachment_rows(attachments_payload)

    custname = header_row.get("CUSTNAME")
    customer_row = None
    if isinstance(custname, str) and custname.strip():
        cust_literal = odata_string_literal(custname.strip())
        cust_filter = quote(f"CUSTNAME eq {cust_literal}", safe="")
        customer_row = first_odata_row(
            odata.get_json(f"CUSTOMERS?$filter={cust_filter}&$top=2&$select={CUSTOMER_SELECT}")
        )

    pack = {
        "ok": True,
        "sc": sc_id,
        "odata_user": config.medatech_username,
        "header": _select_fields(header_row, tuple(CALL_SELECT.split(","))),
        "customer": _select_fields(customer_row, tuple(CUSTOMER_SELECT.split(","))) if customer_row else None,
        "internal_text": internal_text,
        "customer_text": customer_text,
        "attachments": attachments,
    }
    return redact_mapping(pack)


def _dialog_html(payload: Any) -> str | None:
    if isinstance(payload, dict):
        text = payload.get("TEXT")
        return text if isinstance(text, str) else None
    return None


def build_sc_context_from_config(sc: str, config_path: Path) -> dict[str, Any]:
    try:
        config = load_ask_config(config_path)
    except AskConfigError as exc:
        raise ScContextError("config_invalid", str(exc)) from exc
    return build_sc_context(sc, config)


def context_for_log(context: dict[str, Any]) -> dict[str, Any]:
    return redact_mapping(context)