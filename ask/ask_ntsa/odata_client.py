"""Minimal Medatech OData GET client (stdlib); injectable fetcher for CI."""
from __future__ import annotations

import base64
import json
import urllib.error
import urllib.request
from dataclasses import dataclass
from typing import Any, Callable, Protocol


class ODataFetcher(Protocol):
    def __call__(
        self,
        url: str,
        headers: dict[str, str],
        *,
        method: str = "GET",
        body: bytes | None = None,
    ) -> bytes: ...


@dataclass(frozen=True)
class ODataClient:
    base_url: str
    username: str
    password: str
    fetcher: ODataFetcher | None = None
    timeout_sec: int = 90

    def __post_init__(self) -> None:
        object.__setattr__(self, "base_url", self.base_url.rstrip("/"))

    def _auth_header(self) -> str:
        token = base64.b64encode(f"{self.username}:{self.password}".encode("ascii")).decode("ascii")
        return f"Basic {token}"

    def _request_bytes(
        self,
        relative_path: str,
        *,
        method: str,
        headers: dict[str, str],
        body: bytes | None = None,
    ) -> bytes:
        relative_path = relative_path.lstrip("/")
        url = f"{self.base_url}/{relative_path}"
        if self.fetcher is not None:
            try:
                return self.fetcher(url, headers, method=method, body=body)
            except TypeError:
                if method != "GET" or body is not None:
                    raise
                return self.fetcher(url, headers)
        req = urllib.request.Request(url, data=body, headers=headers, method=method)
        try:
            with urllib.request.urlopen(req, timeout=self.timeout_sec) as resp:
                return resp.read()
        except urllib.error.HTTPError as exc:
            raise ODataHttpError(exc.code, relative_path) from exc
        except urllib.error.URLError as exc:
            raise ODataTransportError(str(exc.reason), relative_path) from exc

    def get_json(self, relative_path: str) -> Any:
        headers = {
            "Authorization": self._auth_header(),
            "Accept": "application/json",
        }
        raw = self._request_bytes(relative_path, method="GET", headers=headers)
        try:
            return json.loads(raw.decode("utf-8"))
        except (json.JSONDecodeError, UnicodeDecodeError) as exc:
            raise ODataParseError(relative_path) from exc

    def patch_json(self, relative_path: str, payload: dict[str, Any]) -> Any:
        _assert_internal_patch_path(relative_path)
        body = json.dumps(payload).encode("utf-8")
        headers = {
            "Authorization": self._auth_header(),
            "Accept": "application/json",
            "Content-Type": "application/json",
        }
        raw = self._request_bytes(relative_path, method="PATCH", headers=headers, body=body)
        if not raw:
            return None
        try:
            return json.loads(raw.decode("utf-8"))
        except (json.JSONDecodeError, UnicodeDecodeError) as exc:
            raise ODataParseError(relative_path) from exc

    def post_json(self, relative_path: str, payload: dict[str, Any]) -> Any:
        body = json.dumps(payload).encode("utf-8")
        headers = {
            "Authorization": self._auth_header(),
            "Accept": "application/json",
            "Content-Type": "application/json",
        }
        raw = self._request_bytes(relative_path, method="POST", headers=headers, body=body)
        if not raw:
            return None
        try:
            return json.loads(raw.decode("utf-8"))
        except (json.JSONDecodeError, UnicodeDecodeError) as exc:
            raise ODataParseError(relative_path) from exc


class ODataHttpError(RuntimeError):
    def __init__(self, status: int, path: str) -> None:
        super().__init__(f"OData GET HTTP {status} for {path}")
        self.status = status
        self.path = path


class ODataTransportError(RuntimeError):
    def __init__(self, message: str, path: str) -> None:
        super().__init__(f"OData GET failed for {path}: {message}")
        self.path = path


class ODataParseError(RuntimeError):
    def __init__(self, path: str) -> None:
        super().__init__(f"OData GET returned non-JSON for {path}")


_INTERNAL_SUBFORM = "INTERNALDIALOGTEXT_SUBFORM"
_EXTERNAL_SUBFORM = "EXTERNALDIALOGTEXT_SUBFORM"


def _assert_internal_patch_path(relative_path: str) -> None:
    normalized = relative_path.upper()
    if _EXTERNAL_SUBFORM in normalized:
        raise ODataPatchForbidden(
            f"refusing PATCH to customer-facing subform in path {relative_path!r}"
        )
    if _INTERNAL_SUBFORM not in normalized:
        raise ODataPatchForbidden(
            f"PATCH path must target {_INTERNAL_SUBFORM}; got {relative_path!r}"
        )


class ODataPatchForbidden(RuntimeError):
    pass


def odata_string_literal(value: str) -> str:
    return "'" + value.replace("'", "''") + "'"


def first_odata_row(payload: Any) -> dict[str, Any] | None:
    if payload is None:
        return None
    if isinstance(payload, dict) and "value" in payload:
        rows = payload.get("value") or []
        if not rows:
            return None
        if len(rows) > 1:
            raise ValueError(f"expected one OData row, got {len(rows)}")
        row = rows[0]
        return row if isinstance(row, dict) else None
    if isinstance(payload, dict):
        return payload
    return None