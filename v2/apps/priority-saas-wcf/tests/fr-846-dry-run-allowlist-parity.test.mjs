/**
 * FR #846: --dry-run and allowlist refuse parity before login (structured JSON).
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const BIN = path.join(ROOT, 'bin', 'priority-wcf.mjs');

function mkAllowlistDir() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr846-'));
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
  return { dir, instances };
}

function lastJsonLine(stdout) {
  const lines = String(stdout || '')
    .trim()
    .split('\n')
    .filter(Boolean);
  return JSON.parse(lines[lines.length - 1]);
}

function cli(argv, envExtra = {}) {
  return spawnSync(process.execPath, [BIN, ...argv], {
    encoding: 'utf8',
    cwd: ROOT,
    env: { ...process.env, ...envExtra },
  });
}

test('FR-846: --dry-run prints instanceId, verb, write without login', () => {
  const { dir, instances } = mkAllowlistDir();
  const started = Date.now();
  const run = cli(
    ['form', 'new', '--dry-run', '--instance', 'saas-dev', '--instances', instances, '--form', 'CUSTOMERS'],
    { PRIORITY_PASSWORDS_ROOT: dir },
  );
  const elapsed = Date.now() - started;
  assert.equal(run.status, 0, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.ok, true);
  assert.equal(body.instanceId, 'saas-dev');
  assert.equal(body.verb, 'form.new');
  assert.equal(body.write, true);
  assert.ok(elapsed < 3000, `dry-run must not login; took ${elapsed}ms`);
});

test('FR-846: dry-run unknown instance exits 2 instance_unknown', () => {
  const { dir, instances } = mkAllowlistDir();
  const run = cli(['form', 'start', '--dry-run', '--instance', 'nosuch', '--instances', instances], {
    PRIORITY_PASSWORDS_ROOT: dir,
  });
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.ok, false);
  assert.equal(body.reason, 'instance_unknown');
});

test('FR-846: dry-run missing allowlist exits 2 no_instances_file', () => {
  const missing = path.join(os.tmpdir(), `fr846-missing-${Date.now()}.json`);
  const run = cli(['probe', '--dry-run', '--instance', 'x', '--instances', missing]);
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.ok, false);
  assert.equal(body.reason, 'no_instances_file');
});

test('FR-846: live write refuses before login with same allowlist resolution', () => {
  const { dir, instances } = mkAllowlistDir();
  const started = Date.now();
  const run = cli(
    [
      'form',
      'new',
      '--instance',
      'saas-dev',
      '--instances',
      instances,
      '--form',
      'CUSTOMERS',
      '--fields',
      '{"CUSTNAME":"X"}',
    ],
    { PRIORITY_PASSWORDS_ROOT: dir, PRIORITY_SAAS_TOKEN: 'FAKE_fr846_no_login' },
  );
  const elapsed = Date.now() - started;
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.ok, false);
  assert.match(body.reason, /live_refused|writes_require_allowLive/);
  assert.ok(elapsed < 3000, `must refuse before login; took ${elapsed}ms`);
  assert.doesNotMatch(String(run.stdout), /login_connect|Can't connect/i);
});

test('FR-846: non-dry-run unknown instance exits 2 instance_unknown', () => {
  const { dir, instances } = mkAllowlistDir();
  const run = cli(['probe', '--instance', 'nosuch', '--instances', instances], {
    PRIORITY_PASSWORDS_ROOT: dir,
    PRIORITY_SAAS_TOKEN: 'FAKE_fr846_probe',
  });
  assert.equal(run.status, 2, run.stdout + run.stderr);
  const body = lastJsonLine(run.stdout);
  assert.equal(body.reason, 'instance_unknown');
});
