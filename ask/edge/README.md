# Cloudflare edge for ask.ntsa.uk

Public hostname **`ask.ntsa.uk`** terminates at Cloudflare, then forwards activation traffic to the ask app origin.

## DNS (operator)

| Type | Name | Content | Proxy |
|------|------|---------|-------|
| CNAME | `ask` | `<origin-hostname>` | Proxied (orange cloud) |

The origin hostname is the IIS or container host that serves `POST /v1/sc` and `GET /health`. Keep TLS at the edge (Cloudflare) unless internal policy requires full strict to origin.

## Worker stub

`worker.mjs` is a binding stub: health passthrough and a placeholder route table. Deploy with Wrangler when the origin URL is pinned; until then, DNS → origin direct is acceptable for D0 tests.

## Health

`GET https://ask.ntsa.uk/health` must return `{"ok":true,"service":"ask.ntsa.uk",...}` (see `ask_ntsa/sc_route.py`). Use this for edge and origin smoke checks.