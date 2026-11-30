/**
 * FR #855: dry-run dev-cycle chains steps and stops on first ok:false; shell uses pins.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { runDevCycle, parseDevCycleRequest } from '../lib/dev-cycle.mjs';
import { readShellCompilePin } from '../lib/shell-pin.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, '..');
const BIN = path.join(ROOT, 'scripts', 'priority-dev-cycle.mjs');
const PIN = path.resolve(ROOT, '..', '..', 'plugins', 'priority-shell-compile', 'pin.json');

function mkAllowlist(extraRow = {}) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fr855-'));
  const instances = path.join(dir, 'instances.json');
  const row = {
    id: 'saas-dev',
    host: 'example.invalid',
    tenant: 'ten',
    company: 'DEVCO',
    user: 'u@x.com',
    allowLive: false,
    wcfUrl: 'https://example.invalid/wcf/service.svc',
    dictionaryForms: {
      tableCreate: { catalogForm: 'CATALOG', columnsForm: 'COLUMNS' },
      entityCreate: {
        procedure: { generatorForm: 'EPROG' },
      },
    },
    ...extraRow,
  };
  fs.writeFileSync(instances, JSON.stringify({ instances: [row] }));
  return { dir, instances };
}

function lastJsonLine(stdout) {
  const lines = String(stdout || '')
    .trim()
    .split('\n')
    .filter(Boolean);
  return JSON.parse(lines[lines.length - 1]);
}

test('FR-855: readShellCompilePin loads ZEMG_TAKEUPGRADE from plugin pin', () => {
  const r = readShellCompilePin(PIN);
  assert.equal(r.ok, true, JSON.stringify(r));
  assert.equal(r.pin.PrepareUpgradeEname, 'ZEMG_TAKEUPGRADE');
  assert.equal(r.pin.InstallUpgradeEname, 'ZEMG_EXECUPGRADES');
});

test('FR-855: dry-run procedure chain skipCreate plans prepare smoke shell', () => {
  const { instances } = mkAllowlist();
  const body = runDevCycle({
    request: { entityKind: 'procedure', name: 'Z_FR855', skipCreate: true, instanceId: 'saas-dev' },
    instancesPath: instances,
    pinPath: PIN,
    dryRun: true,
  });
  assert.equal(body.ok, true);
  assert.equal(body.steps.length, 3);
  assert.equal(body.steps[0].step, 'prepare');
  assert.equal(body.steps[0].action, 'prepare.procedure');
  assert.equal(body.steps[0].verb, 'prepare.procedure');
  assert.equal(body.steps[1].step, 'smoke');
  assert.equal(body.steps[1].action, 'proc.start');
  assert.equal(body.steps[1].verb, 'proc.start');
  assert.equal(body.steps[2].step, 'shell');
  assert.equal(body.steps[2].prepareUpgradeEname, 'ZEMG_TAKEUPGRADE');
});

test('FR-855: stops on first failing step (unknown instance)', () => {
  const { instances } = mkAllowlist();
  const body = runDevCycle({
    request: { entityKind: 'form', name: 'Z_X', skipCreate: true, instanceId: 'missing' },
    instancesPath: instances,
    pinPath: PIN,
    dryRun: true,
  });
  assert.equal(body.ok, false);
  assert.equal(body.reason, 'instance_unknown');
  assert.equal(body.steps.length, 0);
});

test('FR-855: create stub requires dictionaryForms.entityCreate pins', () => {
  const { instances } = mkAllowlist({
    dictionaryForms: { tableCreate: { catalogForm: 'CATALOG', columnsForm: 'COLUMNS' } },
  });
  const body = runDevCycle({
    request: { entityKind: 'procedure', name: 'Z_NEW', instanceId: 'saas-dev' },
    instancesPath: instances,
    pinPath: PIN,
    dryRun: true,
  });
  assert.equal(body.ok, false);
  assert.equal(body.failedStep, 'create');
  assert.equal(body.reason, 'dictionary_forms_unavailable');
});

test('FR-855: table dry-run chain create + shell skips prepare/smoke', () => {
  const { instances } = mkAllowlist();
  const body = runDevCycle({
    request: { entityKind: 'table', name: 'Z_TAB855', instanceId: 'saas-dev' },
    instancesPath: instances,
    pinPath: PIN,
    dryRun: true,
  });
  assert.equal(body.ok, true);
  assert.equal(body.skipped.prepare, true);
  assert.equal(body.steps.length, 2);
  assert.equal(body.steps[0].action, 'table.create');
  assert.equal(body.steps[1].prepareUpgradeEname, 'ZEMG_TAKEUPGRADE');
});

test('FR-855: CLI run --dry-run emits full chain JSON', () => {
  const { dir, instances } = mkAllowlist();
  const req = path.join(dir, 'dev-cycle.json');
  fs.writeFileSync(
    req,
    JSON.stringify({ entityKind: 'procedure', name: 'Z_CLI855', skipCreate: true }),
  );
  const started = Date.now();
  const run = spawnSync(
    process.execPath,
    [BIN, 'run', '--request', req, '--instance', 'saas-dev', '--instances', instances, '--dry-run', '--pin', PIN],
    { encoding: 'utf8', cwd: ROOT, env: { ...process.env, PRIORITY_PASSWORDS_ROOT: dir } },
  );
  assert.equal(run.status, 0, run.stdout + run.stderr);
  assert.ok(Date.now() - started < 3000, 'dry-run must not login');
  const json = lastJsonLine(run.stdout);
  assert.equal(json.ok, true);
  assert.equal(json.action, 'dev-cycle');
  assert.equal(json.steps.length, 3);
});

test('FR-855: parseDevCycleRequest validates entityKind', () => {
  assert.equal(parseDevCycleRequest({ entityKind: 'form', name: 'X' }).ok, true);
  assert.equal(parseDevCycleRequest({ name: 'X' }).reason, 'request_invalid');
});