"""FR #865 digest D4: Hours SimonB + billing formula (children #882–#883)."""
from __future__ import annotations

import json
import sys
from datetime import date
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[1]
ASK = REPO / "ask"
if str(ASK) not in sys.path:
    sys.path.insert(0, str(ASK))

from ask_ntsa.billable_minutes import billable_minutes, minutes_to_odata_quant  # noqa: E402
from ask_ntsa.config import AskDeployConfig  # noqa: E402
from ask_ntsa.odata_client import ODataClient  # noqa: E402
from ask_ntsa.sc_hours import (  # noqa: E402
    ASK_HOURS_EMPLOYEE,
    TRANSORDER_ENTITY,
    build_sc_hours_payload,
    post_sc_hours,
    truncate_pdes,
)

CONFIG = AskDeployConfig(
    medatech_odata_url="https://odata.test.invalid/odata/Priority/",
    medatech_username="ci_user",
    medatech_password="ci_secret_password",
    cursor_model="test-model",
)

SC_HEADER = {
    "DOCNO": "SC77",
    "TYPE": "Q",
    "PROJDOCNO": "PR21000035",
    "CUSTNAME": "CS000243",
}


@pytest.mark.parametrize(
    "wall,expected",
    [
        (0, 15),
        (2, 15),
        (3, 30),
        (5, 30),
        (6, 45),
        (7, 45),
    ],
)
def test_fr882_billable_minutes_table(wall: int, expected: int):
    assert billable_minutes(wall) == expected


def test_fr882_billable_minutes_rejects_negative():
    with pytest.raises(ValueError, match="non-negative"):
        billable_minutes(-1)


@pytest.mark.parametrize(
    "wall,billed_mins,quant",
    [
        (0, 15, 250),
        (7, 45, 750),
    ],
)
def test_fr882_minutes_to_odata_quant(wall: int, billed_mins: int, quant: int):
    assert billable_minutes(wall) == billed_mins
    assert minutes_to_odata_quant(billed_mins) == quant


def test_fr883_payload_uses_simonb_and_sc_link():
    body = build_sc_hours_payload(SC_HEADER, wall_clock_minutes=6)
    billed = body.pop("_ask_billable_minutes")
    assert body["USERLOGIN"] == ASK_HOURS_EMPLOYEE
    assert billed == 45
    assert body["QUANT"] == 750
    assert body["DOCNO"] == "SC77"
    assert body["TYPE"] == "Q"
    assert body["PROJDOCNO"] == "PR21000035"
    assert body["PDES"].startswith("ask.ntsa.uk")


class HoursPostFetcher:
    def __init__(self) -> None:
        self.posts: list[tuple[str, dict[str, object]]] = []

    def __call__(
        self,
        url: str,
        headers: dict[str, str],
        *,
        method: str = "GET",
        body: bytes | None = None,
    ) -> bytes:
        if method == "GET" and "DOCUMENTS_Q?$filter=" in url:
            return json.dumps({"value": [SC_HEADER]}).encode()
        if method == "POST" and url.rstrip("/").endswith(TRANSORDER_ENTITY):
            assert body is not None
            payload = json.loads(body.decode("utf-8"))
            self.posts.append((url, payload))
            return json.dumps({"TRANSACTIONID": 9001}).encode()
        raise AssertionError(f"unexpected {method} {url}")


def test_fr883_mock_post_simonb_and_formula_minutes():
    fetcher = HoursPostFetcher()
    client = ODataClient(CONFIG.medatech_odata_url, "u", "p", fetcher=fetcher)
    result = post_sc_hours("77", 5, CONFIG, work_date=date(2026, 12, 5), client=client)
    assert result["employee"] == "SimonB"
    assert result["billable_minutes"] == 30
    assert len(fetcher.posts) == 1
    _url, posted = fetcher.posts[0]
    assert posted["USERLOGIN"] == "SimonB"
    assert posted["QUANT"] == 500
    assert posted["DOCNO"] == "SC77"
    assert posted["TYPE"] == "Q"
    assert posted["CURDATE"] == "2026-12-05"


def test_truncate_pdes_max_sixty():
    assert len(truncate_pdes("x" * 80)) == 60
    assert truncate_pdes("short") == "short"