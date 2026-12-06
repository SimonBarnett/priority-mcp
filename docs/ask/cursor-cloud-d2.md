# ask.ntsa.uk — Cursor Cloud + MCP + SOFA + SDK (D2)

Digest SimonBarnett/priority-mcp#863; children #874–#879.

## Cursor session envelope

From `ask/` with deploy `web.config`:

```powershell
python -m ask_ntsa.run_cursor_job --sc SC99 --config web.config
```

Produces JSON with:

| Key | FR | Meaning |
|-----|-----|---------|
| `dispatch.model` | #874 | `AskCursorModel` from web.config (fail closed) |
| `dispatch.context_bundle` | #875 | D1 SC context without secrets |
| `dispatch.mcp_servers[].url` | #876 | Pinned `https://mcp.ntsa.uk/mcp` |
| `sofa` | #877 | Requires skill `bob-sofa` (Depends-on bobiverse#9143) |
| `sdk_search_url` | #878 | Only when `--sdk-search-url` passes allowlist |

## Agent output schema (#879)

```json
{
  "fix": "short proposed resolution",
  "suggestions": ["optional step …"],
  "clarifying_questions": ["question for customer …"]
}
```

Validate:

```powershell
python -m ask_ntsa.run_cursor_job --sc SC99 --config web.config --agent-output-file response.json
```

## Tests

From the repository root (`priority-mcp/`):

```powershell
python -m pytest -q tests/test_fr861_ask_d0.py tests/test_fr862_ask_d1.py tests/test_fr863_ask_d2.py
```

## bob-sofa (#877)

**Depends-on:** SimonBarnett/bobiverse#9143 (digest closed; skill `bob-sofa` on the Bob skill DAG).

| Situation | Action |
|-----------|--------|
| `bob-sofa` resolvable (`get_skill` / agent skills) | Load skill; search SOFA per bob-sofa playbook |
| Skill missing on seat | `sofa_skill_requirement(sofa_available=False)` → status `skipped`; no invented API answers |

Envelope field `sofa` comes from `sofa_skill_requirement()` in `ask/ask_ntsa/sofa_skill.py` (pinned skill id `bob-sofa`).