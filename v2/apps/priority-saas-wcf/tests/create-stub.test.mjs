/**
 * FR #853: stub create via generator forms (EFORM, EPROG, EREP, EINTER).
 * Offline mocks only — no live SaaS / no secrets.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import {
  STUB_TYPES,
  createEntityStub,
  resolveStubType,
  stubRowFields,
  validateStubName,
} from '../lib/entity-stub.mjs';
import { verbIsWrite } from '../lib/dry-run.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const BIN = path.join(ROOT, 'bin', 'priority-wcf.mjs');

const STUB_MATRIX = [
  { type: 'form', catalogForm: 'EFORM', name: 'ZFR853_FORM' },
  { type: 'procedure', catalogForm: 'EPROG', name: 'ZFR853_PROC' },
  { type: 'report', catalogForm: 'EREP', name: 'ZFR853_REP' },
  { type: 'interface', catalogForm: 'EINTER', name: 'ZFR853_IFACE' },
];

function fakeSession(catalogForm) {
  const calls = { formStart: 0, newRow: 0, fieldUpdate: 0, saveRow: 0, safeEnd: 0, fields: null };
  const form = {
    name: catalogForm,
    newRow: async () => {
      calls.newRow += 1;
    },
    fieldUpdate: async (f, v) => {
      calls.fieldUpdate += 1;
      if (!calls.fields) calls.fields = {};
      calls.fields[f] = v;
    },
    saveRow: async () => {
      calls.saveRow += 1;
    },
  };
  const session = {
    priority: {
      formStart: async (ename) => {
        calls.formStart += 1;
        assert.equal(ename, catalogForm);
        return form;
      },
    },
  };
  return { session, calls, form };
}

test('resolveStubType: known kinds and proc alias', () => {
  for (const key of ['form', 'procedure', 'proc', 'report', 'interface']) {
    const r = resolveStubType(key);
    assert.equal(r.ok, true, key);
    assert.equal(r.catalogForm, STUB_TYPES[key].catalogForm);
  }
  const bad = resolveStubType('table');
  assert.equal(bad.ok, false);
  assert.equal(bad.reason, 'stub_type_unknown');
});

test('validateStubName: requires Z prefix', () => {
  assert.equal(validateStubName('CUSTOMERS').reason, 'stub_name_not_z');
  assert.equal(validateStubName('Z_OK').ok, true);
  assert.equal(validateStubName('z_lower').name, 'Z_LOWER');
});

test('stubRowFields: title defaults to ENAME', () => {
  const r = stubRowFields({ name: 'ZFOO' });
  assert.equal(r.ok, true);
  assert.equal(r.fields.ENAME, 'ZFOO');
  assert.equal(r.fields.TITLE, 'ZFOO');
});

for (const row of STUB_MATRIX) {
  test(`FR #853: createEntityStub saves on ${row.catalogForm} (${row.type})`, async () => {
    const typeSpec = resolveStubType(row.type);
    assert.equal(typeSpec.ok, true);
    const { session, calls } = fakeSession(row.catalogForm);
    const r = await createEntityStub(session, { company: 'DEVCO' }, typeSpec, { name: row.name });
    assert.equal(r.ok, true);
    assert.equal(r.catalogForm, row.catalogForm);
    assert.equal(r.name, row.name);
    assert.equal(calls.formStart, 1);
    assert.equal(calls.newRow, 1);
    assert.equal(calls.saveRow, 1);
    assert.equal(calls.fieldUpdate, 2);
  });
}

test('verbIsWrite: stub.create is a write', () => {
  assert.equal(verbIsWrite('stub.create'), true);
});

test('allowLive false: exit 2 live_refused before login', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'stub-create-'));
  const instances = path.join(dir, 'instances.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [
        {
          id: 'stub-deny',
          host: 'example.invalid',
          tenant: 'ten',
          company: 'co',
          user: 'u@x.com',
          allowLive: false,
          wcfUrl: 'https://example.invalid/wcf/service.svc',
        },
      ],
    }),
  );
  const run = spawnSync(
    process.execPath,
    [
      BIN,
      'stub',
      'create',
      '--instance',
      'stub-deny',
      '--instances',
      instances,
      '--type',
      'form',
      '--name',
      'Z_DENIED',
    ],
    { encoding: 'utf8', cwd: ROOT, env: { ...process.env } },
  );
  const parsed = JSON.parse(String(run.stdout || '').trim());
  assert.equal(run.status, 2);
  assert.equal(parsed.ok, false);
  assert.equal(parsed.reason, 'live_refused');
});

test('CLI: stub_name_not_z before login', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'stub-create-'));
  const instances = path.join(dir, 'instances.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [
        {
          id: 'stub-z',
          host: 'example.invalid',
          tenant: 'ten',
          company: 'co',
          user: 'u@x.com',
          allowLive: true,
          wcfUrl: 'https://example.invalid/wcf/service.svc',
        },
      ],
    }),
  );
  const run = spawnSync(
    process.execPath,
    [
      BIN,
      'stub',
      'create',
      '--instance',
      'stub-z',
      '--instances',
      instances,
      '--type',
      'form',
      '--name',
      'NOTZ',
    ],
    { encoding: 'utf8', cwd: ROOT, env: { ...process.env } },
  );
  const parsed = JSON.parse(String(run.stdout || '').trim());
  assert.equal(run.status, 2);
  assert.equal(parsed.reason, 'stub_name_not_z');
});

test('CLI: --dry-run stub.create reports write', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'stub-create-'));
  const instances = path.join(dir, 'instances.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [
        {
          id: 'stub-dry',
          host: 'example.invalid',
          tenant: 'ten',
          company: 'co',
          user: 'u@x.com',
          allowLive: true,
          wcfUrl: 'https://example.invalid/wcf/service.svc',
        },
      ],
    }),
  );
  const run = spawnSync(
    process.execPath,
    [
      BIN,
      'stub',
      'create',
      '--dry-run',
      '--instance',
      'stub-dry',
      '--instances',
      instances,
      '--type',
      'report',
      '--name',
      'Z_DRY',
    ],
    { encoding: 'utf8', cwd: ROOT, env: { ...process.env } },
  );
  const parsed = JSON.parse(String(run.stdout || '').trim());
  assert.equal(run.status, 0);
  assert.equal(parsed.verb, 'stub.create');
  assert.equal(parsed.write, true);
});