# ask.ntsa.uk — per-iteration skill harvest (D5)

When a Cursor ask iteration learns a **repeatable Priority playbook**, harvest it to **`SimonBarnett/priority-mcp`** in the **same turn** as completion. Do not leave the lesson only in chat.

## CAST IRON

- **harvest every ask iteration** that learns a playbook (intake + optional PR via [`harvest-priority-skills`](../../.grok/skills/harvest-priority-skills/SKILL.md)).
- Use Bobiverse intake: `POST https://bob.ntsa.uk/bob/v1/intake` with `kind=harvest` and `repo=SimonBarnett/priority-mcp`.
- No secrets in title, body, or logs. Offline POSTs queue under `harvest-outbox/` for retry (`tools/Invoke-FomprepHarvest.ps1 -Flush` on the agent host).

## Completion hook

After writeback and hours for an iteration, call the completion helper. When `--learned-playbook` is set, intake runs; otherwise harvest is skipped with `no_playbook_learned`.

```powershell
cd ask
python -m ask_ntsa.complete_iteration --sc SC263625 --learned-playbook `
  --iteration-id "ask-2026-12-05-abc" `
  --summary "TTS restart fixed scheduled reports" `
  --lesson "Restart Tabula Task Scheduler service when tasks stop after logon failure"
```

Dry-run (CI / no network):

```powershell
python -m ask_ntsa.complete_iteration --sc SC99 --learned-playbook --summary "smoke" --dry-run
```

Direct harvest CLI (same payload builder):

```powershell
python -m ask_ntsa.harvest_playbook --sc SC99 --summary "smoke" --lesson "one line" --dry-run
```

Exit codes: `0` success or intentional skip; `2` validation / intake error.

## Tests

```powershell
python -m pytest -q tests/test_fr866_ask_d5.py
```

```powershell
powershell -NoProfile -File .\v2\tests\test-fr866-ask-harvest-docs.ps1
```

## Issues

Digest SimonBarnett/priority-mcp#866; children #884, #885.