# Checklist: airc vendor-bump before prepare default switch (FR #849)

**Parent:** [feature-request-priority-wcf-verbs-2026-11-26.md](./feature-request-priority-wcf-verbs-2026-11-26.md) (D1 #838)  
**Depends-on:** priority-mcp #834 / #838; bobiverse [D5 #10026](https://github.com/SimonBarnett/bobiverse/issues/10026) (vendor pin) before [D5 #10029](https://github.com/SimonBarnett/bobiverse/issues/10029) (retire SOAP/WINRUN prepare defaults).

## Rule (CAST IRON)

Bobiverse must **not** switch airc `PRIORITY prepare*` defaults to the thin vendored CLI until a merged bobiverse PR has bumped the `airc/priority-worker` pin to a **released** priority-mcp tag/SHA that includes the prepare contract. Flipping defaults first strands hosts on SOAP/WINRUN while agents assume `priority-wcf.mjs` JSON — or the reverse.

Today the live default path remains Python SOAP + `prepare-form` Web SDK scripts ([bobiverse airc-priority-client](https://github.com/SimonBarnett/bobiverse/blob/main/airc/docs/airc-priority-client.md)). The thin CLI is source-of-truth in this repo (`v2/apps/priority-saas-wcf`); bobiverse vendors it per #10026.

## Ordered checklist

| Step | Where | Action | Done when |
|------|--------|--------|-----------|
| **1. Tag** | priority-mcp | Merge prepare/CLI changes (D1 #847 / #848). Green CI. Cut an immutable git tag on the commit that ships `priority-wcf.mjs` + locked `priority-web-sdk` (see #845). Note tag name and full SHA in the release. | Tag exists; SHA recorded |
| **2. Vendor** | bobiverse | Open FR for #10026: vendor that **exact tag or SHA** into `airc/priority-worker` (copy tree / pin file / pack script — follow the vendor procedure doc when #845 lands). Run bobiverse `airc/tests` and vendored `npm test` in the pinned app. **Merge vendor PR before any default-switch PR.** | `airc/priority-worker` pin == step 1 SHA; tests green on main |
| **3. Flip default** | bobiverse | Only after step 2 is on the branches you will ship: implement #10027 (PRIORITY verbs call vendored CLI) and #10029 (retire SOAP/WINRUN as **default** prepare). MSI or documented hotpatch to fleet. | Default prepare uses vendored CLI; legacy path removed or opt-in only |

## Fail-when (MRB)

- Default-switch or #10029 merges **before** the #10026 vendor pin that contains the tagged CLI.
- Two different SHAs marketed as “current” (priority-mcp tag ≠ airc vendor pin).
- Fleet MSI ships new defaults without the vendored `priority-wcf` payload from step 2.

## Related

- Verb contract: [wcf-cli-verb-contract.md](./wcf-cli-verb-contract.md)
- FR index: [fr-index-priority-wcf-verbs-2026-11-26.md](./fr-index-priority-wcf-verbs-2026-11-26.md) (#849)