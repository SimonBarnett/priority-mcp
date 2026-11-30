/**
 * FR #847: prepare form|procedure|report|interface deterministic JSON + gates.
 * Offline — golden fixtures and policy that ok:false never ships errors: [].
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import os from 'node:os';
import { ensurePrepareErrors, prepareFailExtra, runPrepare } from '../lib/prepare.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(HERE, '..');
const REPO = path.resolve(ROOT, '..', '..', '..');
const BIN = path.join(ROOT, 'bin', 'priority-wcf.mjs');
const SCHEMA = path.join(REPO, 'schemas', 'wcf-cli-reply.schema.json');

const PREPARE_FIXTURES = [
  'reply-prepare-success.json',
  'reply-prepare-fail.json',
  'reply-prepare-procedure-success.json',
  'reply-prepare-report-success.json',
  'reply-prepare-interface-success.json',
  'reply-prepare-procedure-gate-fail.json',
];

const KINDS = ['form', 'procedure', 'report', 'interface'];

function loadJson(p) {
  return JSON.parse(fs.readFileSync(p, 'utf8'));
}

function assertEnvelope(doc, schema) {
  for (const req of schema.required || []) {
    assert.ok(req in doc, `missing required ${req}`);
  }
  assert.equal(typeof doc.ok, 'boolean');
  if (doc.ok === false) {
    assert.ok(Array.isArray(doc.errors), 'fail reply must include errors[]');
    assert.ok(doc.errors.length >= 1, 'fail reply must not ship empty errors[]');
    assert.equal(typeof doc.reason, 'string');
    for (const row of doc.errors) {
      assert.equal(typeof row.source, 'string');
      assert.equal(typeof row.severity, 'string');
      assert.equal(typeof row.text, 'string');
    }
  }
  if (doc.ok === true && 'errors' in doc) {
    assert.ok(Array.isArray(doc.errors));
  }
  if ('preparedClaim' in doc) assert.equal(typeof doc.preparedClaim, 'boolean');
  if (doc.ok === true && 'preparedClaim' in doc) {
    assert.equal(doc.preparedClaim, true, 'prepare success fixture must claim prepared');
    assert.equal(doc.walkOk, true);
  }
}

test('FR-847: golden prepare fixtures per kind validate envelope', () => {
  const schema = loadJson(SCHEMA);
  const kindsSeen = new Set();
  for (const name of PREPARE_FIXTURES) {
    const doc = loadJson(path.join(ROOT, 'fixtures', name));
    assertEnvelope(doc, schema);
    if (doc.kind) kindsSeen.add(doc.kind);
    const text = JSON.stringify(doc);
    assert.doesNotMatch(text, /eyJ[A-Za-z0-9_-]+\./);
  }
  for (const k of KINDS) {
    assert.ok(kindsSeen.has(k), `missing golden fixture with kind=${k}`);
  }
});

test('FR-847: ensurePrepareErrors fills policy row when empty', () => {
  const rows = ensurePrepareErrors([], {
    reason: 'name_missing',
    kind: 'form',
    name: 'Z1',
    stage: 'name_missing',
  });
  assert.equal(rows.length, 1);
  assert.equal(rows[0].severity, 'Blocker');
  assert.match(rows[0].text, /name_missing/);
});

test('FR-847: sealPrepareResult on runPrepare name_missing', async () => {
  const session = {
    priority: {
      formStart: async () => {
        throw new Error('should not login');
      },
    },
  };
  const form = {
    name: 'EFORM',
    setSearchFilter: async () => {},
    getRows: async () => ({ EFORM: {} }),
    end: async () => {},
  };
  session.priority.formStart = async () => form;
  const r = await runPrepare(session, { company: 'co' }, 'procedure', 'MISSING', {
    gate: false,
    messages: [],
  });
  assert.equal(r.ok, false);
  assert.equal(r.walkOk, false);
  assert.ok(Array.isArray(r.errors));
  assert.ok(r.errors.length >= 1);
});

test('FR-847: prepareFailExtra for CLI name_required', () => {
  const extra = prepareFailExtra('name_required', { need: '--name' });
  assert.ok(extra.errors.length >= 1);
});

test('FR-847: CLI interface_prep_unknown emits non-empty errors[]', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr847-'));
  const instances = path.join(dir, 'instances.json');
  const prep = path.join(dir, 'interface-prep.json');
  fs.writeFileSync(
    instances,
    JSON.stringify({
      instances: [
        {
          id: 'dev',
          host: 'example.invalid',
          tenant: 'ten',
          company: 'co',
          user: 'u@x.com',
          tokenFile: path.join(dir, 'tokens.json'),
          allowLive: true,
          wcfUrl: 'https://example.invalid/wcf/service.svc',
        },
      ],
    }),
  );
  fs.writeFileSync(prep, JSON.stringify({ proc: '' }));
  const run = spawnSync(
    process.execPath,
    [
      BIN,
      'prepare',
      'interface',
      '--instance',
      'dev',
      '--instances',
      instances,
      '--name',
      'IF1',
      '--interface-prep',
      prep,
    ],
    { encoding: 'utf8', cwd: ROOT, env: { ...process.env, PRIORITY_PASSWORDS_ROOT: dir } },
  );
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = JSON.parse(String(run.stdout).trim().split('\n').pop());
  assert.equal(body.ok, false);
  assert.equal(body.reason, 'interface_prep_unknown');
  assert.ok(body.errors?.length >= 1);
  assert.equal(typeof body.preparedClaim, 'undefined');
});

test('FR-847: wcf-cli contract documents preparedClaim gate', () => {
  const contract = fs.readFileSync(path.join(REPO, 'docs', 'wcf-cli-verb-contract.md'), 'utf8');
  assert.match(contract, /preparedClaim/);
  assert.match(contract, /walkOk/);
  assert.match(contract, /FORMPREPERRS/);
  assert.match(contract, /FR #847/);
});