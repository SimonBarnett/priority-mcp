---
name: priority-medatech-work
description: >-
  Read one Medatech Priority customer or work item into a fixed JSON shape.
  Use when a new customer repo or SC/SO folder needs CUSTNAME, the booking
  project, and WBS from Medatech live, or when the user says Get-MedatechWork.
---

# Medatech Priority customer and work read

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.

Grab from catalog MCP `https://priority-mcp.ntsa.uk/mcp` (`get_skill` with `name=priority-medatech-work`).
Run the script from a clone of this repo. The catalog host does not call Priority.

## Command

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id SC263625
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id SO260184
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id CS000243
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechWork.ps1 -Id PR21000035
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Get-MedatechOrderContact.ps1 -Id SO260184
```

`-IncludeDialogue` adds the service-call internal dialogue as plain text, capped at 2000 characters.

`Get-MedatechOrderContact.ps1` is SO-only: contact `NAME` from `ORDERS`, then `EMAIL` from `PHONEBOOK` (name + customer) or `CUSTOMERS(...)/CUSTPERSONNEL_SUBFORM`. Success JSON includes `source` `PHONEBOOK` or `CUSTPERSONNEL_SUBFORM`.

## Fixed route

| Item | Value |
| --- | --- |
| OData base | `https://priority.medatecherp.co.uk/odata/Priority/tabula.ini/live` |
| CredMan target | `CE/Priority/Medatech` |
| Username | the CredMan username (session login, for example `SimonB`) |
| Password | CredMan only. Never printed, logged, or committed. |
| Auth | HTTP Basic |

Do not use a customer cloud token, a WCF allowlist row, or a guessed company path for this read. Those are the customer's own Priority. Customer and work identity for a new repo live in Medatech Priority.

## Id to entity

| Prefix | Entity | Filter |
| --- | --- | --- |
| `CS` | `CUSTOMERS` | `CUSTNAME eq '...'` |
| `SC` | `DOCUMENTS_Q` | `DOCNO eq '...' and TYPE eq 'Q'` |
| `SO` | `ORDERS` | `ORDNAME eq '...'` |
| `PR` | `DOCUMENTS_p` | `DOCNO eq '...' and TYPE eq 'p'` |

One row. Zero rows is not found. Two rows is an error.

After a service call, the booking project is `PROJDOCNO`. After a sales order, the booking project is `ORDERS.DOCNO` (the order number itself is `ORDNAME`). The project row is then `DOCUMENTS_p`. The customer row is `CUSTOMERS` for that `CUSTNAME`.

## Fields written to a customer repo

| JSON | Repo |
| --- | --- |
| `customer.CUSTNAME`, `customer.CUSTDES`, `customer.OWNERLOGIN` | `company.md` |
| `priority_project` | `project.md` `priority_project` and `company.md` booking project |
| `wbs` | `project.md` `wbs` |

`wbs` is `ORDERS.ZEMG_WBS` when that value is present. Service calls and projects have no WBS column. Leave the repo field blank when `wbs` is null. Do not invent `1`. For a service-call-only read (FR #932), agents call `Get-MedatechWork.ps1 -Id SC…` and expect `wbs` null on success JSON. For a booking-project read (FR #933), call `-Id PR…` and expect `wbs` null on success JSON.

`$select` lists are fixed in the script. Do not add columns in a session. A new column needs a change to this skill and the script together.

## Exit codes

| Code | Meaning |
| --- | --- |
| 0 | One JSON object on stdout |
| 2 | Id shape rejected, or CredMan target missing |
| 3 | Work id not found, or OData HTTP error |

Stdout is the JSON only on success. Failures go to the error stream and do not include the password or the Authorization header.

## Do not

- POST, PATCH, or DELETE.
- Search with `contains`.
- Read `$metadata` on this path.
- Copy the password into `C:\passwords` from this tool. Connection files stay a separate step (`priority-customer-setup`).

## Job text is a second read

`Get-MedatechWork.ps1` returns identity: customer, booking project, WBS, status, dates. It does not return the specification. Do not widen `$select` in a session.

For a sales order, read these separately (still GET, still CredMan, still this OData base):

| What you need | Where it is |
| --- | --- |
| The design | Line remarks on `ORDERITEMS_SUBFORM` (`ORDERITEMSTEXT`) and the matching quotation line (`CPROFITEMSTEXT`) |
| Header remarks | `ORDERSTEXT_SUBFORM` and quotation `CPROFTEXT` are often standard terms, not the design |
| Customer PO | A reference on the order plus an `EXTFILES` attachment. It is often not a `PORDERS` row. `PORDERS?$filter=ORDNAME eq '<that reference>'` can return HTTP 400 |
| Quoted price | Use the order or quote line price. A custom price column holding `9999999.99` is a sentinel, not a price |
| Contact email | `tools/Get-MedatechOrderContact.ps1 -Id SO…` (`ORDERS.NAME` has no `EMAIL`) |

Do not `ConvertFrom-Json` the live `$metadata` document. It is large JSON CSDL and can contain duplicate entity names.
