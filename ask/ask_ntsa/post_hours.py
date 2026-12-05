"""CLI: post ask.ntsa.uk billable hours for an SC as SimonB via OData."""
from __future__ import annotations

import argparse
import json
import sys
from datetime import date
from pathlib import Path

from .config import AskConfigError
from .sc_hours import ScHoursError, post_sc_hours_from_config


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Post billable hours for a service call (TRANSORDER_q) as employee SimonB."
    )
    parser.add_argument("--sc", required=True, help="Service call id (SCnnn or digits)")
    parser.add_argument(
        "--wall-minutes",
        type=int,
        required=True,
        help="Wall-clock minutes for this ask iteration (billing formula applied)",
    )
    parser.add_argument(
        "--work-date",
        help="Optional ISO date (YYYY-MM-DD) for CURDATE on the hours line",
    )
    parser.add_argument("--pdes", help="Optional PDES override (max 60 chars after truncate)")
    parser.add_argument(
        "--config",
        type=Path,
        default=Path("web.config"),
        help="Path to deploy web.config (default: ./web.config beside cwd)",
    )
    args = parser.parse_args(argv)
    work_date: date | None = None
    if args.work_date:
        try:
            work_date = date.fromisoformat(args.work_date)
        except ValueError:
            print("work-date must be YYYY-MM-DD", file=sys.stderr)
            return 2
    try:
        result = post_sc_hours_from_config(
            args.sc,
            args.wall_minutes,
            args.config,
            work_date=work_date,
            pdes=args.pdes,
        )
    except AskConfigError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    except ScHoursError as exc:
        print(str(exc), file=sys.stderr)
        return 2
    sys.stdout.write(json.dumps(result, indent=2) + "\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())