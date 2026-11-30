/**
 * FR #850: form start smoke verb — structured rows/messages with mock session.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import os from 'node:os';
import { runFormStartSmoke, sdkMessagesToErrors } from '../lib/form.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(HERE, '..');
const BIN = path.join(ROOT, 'bin', 'priority-wcf.mjs');
const FIXTURE = path.join(ROOT, 'fixtures', 'reply-form-start-success.json');

function fakePriority(rowsPack, { onSearch } = {}) {
  return {
    formStart: async () => ({
      name: 'CUSTOMERS',
      columns: { CUSTNAME: { type: 'Char' } },
      setSearchFilter: async () => {
        onSearch?.();
      },
      getRows: async () => ({ CUSTOMERS: rowsPack }),
      endCurrentForm: async () => {},
    }),
  };
}

test('FR-850: sdkMessagesToErrors maps warning and error types', () => {
  const rows = sdkMessagesToErrors([
    { type: 'warning', message: 'w' },
    { type: 'error', message: 'e' },
    { type: 'information', message: 'i' },
  ]);
  assert.equal(rows.length, 3);
  assert.equal(rows[0].severity, 'Warning');
  assert.equal(rows[1].severity, 'Blocker');
  assert.equal(rows[2].severity, 'Info');
});

test('FR-850: runFormStartSmoke returns rows + messages on mock session', async () => {
  const session = { priority: fakePriority({ 1: { CUSTNAME: 'ACME' } }) };
  const instance = { company: 'DEVCO' };
  const r = await runFormStartSmoke(session, instance, 'CUSTOMERS');
  assert.equal(r.ok, true);
  assert.equal(r.form, 'CUSTOMERS');
  assert.equal(r.count, 1);
  assert.equal(r.rows[0].CUSTNAME, 'ACME');
  assert.ok(Array.isArray(r.columns));
  assert.equal(r.columns[0].name, 'CUSTNAME');
  assert.deepEqual(r.messages, []);
  assert.deepEqual(r.errors, []);
});

test('FR-850: runFormStartSmoke applies optional filter before getRows', async () => {
  let searchCalls = 0;
  const session = {
    priority: fakePriority({ 1: { CUSTNAME: 'X' } }, { onSearch: () => { searchCalls += 1; } }),
  };
  const filter = {
    or: 0,
    QueryValues: [{ field: 'CUSTNAME', fromval: 'X', toval: '', op: '=', sort: 0, isdesc: 0 }],
  };
  const r = await runFormStartSmoke(session, { company: 'DEVCO' }, 'CUSTOMERS', { filter });
  assert.equal(r.ok, true);
  assert.equal(searchCalls, 1);
});

test('FR-850: golden reply-form-start-success fixture shape', () => {
  const doc = JSON.parse(fs.readFileSync(FIXTURE, 'utf8'));
  assert.equal(doc.ok, true);
  assert.equal(doc.action, 'form.start');
  assert.ok(Array.isArray(doc.rows));
  assert.ok(Array.isArray(doc.messages));
  assert.ok(Array.isArray(doc.errors));
});

test('FR-850: CLI form start --dry-run resolves --name', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr850-'));
  const instances = path.join(dir, 'instances.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [
        {
          id: 'saas-dev',
          host: 'example.invalid',
          tenant: 'ten',
          company: 'DEVCO',
          user: 'u@x.com',
          allowLive: false,
          wcfUrl: 'https://example.invalid/wcf/service.svc',
        },
      ],
    }),
  );
  const run = spawnSync(
    process.execPath,
    [BIN, 'form', 'start', '--dry-run', '--instance', 'saas-dev', '--instances', instances, '--name', 'CUSTOMERS'],
    { encoding: 'utf8', cwd: ROOT, env: { ...process.env, PRIORITY_PASSWORDS_ROOT: dir } },
  );
  assert.equal(run.status, 0, run.stdout + run.stderr);
  const lines = String(run.stdout || '')
    .trim()
    .split('\n');
  const body = JSON.parse(lines[lines.length - 1]);
  assert.equal(body.ok, true);
  assert.equal(body.verb, 'form.start');
  assert.equal(body.write, false);
});