# ask.ntsa.uk — SC hours as SimonB (D4)

Posts one billable hours line to `TRANSORDER_q` after an ask iteration. Employee is always **`SimonB`**. Billable minutes use the locked formula from the product vision.

## Formula (LOCKED)

```text
billable_minutes = 15 + 15 * floor(wall_clock_minutes / 3)
```

`QUANT` on the OData POST is hours with Priority `DECIMAL=3` (shifted integer): `round((billable_minutes / 60) * 1000)`.

## SC link

1. OData GET `DOCUMENTS_Q` for the service call (`TYPE=Q`).
2. Require `PROJDOCNO` on the call (booking project).
3. POST `TRANSORDER_q` with `USERLOGIN=SimonB`, `DOCNO`/`TYPE=Q` (service call), `PROJDOCNO`, `PDES`, and `QUANT`.

## CLI

```powershell
cd ask
python -m ask_ntsa.post_hours --sc SC263625 --wall-minutes 7
```

Optional: `--work-date 2026-12-05`, `--pdes "Custom text"` (truncated to 60 chars).

Exit codes: `0` success; `2` config/validation error.

## Tests

```powershell
python -m pytest -q tests/test_fr865_ask_d4.py
```

## Issues

Digest SimonBarnett/priority-mcp#865; children #882, #883.