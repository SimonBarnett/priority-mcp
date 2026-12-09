/**
 * Local execute MCP: thin WCF CLI verbs (prepare/form/proc/table/interface).
 * Hosted catalog at https://priority-mcp.ntsa.uk is grab-only — no WCF login there.
 */
import {
  WCF_MCP_TOOLS,
  callWcfMcpTool,
} from '../../../apps/priority-saas-wcf/lib/mcp-tools.mjs';

function text(s, isError = false) {
  return { content: [{ type: 'text', text: s }], isError };
}

function json(obj, isError = false) {
  return text(JSON.stringify(obj, null, 2), isError);
}

async function callTool(name, args) {
  const result = callWcfMcpTool(name, args || {});
  if (name === 'get_skill' && result.ok && result.skillMd) {
    return text(result.skillMd);
  }
  const isErr = result.ok === false || result.reason === 'cli_no_json' || result.reason === 'unknown_tool';
  return json(result, isErr);
}

function handle(msg) {
  if (!msg || msg.jsonrpc !== '2.0' || !msg.method) {
    return { jsonrpc: '2.0', id: msg && msg.id, error: { code: -32600, message: 'invalid request' } };
  }
  const { id, method, params } = msg;
  if (method === 'initialize') {
    return {
      jsonrpc: '2.0',
      id,
      result: {
        protocolVersion: '2024-11-05',
        capabilities: { tools: {} },
        serverInfo: { name: 'priority-saas-wcf-local', version: '1.0.0' },
        instructions:
          'Use list_instances then wcf_* tools. Same JSON as bin/priority-wcf.mjs. Allowlist + C:\\passwords rules unchanged. Catalog https://priority-mcp.ntsa.uk is grab-only.',
      },
    };
  }
  if (method === 'notifications/initialized' || method === 'initialized') return null;
  if (method === 'ping') return { jsonrpc: '2.0', id, result: {} };
  if (method === 'tools/list') return { jsonrpc: '2.0', id, result: { tools: WCF_MCP_TOOLS } };
  if (method === 'tools/call') {
    return callTool(String(params && params.name), (params && params.arguments) || {}).then((result) => ({
      jsonrpc: '2.0',
      id,
      result,
    }));
  }
  return { jsonrpc: '2.0', id, error: { code: -32601, message: 'method not found: ' + method } };
}

function writeMsg(obj) {
  if (obj === null || obj === undefined) return;
  const buf = Buffer.from(JSON.stringify(obj), 'utf8');
  process.stdout.write('Content-Length: ' + buf.length + '\r\n\r\n');
  process.stdout.write(buf);
}

let buf = Buffer.alloc(0);
process.stdin.on('data', async (chunk) => {
  buf = Buffer.concat([buf, chunk]);
  while (true) {
    const headerEnd = buf.indexOf('\r\n\r\n');
    if (headerEnd < 0) break;
    const header = buf.slice(0, headerEnd).toString('utf8');
    const m = header.match(/Content-Length:\s*(\d+)/i);
    if (!m) {
      buf = buf.slice(headerEnd + 4);
      continue;
    }
    const len = Number(m[1]);
    const start = headerEnd + 4;
    if (buf.length < start + len) break;
    const body = buf.slice(start, start + len).toString('utf8');
    buf = buf.slice(start + len);
    let msg;
    try {
      msg = JSON.parse(body);
    } catch {
      continue;
    }
    const out = await handle(msg);
    writeMsg(out);
  }
});
process.stdin.resume();