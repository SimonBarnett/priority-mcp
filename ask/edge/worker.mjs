/**
 * Cloudflare Worker stub for ask.ntsa.uk (D0).
 * Bind ASK_ORIGIN to the IIS/container host in wrangler.toml at deploy time.
 */

const HEALTH_PATH = "/health";
const SC_PATH = "/v1/sc";

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
  if (url.pathname === HEALTH_PATH) {
    if (env.ASK_ORIGIN) {
      const origin = new URL(HEALTH_PATH, env.ASK_ORIGIN);
      return fetch(origin.toString(), { method: "GET" });
    }
    return Response.json({ ok: true, service: "ask.ntsa.uk", edge: "stub" });
  }
  if (url.pathname === SC_PATH && request.method === "POST") {
    if (!env.ASK_ORIGIN) {
      return Response.json(
        { ok: false, error: "origin_unconfigured", message: "Set ASK_ORIGIN" },
        { status: 503 },
      );
    }
    const origin = new URL(SC_PATH + url.search, env.ASK_ORIGIN);
    return fetch(origin.toString(), {
      method: "POST",
      headers: request.headers,
      body: request.body,
    });
  }
  return Response.json({ ok: false, error: "not_found" }, { status: 404 });
  },
};