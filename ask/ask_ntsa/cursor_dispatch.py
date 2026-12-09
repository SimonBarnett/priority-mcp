"""FR #876: Cursor Cloud session request pins priority-mcp.ntsa.uk and model from config."""
from __future__ import annotations

from typing import Any

from .config import AskDeployConfig
from .context_bundle import build_cursor_context_bundle
from .cursor_model import read_cursor_model

MCP_NTSA_ORIGIN = "https://priority-mcp.ntsa.uk"
MCP_NTSA_MCP_URL = f"{MCP_NTSA_ORIGIN}/mcp"


def build_cursor_session_request(
    config: AskDeployConfig,
    d1_context: dict[str, Any],
) -> dict[str, Any]:
    model = read_cursor_model(config)
    bundle = build_cursor_context_bundle(d1_context)
    return {
        "provider": "cursor-cloud",
        "model": model,
        "mcp_servers": [
            {
                "name": "priority-mcp",
                "url": MCP_NTSA_MCP_URL,
                "origin": MCP_NTSA_ORIGIN,
            }
        ],
        "context_bundle": bundle,
    }