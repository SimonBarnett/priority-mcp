/**
 * FR #854: entity edit + prepare refuse unscoped names; prepare errors stay named-only.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { resolveScopedPrepareName } from '../lib/prepare.mjs';
import { editNamedEntity, entityEditCatalog, enameSearchFilter } from '../lib/entity-edit.mjs';
import { rowMatchesPrepareScope } from '../lib/prepare.mjs';
import { formGetRows, formSave, formSetFields } from '../lib/form.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const BIN = path.join(ROOT, 'bin', 'priority-wcf.mjs');

function lastJsonLine(stdout) {
  const lines = String(stdout || '')
    .trim()
    .split('\n')
    .filter(Boolean);
  return JSON.parse(lines[lines.length - 1]);
}

function mkAllowlist(allowLive = false) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr854-'));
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
          allowLive,
          wcfUrl: 'https://example.invalid/wcf/service.svc',
        },
      ],
    }),
  );
  return { dir, instances };
}

test('resolveScopedPrepareName refuses --names', () => {
  const r = resolveScopedPrepareName({ argv: ['node', 'x', 'prepare', 'form', '--names', 'A,B'] });
  assert.equal(r.ok, false);
  assert.equal(r.reason, 'unscoped_prepare_names');
});

test('resolveScopedPrepareName refuses --all and --pending', () => {
  for (const flag of ['--all', '--pending']) {
    const r = resolveScopedPrepareName({ argv: ['node', 'x', 'prepare', 'form', flag] });
    assert.equal(r.ok, false, flag);
    assert.equal(r.reason, 'unscoped_prepare_names', flag);
  }
});

test('resolveScopedPrepareName refuses comma-separated name literals', () => {
  const r = resolveScopedPrepareName({
    argv: ['node', 'x'],
    nameFromFlag: 'A,B',
  });
  assert.equal(r.ok, false);
  assert.equal(r.reason, 'unscoped_prepare_names');
});

test('resolveScopedPrepareName refuses request.names list', () => {
  const r = resolveScopedPrepareName({
    argv: ['node', 'x'],
    requestDoc: { names: ['A', 'B'] },
  });
  assert.equal(r.ok, false);
  assert.equal(r.reason, 'unscoped_prepare_names');
});

test('resolveScopedPrepareName accepts single request.names', () => {
  const r = resolveScopedPrepareName({
    argv: ['node', 'x'],
    requestDoc: { names: ['ZMYFORM'] },
  });
  assert.equal(r.ok, true);
  assert.equal(r.name, 'ZMYFORM');
});

test('rowMatchesPrepareScope matches ENAME column', () => {
  assert.equal(rowMatchesPrepareScope({ ENAME: 'F1', CMESSAGE: 'x' }, 'F1'), true);
  assert.equal(rowMatchesPrepareScope({ ENAME: 'F2', CMESSAGE: 'x' }, 'F1'), false);
});

test('entityEditCatalog maps kinds', () => {
  assert.equal(entityEditCatalog('form').catalogForm, 'EFORM');
  assert.equal(entityEditCatalog('procedure').catalogForm, 'EXEC');
  assert.equal(entityEditCatalog('interface').catalogForm, 'FORMINTERFACES');
});

test('editNamedEntity applies ENAME search filter', async () => {
  const filters = [];
  const form = {
    setSearchFilter: async (f) => filters.push(f),
    setActiveRow: async () => {},
  };
  const session = {
    priority: {
      formStart: async () => form,
    },
  };
  const r = await editNamedEntity(
    session,
    { company: 'D' },
    'form',
    'ZTEST',
    { TITLE: 't' },
    {
      formStart: async () => form,
      formGetRows: async () => ({
        count: 1,
        rows: [{ _idx: 1, ENAME: 'ZTEST' }],
      }),
      formSetFields: async (f, fields) => ({ form: f?.name, fields: Object.keys(fields) }),
      formSave: async () => ({ ok: true }),
      safeEnd: async () => {},
    },
  );
  assert.equal(r.ok, true);
  assert.equal(r.scoped, true);
  assert.deepEqual(filters[0], enameSearchFilter('ENAME', 'ZTEST'));
});

test('CLI prepare --names exits 2 unscoped_prepare_names before login', () => {
  const { dir, instances } = mkAllowlist(false);
  const run = spawnSync(
    process.execPath,
  [
      BIN,
      'prepare',
      'form',
      '--instance',
      'saas-dev',
      '--instances',
      instances,
      '--names',
      'A,B',
    ],
    {
      encoding: 'utf8',
      cwd: ROOT,
      env: { ...process.env, PRIORITY_PASSWORDS_ROOT: dir },
    },
  );
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.ok, false);
  assert.equal(body.reason, 'unscoped_prepare_names');
});

test('CLI entity edit missing fields exits 2 fields_required before login', () => {
  const { dir, instances } = mkAllowlist(true);
  const run = spawnSync(
    process.execPath,
    [
      BIN,
      'entity',
      'edit',
      'form',
      '--instance',
      'saas-dev',
      '--instances',
      instances,
      '--name',
      'ZTEST',
      '--fields',
      '{}',
    ],
    {
      encoding: 'utf8',
      cwd: ROOT,
      env: { ...process.env, PRIORITY_PASSWORDS_ROOT: dir },
    },
  );
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.reason, 'fields_required');
});
