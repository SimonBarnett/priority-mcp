"""Read deploy web.config appSettings; fail closed when keys are missing or placeholders."""
from __future__ import annotations

import xml.etree.ElementTree as ET
from dataclasses import dataclass
from pathlib import Path

REQUIRED_KEYS = (
    "AskMedatechODataUrl",
    "AskMedatechUsername",
    "AskMedatechPassword",
    "AskCursorModel",
)

PLACEHOLDER_MARKERS = (
    "REPLACE_AT_DEPLOY",
    "example.medatech.example",
)


@dataclass(frozen=True)
class AskDeployConfig:
    medatech_odata_url: str
    medatech_username: str
    medatech_password: str
    cursor_model: str


class AskConfigError(ValueError):
    """Raised when web.config is unusable."""


def _app_settings(path: Path) -> dict[str, str]:
    if not path.is_file():
        raise AskConfigError(f"web.config missing: {path}")
    try:
        root = ET.parse(path).getroot()
    except ET.ParseError as exc:
        raise AskConfigError(f"web.config parse error: {exc}") from exc
    settings: dict[str, str] = {}
    for node in root.findall(".//appSettings/add"):
        key = node.attrib.get("key")
        val = node.attrib.get("value")
        if key and val is not None:
            settings[key] = val.strip()
    return settings


def load_ask_config(path: Path) -> AskDeployConfig:
    raw = _app_settings(path)
    missing = [k for k in REQUIRED_KEYS if not raw.get(k)]
    if missing:
        raise AskConfigError(f"web.config missing keys: {', '.join(missing)}")
    for key in REQUIRED_KEYS:
        val = raw[key]
        if not val:
            raise AskConfigError(f"web.config empty key: {key}")
        for mark in PLACEHOLDER_MARKERS:
            if mark in val:
                raise AskConfigError(f"web.config placeholder still set for {key}")
    return AskDeployConfig(
        medatech_odata_url=raw["AskMedatechODataUrl"],
        medatech_username=raw["AskMedatechUsername"],
        medatech_password=raw["AskMedatechPassword"],
        cursor_model=raw["AskCursorModel"],
    )