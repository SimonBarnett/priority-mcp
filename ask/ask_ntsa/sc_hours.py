"""Post ask.ntsa.uk billable hours for a service call as SimonB via OData (digest D4 / FR #883)."""
from __future__ import annotations

from datetime import date
from pathlib import Path
from typing import Any
from urllib.parse import quote

from .billable_minutes import billable_minutes, minutes_to_odata_quant
from .config import AskConfigError, AskDeployConfig, load_ask_config
from .odata_client import ODataClient, first_odata_row, odata_string_literal
from .sc_context import ScContextError, normalize_sc

ASK_HOURS_EMPLOYEE = "SimonB"
TRANSORDER_ENTITY = "TRANSORDER_q"

CALL_SELECT_FOR_HOURS = "DOCNO,TYPE,PROJDOCNO,CUSTNAME"

_PDES_PREFIX = "ask.ntsa.uk"


class ScHoursError(ValueError):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code


def truncate_pdes(text: str, *, limit: int = 60) -> str:
    text = (text or "").strip()
    if len(text) <= limit:
        return text
    return text[: limit - 3] + "..."


def build_sc_hours_payload(
    sc_header: dict[str, Any],
    *,
    wall_clock_minutes: int,
    work_date: date | None = None,
    pdes: str | None = None,
) -> dict[str, Any]:
    """Build a TRANSORDER_q POST body linked to the SC; employee is always SimonB."""
    docno = str(sc_header.get("DOCNO") or "").strip()
    if not docno:
        raise ScHoursError("sc_header_invalid", "SC header missing DOCNO")
    projdocno = sc_header.get("PROJDOCNO")
    if not isinstance(projdocno, str) or not projdocno.strip():
        raise ScHoursError(
            "project_required",
            f"Service call {docno} has no PROJDOCNO; cannot post hours.",
        )
    billed = billable_minutes(wall_clock_minutes)
    quant = minutes_to_odata_quant(billed)
    desc = pdes or f"{_PDES_PREFIX} {docno}"
    desc = truncate_pdes(desc)
    payload: dict[str, Any] = {
        "USERLOGIN": ASK_HOURS_EMPLOYEE,
        "PDES": desc,
        "DOCNO": docno,
        "TYPE": "Q",
        "PROJDOCNO": projdocno.strip(),
        "QUANT": quant,
    }
    if work_date is not None:
        payload["CURDATE"] = work_date.isoformat()
    payload["_ask_billable_minutes"] = billed  # stripped before OData POST
    return payload


def _sc_header_path(sc_id: str) -> str:
    literal = odata_string_literal(sc_id)
    filt = quote(f"DOCNO eq {literal} and TYPE eq 'Q'", safe="")
    return f"DOCUMENTS_Q?$filter={filt}&$top=2&$select={CALL_SELECT_FOR_HOURS}"


def post_sc_hours(
    sc: str,
    wall_clock_minutes: int,
    config: AskDeployConfig,
    *,
    work_date: date | None = None,
    pdes: str | None = None,
    client: ODataClient | None = None,
) -> dict[str, Any]:
    sc_id = normalize_sc(sc)
    odata = client or ODataClient(
        config.medatech_odata_url,
        config.medatech_username,
        config.medatech_password,
    )
    header_row = first_odata_row(odata.get_json(_sc_header_path(sc_id)))
    if header_row is None:
        raise ScHoursError("sc_not_found", f"Service call {sc_id} was not found.")
    payload = build_sc_hours_payload(
        header_row,
        wall_clock_minutes=wall_clock_minutes,
        work_date=work_date,
        pdes=pdes,
    )
    billed = int(payload.pop("_ask_billable_minutes", billable_minutes(wall_clock_minutes)))
    post_body = payload
    response = odata.post_json(TRANSORDER_ENTITY, post_body)
    return {
        "ok": True,
        "sc": sc_id,
        "posted": True,
        "employee": ASK_HOURS_EMPLOYEE,
        "billable_minutes": billed,
        "entity": TRANSORDER_ENTITY,
        "projdocno": post_body.get("PROJDOCNO"),
        "odata_response": response,
    }


def post_sc_hours_from_config(
    sc: str,
    wall_clock_minutes: int,
    config_path: Path,
    *,
    work_date: date | None = None,
    pdes: str | None = None,
) -> dict[str, Any]:
    try:
        config = load_ask_config(config_path)
    except AskConfigError as exc:
        raise ScHoursError("config_invalid", str(exc)) from exc
    try:
        return post_sc_hours(
            sc,
            wall_clock_minutes,
            config,
            work_date=work_date,
            pdes=pdes,
        )
    except ScContextError as exc:
        raise ScHoursError(exc.code, str(exc)) from exc