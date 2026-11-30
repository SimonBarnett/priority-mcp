/**
 * FR #851: proc start / report run smoke — urls[] and errors[] in agent JSON (offline mocks).
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { runProcStartSmoke, procSmokeReply } from '../lib/proc-smoke.mjs';
import { runProcStart } from '../lib/proc.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(HERE, '..');

function loadJson(p) {
  return JSON.parse(fs.readFileSync(p, 'utf8'));
}

test('FR-851: golden proc-start smoke empty urls fixture', () => {
  const doc = loadJson(path.join(ROOT, 'fixtures', 'reply-proc-start-smoke-empty.json'));
  assert.equal(doc.ok, true);
  assert.equal(doc.action, 'proc.start');
  assert.deepEqual(doc.urls, []);
  assert.deepEqual(doc.errors, []);
  assert.equal(doc.empty, true);
});

test('FR-851: golden report-run smoke blocker fixture', () => {
  const doc = loadJson(path.join(ROOT, 'fixtures', 'reply-report-run-smoke-blocker.json'));
  assert.equal(doc.ok, false);
  assert.equal(doc.action, 'report.run');
  assert.deepEqual(doc.urls, []);
  assert.ok(doc.errors.some((e) => e.severity === 'Blocker'));
});

test('FR-851: procSmokeReply always includes urls[] and errors[]', () => {
  const reply = procSmokeReply({ name: 'X', ptype: 'P', ended: true, steps: 1 }, 'proc.start');
  assert.deepEqual(reply.urls, []);
  assert.deepEqual(reply.errors, []);
  assert.equal(reply.action, 'proc.start');
});

test('FR-851: empty urls ok path (proc start)', async () => {
  const r = await runProcStartSmoke(
    { priority: { procStart: async () => ({ type: 'end', proc: {} }) } },
    { company: 'co' },
    'EMPTYP',
    { ptype: 'P' },
  );
  assert.equal(r.ok, true);
  assert.deepEqual(r.urls, []);
  assert.ok(Array.isArray(r.errors));
  const stdout = procSmokeReply(r, 'proc.start');
  assert.deepEqual(stdout.urls, []);
  assert.deepEqual(stdout.errors, []);
});

test('FR-851: blocker error path (report run ptype R)', async () => {
  const proc = { message: async () => ({ type: 'end', proc }) };
  const r = await runProcStart(
    {
      priority: {
        procStart: async () => ({
          type: 'message',
          messagetype: 'error',
          message: 'blocked',
          proc,
        }),
      },
    },
    { company: 'co' },
    'BADREP',
    { ptype: 'R' },
  );
  assert.equal(r.ok, false);
  const smoke = procSmokeReply(r, 'report.run');
  assert.deepEqual(smoke.urls, []);
  assert.ok(smoke.errors.some((e) => e.severity === 'Blocker'));
  assert.equal(smoke.ptype, 'R');
});

test('FR-851: displayUrl step puts url in smoke urls[]', async () => {
  const proc = { continueProc: async () => ({ type: 'end', proc }) };
  const r = await runProcStartSmoke(
    {
      priority: {
        procStart: async () => ({
          type: 'displayUrl',
          proc,
          Urls: { url: 'https://example.invalid/report.pdf' },
        }),
      },
    },
    { company: 'co' },
    'URLREP',
    { ptype: 'R' },
  );
  assert.equal(r.ok, true);
  assert.deepEqual(r.urls, ['https://example.invalid/report.pdf']);
  assert.ok(r.errors.length >= 1);
});