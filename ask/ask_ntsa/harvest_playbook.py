"""CLI: file one ask iteration harvest to Bobiverse intake (wrapper around sc_harvest)."""
from __future__ import annotations

import argparse
import json
import sys

from .sc_context import ScContextError
from .sc_harvest import ScHarvestError, post_sc_harvest


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="POST ask.ntsa.uk per-iteration harvest to SimonBarnett/priority-mcp intake."
    )
    parser.add_argument("--sc", required=True)
    parser.add_argument("--summary", required=True)
    parser.add_argument("--lesson")
    parser.add_argument("--iteration-id")
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args(argv)
    try:
        result = post_sc_harvest(
            args.sc,
            summary=args.summary,
            lesson=args.lesson,
            iteration_id=args.iteration_id,
            dry_run=args.dry_run,
        )
    except ScContextError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    except ScHarvestError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    sys.stdout.write(json.dumps(result, indent=2) + "\n")
    return 0 if result.get("ok") else 2


if __name__ == "__main__":
    raise SystemExit(main())