# Medatech work read

`tools/Get-MedatechWork.ps1` is the only read for a new customer or work folder's Medatech identity.

Catalog skill: `priority-medatech-work`.

Confirmed on Medatech live, 2026-11-29, with CredMan `CE/Priority/Medatech`:

- `SC263625` is `DOCUMENTS_Q` type `Q` for `CS000243`. Booking project `PROJDOCNO` is `PR21000035`. No WBS column.
- `SO260184` is `ORDERS.ORDNAME`. `ORDERS.DOCNO` is the booking project `PR21000035`, not the order number. `ZEMG_WBS` was empty.
- `CS000243` is `CUSTOMERS.CUSTNAME`.
- `PR21000035` is `DOCUMENTS_p` type `p`.

Agents copy `priority_project` and `wbs` from the JSON into the work folder `project.md`. They copy the customer fields into `company.md`. They do not guess a WBS when the JSON value is null.
