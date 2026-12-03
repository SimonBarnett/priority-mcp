# Priority ERP direct activation → ask.ntsa.uk

Service-call (SC) activations from Priority call **ask.ntsa.uk** with the SC number. No product UI (see `docs/mocks/ask/`).

## URL

```
POST https://ask.ntsa.uk/v1/sc
Content-Type: application/json
```

Alternate (query only, no body):

```
POST https://ask.ntsa.uk/v1/sc?sc=<SC_NUMBER>
```

## Sample JSON body

```json
{
  "sc": "SC123456"
}
```

Accepted keys in the body: `sc`, `SC`, `serviceCall`, `service_call`.

## Responses

| Status | Body | Meaning |
|--------|------|---------|
| 202 | `{"ok":true,"sc":"SC123456","status":"accepted"}` | SC queued for downstream processing (D1+) |
| 400 | `{"ok":false,"error":"sc_required",...}` | Missing or empty SC |

## Priority configuration (operator)

Point the ERP direct-activation URL template at `https://ask.ntsa.uk/v1/sc` and pass the live SC token from the form/trigger. Exact Priority menu paths are customer-specific; keep the HTTPS URL and JSON shape above.

## Related

- Vision: `docs/feature-request-ask-ntsa-vision-2026-11-26.md`
- App tree: `ask/README.md`