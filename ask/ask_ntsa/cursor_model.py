"""FR #874: Cursor Cloud model id from deploy config only (fail closed)."""
from __future__ import annotations

from pathlib import Path

from .config import AskConfigError, AskDeployConfig, load_ask_config


class CursorModelError(AskConfigError):
    """Raised when AskCursorModel cannot be used."""


def read_cursor_model(config: AskDeployConfig) -> str:
    model = (config.cursor_model or "").strip()
    if not model:
        raise CursorModelError("AskCursorModel is empty")
    return model


def read_cursor_model_from_path(config_path: Path) -> str:
    return read_cursor_model(load_ask_config(config_path))