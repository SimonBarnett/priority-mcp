# ask.ntsa.uk — Cloudflare edge (D0)

Pinned in CI via `tests/test_fr861_ask_d0.py` (docs + `ask/edge/worker.mjs`).

## Hostname

- **Public:** `https://ask.ntsa.uk`
- **Activation:** `POST https://ask.ntsa.uk/v1/sc`
- **Health:** `GET https://ask.ntsa.uk/health`

## DNS

Create a **proxied** CNAME for `ask.ntsa.uk` to the ask origin. Details: `ask/edge/README.md`.

## Edge vs origin

Cloudflare terminates TLS and (optionally) runs `ask/edge/worker.mjs` before forwarding to the origin that hosts `ask/ask_ntsa` (IIS or `python -m ask_ntsa.serve` for dev).

Deploy secrets and Medatech/Cursor settings stay in **`web.config`** on the origin only; see `ask/web.config.example`.