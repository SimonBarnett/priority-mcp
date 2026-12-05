"""CLI: SC iteration completion hook (harvest when a playbook was learned)."""
from __future__ import annotations

import argparse
import json
import sys

from .sc_context import ScContextError
from .sc_harvest import ScHarvestError, complete_sc_iteration_harvest


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Complete one ask.ntsa.uk SC iteration; harvest on learned playbook."
    )
    parser.add_argument("--sc", required=True, help="Service call id")
    parser.add_argument(
        "--learned-playbook",
        action="store_true",
        help="When set, POST kind=harvest to Bobiverse intake for priority-mcp",
    )
    parser.add_argument(
        "--no-learned-playbook",
        action="store_true",
        help="Explicit skip (default when neither playbook flag is set)",
    )
    parser.add_argument("--summary", default="", help="Short harvest summary (required when learning)")
    parser.add_argument("--lesson", help="One-line playbook lesson for intake body")
    parser.add_argument("--iteration-id", help="Caller idempotency / trace id for this iteration")
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="Build intake JSON only; do not POST",
    )
    args = parser.parse_args(argv)
    learned = bool(args.learned_playbook and not args.no_learned_playbook)
    try:
        result = complete_sc_iteration_harvest(
            args.sc,
            learned_playbook=learned,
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
    harvest = result.get("harvest") or {}
    if harvest.get("skipped"):
        return 0
    return 0 if result.get("ok") else 2


if __name__ == "__main__":
    raise SystemExit(main())