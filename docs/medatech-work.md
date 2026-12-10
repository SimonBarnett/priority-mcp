# Medatech work read

`tools/Get-MedatechWork.ps1` is the only read for a new customer or work folder's Medatech identity.

Catalog skill: `priority-medatech-work`.

Confirmed on Medatech live, 2026-11-29, with CredMan `CE/Priority/Medatech`:

- `SC263625` is `DOCUMENTS_Q` type `Q` for `CS000243`. Booking project `PROJDOCNO` is `PR21000035`. No WBS column.
- `SO260184` is `ORDERS.ORDNAME`. `ORDERS.DOCNO` is the booking project `PR21000035`, not the order number. `ZEMG_WBS` was empty.
- `CS000243` is `CUSTOMERS.CUSTNAME`.
- `PR21000035` is `DOCUMENTS_p` type `p`.

Agents copy `priority_project` and `wbs` from the JSON into the work folder `project.md`. They copy the customer fields into `company.md`. They do not guess a WBS when the JSON value is null.

## Agent step — service call (FR #932)

1. Run `tools\Get-MedatechWork.ps1 -Id SC<digits>` (see `launcher/agent-rules.md` § Service call read).
2. On exit 0, parse JSON: `kind` is `SC`; `wbs` is null; booking project is `priority_project` (`PROJDOCNO`).
3. On exit 3, treat as not found (stderr only). Do not treat as a successful read.

This FR does not change traderscoffee `SC263625` notes; it only documents the agent call path.

## Agent step — booking project (FR #933)

1. Run `tools\Get-MedatechWork.ps1 -Id PR<digits>` (see `launcher/agent-rules.md` § Project read).
2. On exit 0, parse JSON: `kind` is `PR`; `wbs` is null; `priority_project` matches the project `DOCNO` (same id when the row exists).
3. Use the `project` object for `PROJDES`, `CUSTNAME`, and related fixed fields. Do not read WBS from this row.

Example id from live check above: `PR21000035`.

## Job text (2026-12-10)

The script's `$select` is identity only. The specification on a sales order is the line remarks (`ORDERITEMSTEXT`) and the quotation line remarks (`CPROFITEMSTEXT`). Header text subforms are often standard terms.

A customer PO reference on the order is often the PDF in `EXTFILES`, not `PORDERS.ORDNAME`. Filtering purchase orders by that reference can return HTTP 400.

Ignore a custom price column that holds `9999999.99`. That value is a sentinel.
