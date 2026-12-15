---
name: harvest-priority-skills
description: >
  CAST IRON: /harvest files issues, feature requests, skills, and tools
  through Bob intake for SimonBarnett/priority-mcp. When other agent MCPs
  are loaded, /harvest also runs each of their harvest skills. Priority-generic
  formprep, hours, UAT, and Priority MCP playbooks only. Use for harvest
  skills, /harvest-priority-skills, or the honesty box. AUTOMATIC same-turn.
---

# Harvest Priority skills (`priority-mcp`)

## `/harvest` when several MCPs are loaded

`/harvest` runs this skill. When bob-mcp, jeeves-mcp, or plan-mcp is also loaded, run each of those harvest skills in the same turn. Each filing uses that MCP's own `-Repo`. Do not stop after the first intake. This skill still files only `SimonBarnett/priority-mcp`.

```powershell
.\scripts\Report-BobiverseIntakeIssue.ps1 -Repo SimonBarnett/priority-mcp -Kind issue -Title "short title" -Body "what / where / evidence / fix"
.\scripts\Report-BobiverseIntakeIssue.ps1 -Repo SimonBarnett/priority-mcp -Kind fr -Title "short title" -Body "goal / deliverable / test"
.\scripts\Report-BobiverseIntakeIssue.ps1 -Repo SimonBarnett/priority-mcp -Kind skill -Title "skill: book name" -Body "trigger, steps, owner"
.\scripts\Report-BobiverseIntakeIssue.ps1 -Repo SimonBarnett/priority-mcp -Kind issue -Title "tool: name" -Body "what the tool does, where it lives, gap or fix"
.\scripts\Invoke-BobiverseHarvest.ps1 -Repo SimonBarnett/priority-mcp -Summary "..." -Lesson "..." -Flush
```

The repo wrapper `tools\Report-FomprepIntakeIssue.ps1` defaults `-Repo` to `SimonBarnett/priority-mcp` and posts the same intake. Pass `-Kind issue`, `fr`, `skill`, or `harvest`. There is no `tool` kind.

`POST https://bob.ntsa.uk/bob/v1/intake`. A pull request does not replace the intake line.

Remote: `https://github.com/SimonBarnett/priority-mcp`.

Foundation bargain (book-wide): see `harvest-agent-skills` (honesty box /
Three Laws). This skill owns **Priority-generic** harvest paths in this repo.

## CAST IRON (Simon 2026-09-22 / honesty-box 2026-09-28)

**If you learn something new, harvest it back to the relevant repo.** Do not
leave a playbook only in a local `~/.grok/skills` or agent workflow folder.

**AUTOMATIC same-turn:** harvest before `!bored` / idle when this session
learned a repeatable Priority procedure or hit a wrong skill.

| Playbook | Repo | Harvest skill |
|----------|------|----------------|
| Priority-**generic** catalog, formprep, hours, UAT, OData, shell, Priority MCP (no CE install required) | `SimonBarnett/priority-mcp` | `harvest-priority-skills` (this file) |
| Clarkson Evans Priority instance / hardware / DBA / CE customisations | `SimonBarnett/ce-priority` | `.grok/skills/harvest-agent-skills` |
| CE Day Works **product** only | `SimonBarnett/ce-priority`, folder `dayworks/` (was `SimonBarnett/ce-dayworks`) | `dayworks/.grok/skills/harvest-agent-skills` |
| Fleet / build / MRB / Bob jobs | `SimonBarnett/agentic_build` | `harvest-agent-skills` |
| IRC wire, talk seats, SEAL, moot, file, dumb, invite-airc, Ergo, Watch-Bobiverse, Halloy | `SimonBarnett/agentic_irc` | harvest into that repo's `.grok/skills/` |
| Other skill products | that public repo | `.grok/skills/harvest-agent-skills/SKILL.md` |

**During the job, not later.** If this session learned a repeatable Priority
procedure (trigger, owner skill, hard rule), write or edit:

1. `docs/skill-sources/<area>/` - authoritative procedure body (Priority-generic).
2. `v2/apps/mcp-catalog/catalog/<skill-id>/SKILL.md` + `meta.json` - catalog leaflet.
3. Dated note under `docs/*-skill-harvest-YYYY-MM-DD.md` when the batch is material.
4. Run `tools/Sync-PriorityGrokSkills.ps1` so repo-root `.grok/skills` matches the catalog (Priority Agent CWD discovery).
5. Append `docs/skill-harvest-log.md`.

Commit on a **branch** and open a **PR**. Do not `git push origin main` for a
skill harvest. Empty harvest: **no git commit**.

### CAST IRON - Bobiverse intake (same-turn file path)

Every issue, feature request, skill, and tool for this MCP goes through Bob intake in the **same turn**, including when a branch and pull request also open. Intake is not a fallback. No GitHub account is required. Offline payloads queue and retry.

`POST https://bob.ntsa.uk/bob/v1/intake` with payload
`repo=SimonBarnett/priority-mcp` (and `kind` = `issue` | `fr` | `skill` |
`harvest`). Always pass an explicit `-Repo SimonBarnett/priority-mcp` when
using shared Bobiverse helpers (never omit `-Repo` so the filing lands on
bobiverse by accident).

Repo-local wrappers (default repo this product; scripts land in FR-004/FR-005):

```powershell
tools\Report-FomprepIntakeIssue.ps1 -Kind issue|fr|skill|harvest -Title "..." -Body "..."
tools\Invoke-FomprepHarvest.ps1 -Summary "..." -Lesson "..."
tools\Invoke-FomprepHarvest.ps1 -Flush
```

