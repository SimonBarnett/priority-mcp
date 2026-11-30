/**
 * FR #848: live prepare proof harness — dry-run + committed evidence secret scan.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import {
  defaultEvidenceDir,
  loadPins,
  runLivePrepareProof,
} from '../lib/live-prepare-proof.mjs';
import { scanEvidenceDirForSecrets, scanFileForCommittedSecrets } from '../lib/evidence-secret-scan.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(HERE, '..');
const REPO = path.resolve(ROOT, '..', '..', '..');
const BIN = path.join(ROOT, 'scripts', 'priority-live-prepare-proof.mjs');
const PINS = path.join(ROOT, 'fixtures', 'live-prepare-proof-fr848.pins.json');

function mkDualAllowlist() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr848-'));
  const instances = path.join(dir, 'instances.json');
  const body = {
    instances: [
      {
        id: 'ce-priority-dev',
        host: 'prioritydev.example.invalid',
        tenant: 'tabula',
        company: 'base',
        user: 'tabuser',
        auth: 'password',
        passwordFile: 'C:\\passwords\\example-tabula-wcf.json',
        wcfUrl: 'https://prioritydev.example.invalid/wcf/service.svc',
        tabulaini: 'tabula.ini',
        allowLive: true,
        language: 3,
      },
      {
        id: 'saas-dev',
        host: 'p.priority-connect.online',
        tenant: 'exampletenant',
        company: 'devco',
        user: 'user@example.com',
        tokenFile: 'C:\\passwords\\example-saas-oauth-tokens.json',
        allowLive: true,
        language: 3,
      },
    ],
  };
  fs.writeFileSync(instances, JSON.stringify(body));
  return { dir, instances };
}

function lastJsonLine(stdout) {
  const lines = String(stdout || '')
    .trim()
    .split('\n')
    .filter(Boolean);
  return JSON.parse(lines[lines.length - 1]);
}

test('FR-848: pins file loads dual proof spec', () => {
  const p = loadPins(PINS);
  assert.equal(p.ok, true);
  assert.equal(p.fr, 848);
  assert.equal(p.formName, 'WWWSHOWCUST');
  assert.equal(p.proofs.length, 2);
});

test('FR-848: dry-run dual prepare plans both transports', () => {
  const { instances } = mkDualAllowlist();
  const body = runLivePrepareProof({ dryRun: true, instancesPath: instances });
  assert.equal(body.ok, true);
  assert.equal(body.proofs.length, 2);
  for (const row of body.proofs) {
    assert.equal(row.ok, true);
    assert.equal(row.prepare.verb, 'prepare.form');
    assert.equal(row.prepare.dryRun, true);
  }
});

test('FR-848: auth_mode_mismatch is fail-closed on live path', () => {
  const { instances } = mkDualAllowlist();
  const doc = JSON.parse(fs.readFileSync(instances, 'utf8'));
  doc.instances[0].auth = 'bearer';
  doc.instances[0].tokenFile = 'C:\\passwords\\x-oauth.json';
  delete doc.instances[0].passwordFile;
  const alt = path.join(path.dirname(instances), 'wrong-auth.json');
  fs.writeFileSync(alt, JSON.stringify(doc));
  const body = runLivePrepareProof({ dryRun: false, instancesPath: alt });
  assert.equal(body.ok, false);
  assert.ok(body.proofs.some((p) => p.reason === 'auth_mode_mismatch'));
});

test('FR-848: CLI dry-run writes evidence under v2/tests/live-prepare-proof-fr848', () => {
  const { instances } = mkDualAllowlist();
  const outDir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr848-ev-'));
  const out = path.join(outDir, 'evidence-dry-run.sample.json');
  const run = spawnSync(process.execPath, [BIN, 'run', '--dry-run', '--instances', instances, '--out', out], {
    encoding: 'utf8',
    cwd: ROOT,
  });
  assert.equal(run.status, 0, run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.ok, true);
  assert.equal(body.evidencePath, out);
  assert.ok(fs.existsSync(out));
  const scan = scanFileForCommittedSecrets(out);
  assert.equal(scan.ok, true, JSON.stringify(scan));
});

test('FR-848: committed evidence tree must not contain secrets', () => {
  const dir = defaultEvidenceDir();
  const scan = scanEvidenceDirForSecrets(dir);
  assert.equal(scan.ok, true, JSON.stringify(scan.failures || scan));
  const sample = path.join(dir, 'evidence-dry-run.sample.json');
  if (fs.existsSync(sample)) {
    const s2 = scanFileForCommittedSecrets(sample);
    assert.equal(s2.ok, true);
  }
});

test('FR-848: secret scan fails on jwt in evidence', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr848-bad-'));
  const bad = path.join(dir, 'evidence-live-bad.json');
  fs.writeFileSync(
    bad,
    JSON.stringify({ note: 'eyJhbGciOiJIUzI1NiJ9.aaa.bbb' }) + '\n',
    'utf8',
  );
  const scan = scanEvidenceDirForSecrets(dir);
  assert.equal(scan.ok, false);
  assert.equal(scan.failures[0].reason, 'jwt_like');
});