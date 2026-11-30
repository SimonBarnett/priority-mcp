# Dictionary edits: TAKE into Version Revision for DEV (FR #856)

**Parent (D4):** [Shell recording in the DEV loop](https://github.com/SimonBarnett/priority-mcp/issues/841)  
**Digest:** [feature-request-priority-wcf-verbs-2026-11-26.md](./feature-request-priority-wcf-verbs-2026-11-26.md) (#834)  
**Authority:** Eshbel / Priority SDK [Installing Your Customizations](https://prioritysoftware.github.io/sdk/Installing-Customizations); local mirror [SDK for Priority.md](./skill-sources/medatech-network/sop/SDK%20for%20Priority.md) (modification codes).

## Purpose

Agents using the thin WCF CLI (`create` / `prepare` / smoke verbs) can change dictionary state on a DEV instance. Those edits **do not reach another company** until they are recorded on **Revision Steps** (`UPGNOTES`), compiled with **Prepare Upgrade** into `system\upgrades\NN.sh`, and installed. This page lists which **TAKE\*** / **DBI** codes apply per entity kind so DEV work is not lost at compile time.

Shell discipline detail (TAKETRIG shape, re-prepare, install verify): [VERSION_REVISION.md](./skill-sources/programming/VERSION_REVISION.md).

## CAST IRON

1. **Book** a Version Revision (`UPGRADES`) and **link every shippable change** on `UPGNOTES` before compile.
2. **SQL or CLI dictionary patches** often leave **unlinked** rows (`UPGRADE = 0`) or **no row at all** (trigger text SQL). Flag or insert steps manually before Prepare.
3. **Prepare Upgrade** and **Install Upgrade** procedure ENAMEs come **only** from `v2/config/pin.json` (`PinComplete`). Never invent ENAMEs in docs, scripts, or agent chat.
4. **`prepare` success JSON is not shipping.** A prepared entity on DEV still needs the right TAKE steps and `priority-shell-compile` before the change is in `.sh`.

## TAKE rules by dictionary entity

Official names below are **UPGCODE** values from Priority SDK Ch.9 ("Explanation of the Modification Codes"). `UPGTYPE` numbers vary by build; use the code name when flagging Revision Steps.

### Table (physical dictionary / DDL)

| What changed | UPGCODE | Notes |
|--------------|---------|--------|
| New or altered table, column, key | **DBI** | Use Web-SDK / dictionary paths (FR #852+) where possible instead of ad-hoc MSSQL on SaaS. |
| Form uses a new column | **DBI** then **TAKEFORMCOL** | SDK ordering: flag **DBI** before form column lines that reference the new column. |

### Form

| What changed | UPGCODE | Notes |
|--------------|---------|--------|
| New form entity | **TAKESINGLEENT** | Finish entity work, then link; further column work yields separate **TAKEFORMCOL** lines. |
| Title, screen paint, entity header attrs | **TAKEENTHEADER** | |
| Column title, sort, join, width, etc. | **TAKEFORMCOL** | |
| Link to sub-level / subform | **TAKEFORMLINK** | |
| Trigger add/change | **TAKETRIG** | SQL edits to `FORMTRIGTEXT` do **not** auto-flag; insert manual step (`HOWCREATED=M`, see VERSION_REVISION.md). |
| Trigger message text | **TAKETRIGMSG** | |
| Direct activation on form | **TAKEDIRECTACT** | |
| Deletions (rare in DEV stubs) | **DELTRIG**, **DELFORMCOL**, **DELFORMLINK**, … | Pair with SDK deletion codes when removing shipped design. |

### Procedure

| What changed | UPGCODE | Notes |
|--------------|---------|--------|
| New procedure entity | **TAKESINGLEENT** | |
| Step text, parameters, queries | **TAKEPROCSTEP** | |
| Procedure messages | **TAKEPROCMSG** | |
| Procedure header / title | **TAKEENTHEADER** | |
| New **interface** used on a step | **TAKESINGLEENT** / **TAKEENTHEADER** on the interface **before** **TAKEPROCSTEP** | SDK: interface revision must appear **before** the procedure in the revision file when the step introduces a new interface. |

### Report

| What changed | UPGCODE | Notes |
|--------------|---------|--------|
| New report entity | **TAKESINGLEENT** | |
| Report column layout, sort, grouping | **TAKEREPCOL** | |
| Report header attrs | **TAKEENTHEADER** | |

### Interface (form load / INTERFACE dictionary)

Interfaces are dictionary **entities** (loads, BOM, etc.), not a separate UPGCODE family.

| What changed | UPGCODE | Notes |
|--------------|---------|--------|
| New or revised interface definition | **TAKESINGLEENT** and/or **TAKEENTHEADER** | Treat like other entities. |
| Referenced from a procedure step | (ordering) | Flag the interface lines **before** the procedure / **TAKEPROCSTEP** that consumes them. |

## DEV workflow tie-in (D4)

Typical CLI loop on a Z* DEV box:

1. **Create / edit** dictionary entity (`table` / `form` / `proc` / `report` / `interface` verbs) — see [wcf-cli-verb-contract.md](./wcf-cli-verb-contract.md).
2. **Prepare** the touched entity; fix `errors[]` until `ok: true`.
3. **Smoke** (`form start`, `proc start`, `report run`) where applicable (#850 / #851).
4. **TAKE** — book `UPGRADES`, link all `UPGNOTES` rows per tables above (child FR #855 may automate handoff).
5. **Compile** — [`priority-shell-compile`](../v2/plugins/priority-shell-compile/skills/priority-shell-compile/SKILL.md) (catalog skill name: `priority-shell-compile`). Runner pins only from `v2/config/pin.json`.
6. **Install** — `priority-shell-install`; then named Form Prep for forms whose triggers changed.

## Fail-when (MRB)

- `UPGRADES` booked with **zero** linked `UPGNOTES` while claiming the shell is ready (#841).
- Compile reported success but `.sh` lacks expected **DBI** / **TAKE\*** codes for the entities the agent edited.
- Agent cites a **Prepare Upgrade** ENAME not present in `v2/config/pin.json`.

## Related skills and docs

| Resource | Path |
|----------|------|
| Shell compile skill | `v2/plugins/priority-shell-compile/skills/priority-shell-compile/SKILL.md` |
| Catalog copy | `v2/apps/mcp-catalog/catalog/priority-shell-compile/SKILL.md` |
| Version revision discipline | `docs/skill-sources/programming/VERSION_REVISION.md` |
| Form engineering index | catalog `priority-form-engineering` / `priority-version-revision-discipline` |