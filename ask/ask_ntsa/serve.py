"""Minimal stdlib HTTP server for local smoke (not production IIS)."""
from __future__ import annotations

import argparse
import json
from http.server import BaseHTTPRequestHandler, HTTPServer
from urllib.parse import urlparse

from .sc_route import handle_health, handle_post_v1_sc


class AskHandler(BaseHTTPRequestHandler):
    def log_message(self, format: str, *args) -> None:  # noqa: A003
        return

    def _send_json(self, status: int, payload: dict) -> None:
        body = json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self) -> None:  # noqa: N802
        parsed = urlparse(self.path)
        if parsed.path.rstrip("/") == "/health":
            status, payload = handle_health()
            self._send_json(status, payload)
            return
        self._send_json(404, {"ok": False, "error": "not_found"})

    def do_POST(self) -> None:  # noqa: N802
        parsed = urlparse(self.path)
        if parsed.path != "/v1/sc":
            self._send_json(404, {"ok": False, "error": "not_found"})
            return
        length = int(self.headers.get("Content-Length", "0") or 0)
        body = self.rfile.read(length) if length else b""
        status, payload = handle_post_v1_sc(body=body, query=parsed.query)
        self._send_json(status, payload)


def main() -> None:
    parser = argparse.ArgumentParser(description="ask.ntsa.uk local server")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8787)
    args = parser.parse_args()
    server = HTTPServer((args.host, args.port), AskHandler)
    print(f"ask.ntsa.uk stub on http://{args.host}:{args.port}")
    server.serve_forever()


if __name__ == "__main__":
    main()