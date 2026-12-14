---
name: hours-correct
description: >-
  Fix or withdraw a webhook hours entry without double counting; supersede prior ids rather than posting a second copy.
  Use when /hours-correct or matching hours webhook workflow.
---

# Hours correct

Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.
Harvest routing: generic Priority / fleet-hours lessons stay in this repo; customer-level lessons go to the customer repo (e.g. SimonBarnett/ce-priority); project-level lessons go to the project repo (e.g. SimonBarnett/ce-priority `dayworks/`; Day Works moved there from SimonBarnett/ce-dayworks on 2026-10-09).

Webhook (SimonBarnett/bobiverse#3450): `POST https://bob.ntsa.uk/bob/v1/hours` create; `POST .../hours/{id}/heartbeat|close|withdraw`; `GET .../hours` list/summary/export. Europe/London day boundaries. Idempotency via `idempotency_key`. Reject credential fields. Never log bodies or print secrets (including Priority OData passwords).


**When:** An entry is wrong, duplicated, or must be withdrawn before drafting.

## Purpose

Fix or withdraw without double counting.

## Steps

1. For an **open** entry, re-`POST` the same `idempotency_key` with corrected
   `customer`, `project`, `description`, or related fields (FR #1229). Closed or
   withdrawn rows ignore replay field changes; use `supersedes: <id>` or
   `POST .../withdraw` instead.
2. Never post a second independent copy of the same work window.
3. Recompute day totals (Europe/London) before and after; they must reflect a
   single corrected value.

## Done

Day totals before and after show one corrected value; no duplicate open/closed
pairs for the same idempotency key.

