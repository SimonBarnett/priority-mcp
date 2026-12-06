# ask.ntsa.uk — agent output (FR #879)

Depends-on digest SimonBarnett/priority-mcp#863.

Cursor Cloud jobs must end with JSON matching **`schemas/ask-agent-output.schema.json`**. The Python parser trims whitespace and rejects unknown keys.

| Field | Required | Meaning |
|-------|----------|---------|
| `fix` | yes | Short proposed resolution for the service call |
| `suggestions` | yes (array) | Optional follow-up steps; `[]` allowed |
| `clarifying_questions` | yes (array) | Customer questions; `[]` allowed |

## Example

```json
{
  "fix": "Restart the Priority App and Redis services on the app server.",
  "suggestions": ["Confirm both services are set to automatic start."],
  "clarifying_questions": ["Is the environment on-prem or Priority Cloud?"]
}
```

## Parse and validate

```python
from ask_ntsa.agent_output import parse_agent_output, validate_agent_output

payload = validate_agent_output({...})
text = '{"fix": "...", "suggestions": [], "clarifying_questions": []}'
payload = parse_agent_output(text)
```

CLI (with D2 job envelope):

```powershell
python -m ask_ntsa.run_cursor_job --sc SC99 --config web.config --agent-output-file response.json
```

## CI

```powershell
python -m pytest -q tests/test_fr879_ask_agent_output.py
```