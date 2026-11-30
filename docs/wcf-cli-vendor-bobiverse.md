# Vendor procedure: thin WCF CLI → bobiverse `airc/priority-worker`

**FR #845** — contract version 1

Canonical URL: https://github.com/SimonBarnett/priority-mcp/blob/main/docs/wcf-cli-vendor-bobiverse.md

**Source of truth:** `v2/apps/priority-saas-wcf/` (`bin/priority-wcf.mjs`, verb contract in `docs/wcf-cli-verb-contract.md`).

**Vendored copy:** SimonBarnett/bobiverse `airc/priority-worker/` (fleet relay; CredMan on-prem). Bobiverse FR [#10026](https://github.com/SimonBarnett/bobiverse/issues/10026) owns the actual vendor bump PR.

## `priority-web-sdk` pin (exact semver)

The CLI package **must** pin an exact `priority-web-sdk` version in `package.json` and `package-lock.json` — no `^`, `~`, or range prefixes.

| File | Requirement |
|------|-------------|
| `v2/apps/priority-saas-wcf/package.json` | `"priority-web-sdk": "<exact>"` (e.g. `3.0.39`) |
| `v2/apps/priority-saas-wcf/package-lock.json` | root + `node_modules/priority-web-sdk` resolve to the same exact version |

CI enforces the pin: `tests/test_fr845_priority_web_sdk_pin.py` and `v2/apps/priority-saas-wcf/tests/fr-845-sdk-pin.test.mjs`.

When Medatech ships a new SDK you intentionally adopt, bump **only** after smoke against your tenants; commit the pin + lock together (`npm install` in `v2/apps/priority-saas-wcf`).

## Release tag (priority-mcp)

After the pin and tests are green on `main`:

1. Note the **git commit SHA** (or merge commit) that carries the vendor pin + CLI tree you want bobiverse to copy.
2. Optional but recommended: create an annotated tag on that commit for humans and bobiverse checklists, e.g. `wcf-cli-0.1.0` (increment when verb contract or SDK pin changes materially).
3. Record in the bobiverse vendor PR: **tag or SHA**, **exact `priority-web-sdk` version**, and **CLI package version** (`priority-saas-wcf` `package.json` `"version"` field).

Do not retag an old commit after the pin moves forward.

## Vendor into `airc/priority-worker` (bobiverse)

Perform in a bobiverse job worktree (not the live install root). High-level checklist:

1. **Sync from priority-mcp** at the tagged SHA (or the merge commit you recorded):
   - Copy the CLI tree: `v2/apps/priority-saas-wcf/` → `airc/priority-worker/wcf-cli/` (or the path your active bobiverse FR defines — today the relay still vendors SDK + scripts under `airc/priority-worker/`; align with [#10026](https://github.com/SimonBarnett/bobiverse/issues/10026)).
   - Copy shared schema if verbs changed: `schemas/wcf-cli-reply.schema.json`.
2. **Match SDK pin:** `airc/priority-worker/package.json` must use the **same exact** `priority-web-sdk` version as priority-mcp (run `npm ci` / `npm install` there; commit lockfile).
3. **Run bobiverse + priority-mcp tests** that touch `airc/priority-worker` (vendor pin tests, pack staging tests).
4. **Pack / MSI:** only after vendor tests pass — follow `Pack-BobiverseRelease.ps1` staging rules for `airc/priority-worker`.
5. **Default switch:** do **not** flip airc prepare defaults to the thin CLI until bobiverse has vendored the pin **and** priority-mcp docs checklist [#849](https://github.com/SimonBarnett/priority-mcp/issues/849) is satisfied.

## When to file a new FR

File a priority-mcp FR (and usually a matching bobiverse vendor FR) when any of these change:

- Verb names, flags, stdout JSON envelope, or exit codes (`docs/wcf-cli-verb-contract.md`, `schemas/wcf-cli-reply.schema.json`).
- Allowlist / auth shapes consumed by relay hosts.
- Intentional `priority-web-sdk` pin bump (behaviour or ABI risk).

Cosmetic doc-only edits in priority-mcp do not require a bobiverse vendor bump unless operators rely on the copied tree for runtime.

## Related

- Verb contract: `docs/wcf-cli-verb-contract.md`
- Vision index: `docs/feature-request-priority-wcf-verbs-2026-11-26.md`
- Parent digests: #834, #835
- Bobiverse relay: #10025, #10026, #10027