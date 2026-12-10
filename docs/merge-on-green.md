# Merge on green (FR #247)

## Why `--auto` failed on PR #243

`GET /repos/SimonBarnett/priority-mcp` had `allow_auto_merge: true`, but
`main` had **no** branch protection (`GET .../branches/main/protection` = 404).
GitHub then refuses `enablePullRequestAutoMerge` with:

`Protected branch rules not configured for this branch`

## Required settings

| Setting | Value |
|---------|--------|
| Repo `allow_auto_merge` | true |
| `main` classic protection | present |
| Required approving reviews | 0 (PRs still required) |
| Required status checks | none (do not pin `validate`) |
| Force push / delete | disabled |
| Enforce admins | false |

Do not require the `validate` check from `.github/workflows/launcher-release.yml`.
That job only runs when launcher paths change.

## Apply / assert

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Assert-FomprepMainAutoMerge.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Assert-FomprepMainAutoMerge.ps1 -Apply
```

`-Apply` PUTs the protection JSON (needs admin). Assert-only is the default.

## MRB wire

`gh pr merge <n> --auto --merge` after PASS. On the GraphQL protection error,
comment `merge-on-green pending` and leave merge to the owner. Do not poll CI
**on main** waiting for auto-merge to finish.

### Validate on PR head (FR #1143)

`main` does **not** require the `validate` status check (path-filtered launcher
workflow). That does **not** mean MRB can merge a launcher-touching PR while
`validate` is still **QUEUED** or **IN_PROGRESS** on the PR head.

Incident: PR #1140 merged before `validate` finished; `main` shipped a missing
brace until #1141/#1142.

Before `gh pr merge` on a PR that changes `launcher/**`, `launcher.Tests/**`,
`tests/fixtures/shell-writer/**`, or `.github/workflows/launcher-release.yml`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\Wait-PrLauncherValidate.ps1 -PrNumber <n>
```

- Exit **0** — `validate` **SUCCESS**, or the PR does not touch launcher paths.
- Exit **1** — `validate` **FAILURE** (FIX; do not merge).
- Exit **2** — timed out while `validate` was still running (keep waiting or FIX).

Local `launcher.Tests` PASS does not replace waiting for CI when the workflow
ran on the PR head.

### Bypass paths (FR #1148)

The wait gate applies to **every** merge into `main`, not only MRB
`gh pr merge --auto`. Incidents:

- PR #1140 — merged while `validate` was **IN_PROGRESS** (FR #1143).
- PR #1147 — merged before `validate` **FAILURE** on FR-618 pins; `main` broke
  until #1149.

Owner merge, same-turn docs merge (`gh pr merge --merge` without `--auto`), and
any other path that skips MRB must still run `Wait-PrLauncherValidate.ps1` (or
`tools\Merge-PriorityPr.ps1 -PrNumber <n>`) when the PR touches launcher paths.

Docs-only policy (AGENTS.md rule 7) does **not** exempt launcher **build**
changes from the validate-head wait. Exception (FR #1152): edits that are
**only** `*.md` under `launcher/` or `launcher.Tests/` do not run the Launcher
release workflow (negated `paths` in `launcher-release.yml`; not `paths-ignore` on the same event). `Wait-PrLauncherValidate.ps1`
exits **SKIP** for those PRs so MRB and bypass merges do not TIMEOUT waiting
for a `validate` row that GitHub never schedules (incident: PR #1151,
`launcher/agent-rules.md` only).