A branch and pull request may still land the playbook text. Intake remains mandatory in the same turn. Never put secrets in filings. Dual-mode CWD vs referred skillbook: `docs/skillbook-referral.md`.

## Scan

1. Local agent workflows / demo notes that encode Priority UI or OData steps.
2. Teammate harvest packs under `/workspace/*harvest*` on the box.
3. Gaps called out in `docs/skill-sources/README.md`.
4. Existing catalog skills - expand stubs; do not duplicate under a CE-only id.

## Write rules

- Priority-generic skill ids (`priority-*`). CE / Medatech hosts and project
  codes are **examples** in prose/config only - not the skill identity.
- Every catalog leaflet includes:
  `Foundation: harvest-priority-skills -> report back to https://github.com/SimonBarnett/priority-mcp.`
- No secrets, passwords, or live OData bases hardcoded.
- Do not invent ENAMEs or edit v1 Form Prep runners unless the FR says so.
- Keep hours handoff (`priority-hours-handoff-haitch`) distinct from timesheet
  skills (`priority-hours-*` entry/search/OData).
- CE DBA / hardware / install scripts -> `ce-priority` (`docs/dba/`), never
  re-land under `docs/skill-sources/dba/` here (pointer README only).

## Do not

- Commit "nothing found".
- Force-push, secrets, or `password=` assignments.
- Invent skills from noisy chat without a procedure.
- Claim ready for human UAT.
- Route IRC playbooks into this repo - those go to `agentic_irc`.
- Land content that **requires** a Clarkson Evans Priority installation.
## Medatech network corpus

Ops/SOP/install lessons live under docs/skill-sources/medatech-network/.
Agents must lazy-load via **priority-skill-dag** (	ools/priority-skill-dag/Resolve-SkillDag.ps1).
When harvesting a new ops procedure from that corpus, add/extend the matching priority-ops-* catalog skill and rebuild the DAG.


## Harvested lessons (intake)

<!-- harvest-tip:intake-in_ens_ed36fb620649 -->
- !build for priority-mcp needs .bobiverse/build.yml with machine flamingo, pack script scripts/Pack-PriorityAgentRelease.ps1, launcher suite only --- no bob/jeeves/airc MSI artifacts
<!-- harvest-tip:intake-in_20becb5de92a4642 -->
- With --no-gate, trust compileOk + prep file mtime; CLI ok:true when compileOk with gateSkipped:true, not prepare_gate_failed.
<!-- harvest-tip:intake-in_0d68fade75914eee -->
- Markdown-only launcher/*.md PRs skip Wait-PrLauncherValidate; validate workflow excludes !launcher/**/*.md
<!-- harvest-tip:intake-in_0d01738ee4ad45ff -->
- Re-offered closed FR: verify closing PR on origin/main, run launcher.Tests FR-928 pins, DONE merged lesson PR URL not a second implement PR.
<!-- harvest-tip:intake-in_c63fb94b26114d9a -->
- Duplicate intake lessons: check harvest-priority-skills harvest-tip comments before merging a second PR on the same FR session.
<!-- harvest-tip:intake-in_b4c7571f4e28440c -->
- Markdown-only launcher/*.md PRs: Wait-PrLauncherValidate SKIP via PathGate; do not TIMEOUT waiting for validate.
<!-- harvest-tip:intake-in_011ce6bd21ce4160 -->
- After merge, compare working tree to origin/main before re-editing FR docs; empty DICTIONARY_SQL.md was uncommitted damage not missing work.
<!-- harvest-tip:intake-in_13d95dc31e0e473b -->
- When spreading runPrepare into CLI ok(), strip result.ok and result.reason first; compileOk=ended && formprepErrs===0 even if walkOk false for :$. procedure warnings.
<!-- harvest-tip:intake-in_3fc6cf6440374a1b -->
- When finishing a closed FR on a mixed branch, restore .grok/skills if local diff regresses an earlier FR doc line before DONE.
<!-- harvest-tip:intake-in_cc67ec1e1bf64a45 -->
- When finishing closed FR on seat, confirm origin/main merge + run fr-1198 tests; skill-dag get_skill name may differ from repo slug.
<!-- harvest-tip:intake-in_cad06589e94b43a0 -->
- CONFLICTING intake harvest on harvest-agent-skills: keep-both s2 CHOOSE-FIELD and s3 PAR link bullets; merge main then gh pr merge --merge for docs-only skill PR.
<!-- harvest-tip:intake-in_ed9836a7e7304ad5 -->
- DIRTY intake siblings: fold origin/main keep all sN tips in order before merge; main may land s5 while s6 MRB runs.
<!-- harvest-tip:intake-in_745503d5e0d74f99 -->
- Closed FR on seat: confirm origin/main has tool + pytest green; live SO id when CredMan present; DONE outbox cites merged PR URL.
<!-- harvest-tip:intake-in_96e2d4ef6204446b -->
- Same-key POST on bob hours merges customer/project/description while status=open; closed rows immutable; no PATCH route.
<!-- harvest-tip:intake-in_0ab39ec7131c46e5 -->
- Closed FR on seat: confirm origin/main merge, pytest test_fr1217 green, live SO260184 PHONEBOOK when CredMan present; DONE cites PR 1216 not re-implement.
<!-- harvest-tip:intake-in_0090b03febc74aab -->
- Closed FR on seat: confirm both bobiverse API PR and priority-mcp agent docs merged before DONE; run test-fr1229-hours-replay-doc-pins.ps1
<!-- harvest-tip:intake-in_64ccd96ebe49403c -->
- Offline system catalog: SSMS CREATE TABLE-only script (490 tables) under docs/skill-sources/programming/system.sql; hostile gate is no DML rows and schema column names only for auth-related fields.
<!-- harvest-lessons-eof -->
