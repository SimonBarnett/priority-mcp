"""CLI: build deterministic SC context JSON from deploy web.config."""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from .config import AskConfigError
from .sc_context import ScContextError, build_sc_context_from_config, context_for_log


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Build ask.ntsa.uk SC context JSON from Medatech OData.")
    parser.add_argument("--sc", required=True, help="Service call id (SCnnn or digits)")
    parser.add_argument(
        "--config",
        type=Path,
        default=Path("web.config"),
        help="Path to deploy web.config (default: ./web.config beside cwd)",
    )
    parser.add_argument(
        "--log-safe",
        action="store_true",
        help="Apply redaction helper before writing stdout (never prints passwords).",
    )
    args = parser.parse_args(argv)
    try:
        ctx = build_sc_context_from_config(args.sc, args.config)
    except AskConfigError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    except ScContextError as exc:
        print(str(exc), file=sys.stderr)
        return 3 if exc.code == "sc_not_found" else 2
    payload = context_for_log(ctx) if args.log_safe else ctx
    sys.stdout.write(json.dumps(payload, indent=2) + "\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())