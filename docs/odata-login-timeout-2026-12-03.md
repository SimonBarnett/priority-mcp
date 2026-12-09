# OData login precheck timeouts — 2026-12-03

Covering note for a wobbly Medatech OData login on the Priority Agent launcher.
The ERP host was answering. The failures are the launcher `HttpClient` canceling
its own request after 60 seconds (`ODataCustomerFetcher.DefaultTimeoutSeconds`,
FR #953 retry path in `launcher/Program.cs`).

No passwords, tokens, or Authorization headers are in this note.

## What the operator saw

Launcher 2.0.13, start 12:31:13 local, log
`%LOCALAPPDATA%\PriorityAgent\logs\launcher-20261203.log`.

The interactive precheck prints the allowlisted web URL and company, then
`ODataCustomerFetcher.CheckAsync` GETs `{base}/tabula.ini/{company}/` with HTTP
Basic. On timeout the launcher logs the exception and offers Retry / Cancel.
Five retries failed. About 23 minutes later the same process continued and
loaded customers.

## Launcher log (2026-12-03)

```
12:31:13 Priority Agent launcher 2.0.13
12:31:13 === start args: --model grok-4.7 --context 256 --effort low
12:31:13 [PASS] skills from hosted MCP https://priority-mcp.ntsa.uk/mcp (no priority-mcp git clone)
12:31:20 OData https://priority.medatecherp.co.uk
12:31:20 Priority company live
12:32:20 ERROR OData connection failed: The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing.
12:33:36 ERROR OData connection failed: The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing.
12:34:41 ERROR OData connection failed: The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing.
12:39:24 ERROR OData connection failed: The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing.
12:40:54 ERROR OData connection failed: The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing.
13:04:25 [2] Customers from /bob/v1/gitcust
13:04:26 customers from /gitcust (14, tasks 27)
13:04:26 [PASS] 14 customer(s) from /gitcust
13:04:26 phase list_customers duration_ms=282 count=14
```

Gaps between the ERROR lines are the 60-second client budget plus the time to
choose Retry. The 13:04 customer fetch is the same process after the precheck
eventually succeeded. The operator confirmed the connection worked again after
that.

## Same pattern the day before

`launcher-20261202.log` (times local). Each block is `Priority company live`,
then one or more 60-second `HttpClient.Timeout` errors, then a later `[PASS]`
and `RESULT: PASS` for that launch:

| First ERROR | Following PASS |
|---|---|
| 03:06:07 | 03:16:08 customers from /gitcust; 03:16:39 working directory; `RESULT: PASS` at 03:21:57 on the next launch |
| 12:42:46 (three errors through 12:44:52) | 12:49:11 customers; `RESULT: PASS` |
| 13:41:07 | 13:43:49 customers; `RESULT: PASS` |
| 16:02:25 | later PASS the same day (same error text) |

So this is repeatable across launches, not a single dead service window.

## Host was up during the 12:31 failure

Unauthenticated probes from the same machine while the launcher was still in
the timeout loop (about 12:43 local):

| URL | Result | Time |
|---|---|---|
| `https://priority.medatecherp.co.uk/` | HTTP 200 | 561 ms |
| `https://priority.medatecherp.co.uk/odata/` | HTTP 401 | 32 ms |
| `https://priority.medatecherp.co.uk/odata/Priority/` | HTTP 401 | 26 ms |
| `https://priority.medatecherp.co.uk/odata/Priority/$metadata` | HTTP 401 | 29 ms |

401 on `/odata/` is the service refusing an anonymous call. It is not a
connect timeout and not the launcher's authenticated
`/odata/Priority/tabula.ini/live/` GET. That authenticated call is the one
that sat until `HttpClient.Timeout`.

## Why this is our end

- The error text is `The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing.` The client aborted. Priority did not return 401/403/500 on those five lines.
- Other URLs on the same host answered in well under a second at the same time.
- A later attempt in the same process succeeded and `/gitcust` returned in 282 ms.
- `PRIORITY_AGENT_ODATA_TIMEOUT_SEC` can raise the budget (5–180, default 60) but nothing in this log shows it was set. The default 60-second budget is what fired.
- FR #953 already turns this exception into Retry / Cancel instead of a hard exit. The log is that path working, then the endpoint answering on a later try.

## Not in this note

- No change to the timeout default.
- No SQL or `USERSB.REST` result. The OData precheck failed before a dictionary query, and it later succeeded without a privilege change.
