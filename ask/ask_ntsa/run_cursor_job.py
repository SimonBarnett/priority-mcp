"""CLI: D1 context + Cursor Cloud dispatch envelope (digest D2)."""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from .agent_output import AgentOutputError, parse_agent_output
from .config import AskConfigError, load_ask_config
from .cursor_dispatch import build_cursor_session_request
from .sc_context import ScContextError, build_sc_context_from_config
from .sdk_search import SdkSearchUrlError, assert_sdk_search_url
from .sofa_skill import sofa_skill_requirement


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Build ask.ntsa.uk Cursor Cloud job envelope.")
    parser.add_argument("--sc", required=True, help="Service call id")
    parser.add_argument("--config", type=Path, default=Path("web.config"))
    parser.add_argument(
        "--agent-output-file",
        type=Path,
        help="Optional JSON file with fix/suggestions/clarifying_questions to validate.",
    )
    parser.add_argument(
        "--sdk-search-url",
        help="Optional SDK doc URL to check against allowlist (must be prioritysoftware.github.io).",
    )
    args = parser.parse_args(argv)

    try:
        ctx = build_sc_context_from_config(args.sc, args.config)
        config = load_ask_config(args.config)
        dispatch = build_cursor_session_request(config, ctx)
    except AskConfigError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    except ScContextError as exc:
        print(str(exc), file=sys.stderr)
        return 3 if exc.code == "sc_not_found" else 2

    envelope = {
        "ok": True,
        "sc": ctx["sc"],
        "dispatch": dispatch,
        "sofa": sofa_skill_requirement(),
    }

    if args.sdk_search_url:
        try:
            envelope["sdk_search_url"] = assert_sdk_search_url(args.sdk_search_url)
        except SdkSearchUrlError as exc:
            print(str(exc), file=sys.stderr)
            return 4

    if args.agent_output_file:
        try:
            text = args.agent_output_file.read_text(encoding="utf-8")
            envelope["agent_output"] = parse_agent_output(text)
        except OSError as exc:
            print(str(exc), file=sys.stderr)
            return 2
        except AgentOutputError as exc:
            print(str(exc), file=sys.stderr)
            return 5

    sys.stdout.write(json.dumps(envelope, indent=2) + "\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())