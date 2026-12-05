"""LOCKED ask.ntsa.uk billable minutes from wall-clock time (digest D4 / FR #882)."""

from __future__ import annotations


def billable_minutes(wall_clock_minutes: int) -> int:
    """billable_minutes = 15 + 15 * floor(wall_clock_minutes / 3)."""
    if wall_clock_minutes < 0:
        raise ValueError("wall_clock_minutes must be non-negative")
    return 15 + 15 * (wall_clock_minutes // 3)


def minutes_to_odata_quant(billable_mins: int) -> int:
    """TRANSORDER QUANT: hours with DECIMAL=3 (shifted integer)."""
    if billable_mins < 0:
        raise ValueError("billable_mins must be non-negative")
    hours = billable_mins / 60.0
    return int(round(hours * 1000))