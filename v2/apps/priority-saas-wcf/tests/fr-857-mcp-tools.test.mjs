/**
 * FR #857: MCP tool schemas + dry invoke via thin CLI.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  WCF_MCP_TOOLS,
  argvForTool,
  callWcfMcpTool,
  cliBinPath,
  skillMarkdownPath,
} from '../lib/mcp-tools.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));

function mkAllowlist() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr857-'));
  const instances = path.join(dir, 'instances.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [
        {
          id: 'saas1',
          host: 'example.invalid',
          tenant: 'ten',
          company: 'CO',
          user: 'u@x.com',
          allowLive: false,
        },
      ],
    }),
  );
  return { dir, instances };
}

test('FR-857: CLI bin exists', () => {
  assert.ok(fs.existsSync(cliBinPath()));
});

test('FR-857: tool list covers prepare/form/proc/table/interface families', () => {
  const names = WCF_MCP_TOOLS.map((t) => t.name);
  assert.ok(names.includes('list_instances'));
  assert.ok(names.includes('wcf_prepare'));
  assert.ok(names.includes('wcf_form'));
  assert.ok(names.includes('wcf_proc'));
  assert.ok(names.includes('wcf_table'));
  assert.ok(names.includes('wcf_interface'));
  for (const t of WCF_MCP_TOOLS) {
    assert.equal(t.inputSchema.additionalProperties, false);
    assert.equal(typeof t.description, 'string');
  }
});

test('FR-857: argvForTool prepare form dry-run', () => {
  const envOrig = process.env.PRIORITY_SAAS_WCF_INSTANCES;
  const { instances } = mkAllowlist();
  process.env.PRIORITY_SAAS_WCF_INSTANCES = instances;
  const argv = argvForTool('wcf_prepare', {
    instance_id: 'saas1',
    kind: 'form',
    name: 'CUSTOMERS',
    dry_run: true,
  });
  assert.deepEqual(argv.slice(0, 5), ['prepare', 'form', '--instance', 'saas1', '--instances']);
  assert.ok(argv.includes('--dry-run'));
  assert.ok(argv.includes('CUSTOMERS'));
  process.env.PRIORITY_SAAS_WCF_INSTANCES = envOrig;
});

test('FR-857: dry invoke prepare form matches CLI envelope', () => {
  const envOrig = process.env.PRIORITY_SAAS_WCF_INSTANCES;
  const pwOrig = process.env.PRIORITY_PASSWORDS_ROOT;
  const { dir, instances } = mkAllowlist();
  process.env.PRIORITY_SAAS_WCF_INSTANCES = instances;
  process.env.PRIORITY_PASSWORDS_ROOT = dir;
  const started = Date.now();
  const result = callWcfMcpTool('wcf_prepare', {
    instance_id: 'saas1',
    kind: 'form',
    name: 'CUSTOMERS',
    dry_run: true,
  });
  const elapsed = Date.now() - started;
  assert.equal(result.ok, true);
  assert.equal(result.instanceId, 'saas1');
  assert.equal(result.verb, 'prepare.form');
  assert.equal(result.write, true);
  assert.ok(elapsed < 3000, `dry invoke must not login; took ${elapsed}ms`);
  process.env.PRIORITY_SAAS_WCF_INSTANCES = envOrig;
  process.env.PRIORITY_PASSWORDS_ROOT = pwOrig;
});

test('FR-857: dry invoke form columns', () => {
  const envOrig = process.env.PRIORITY_SAAS_WCF_INSTANCES;
  const { dir, instances } = mkAllowlist();
  process.env.PRIORITY_SAAS_WCF_INSTANCES = instances;
  process.env.PRIORITY_PASSWORDS_ROOT = dir;
  const result = callWcfMcpTool('wcf_form', {
    instance_id: 'saas1',
    action: 'columns',
    form: 'CUSTOMERS',
    dry_run: true,
  });
  assert.equal(result.ok, true);
  assert.equal(result.verb, 'form.columns');
  assert.equal(result.write, false);
  process.env.PRIORITY_SAAS_WCF_INSTANCES = envOrig;
});

test('FR-857: list_instances never returns embedded password', () => {
  const envOrig = process.env.PRIORITY_SAAS_WCF_INSTANCES;
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr857-bad-'));
  const instances = path.join(dir, 'instances.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [{ id: 'x', host: 'h', tenant: 't', company: 'c', user: 'u', password: 'nope' }],
    }),
  );
  process.env.PRIORITY_SAAS_WCF_INSTANCES = instances;
  const listed = callWcfMcpTool('list_instances', {});
  assert.equal(listed.count, 0);
  assert.match(listed.hint || '', /secret|forbidden|no_instances/i);
  process.env.PRIORITY_SAAS_WCF_INSTANCES = envOrig;
});

test('FR-857: skill leaflet path exists', () => {
  assert.ok(fs.existsSync(skillMarkdownPath()), skillMarkdownPath());
});