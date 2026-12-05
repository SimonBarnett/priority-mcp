"""CLI: write ask.ntsa.uk agent response to SC internal comments via OData."""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from .config import AskConfigError
from .sc_writeback import ScWritebackError, write_agent_internal_from_config


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Append agent response to SC internal dialogue (INTERNALDIALOGTEXT_SUBFORM only)."
    )
    parser.add_argument("--sc", required=True, help="Service call id (SCnnn or digits)")
    parser.add_argument("--dedupe-key", required=True, help="Idempotency key for this ask response")
    parser.add_argument(
        "--body",
        help="Agent response plain text (or read from stdin when omitted)",
    )
    parser.add_argument(
        "--config",
        type=Path,
        default=Path("web.config"),
        help="Path to deploy web.config (default: ./web.config beside cwd)",
    )
    args = parser.parse_args(argv)
    body = args.body
    if body is None:
        body = sys.stdin.read()
    try:
        result = write_agent_internal_from_config(args.sc, body, args.dedupe_key, args.config)
    except AskConfigError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    except ScWritebackError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    sys.stdout.write(json.dumps(result, indent=2) + "\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())