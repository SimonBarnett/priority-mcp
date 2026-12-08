/**
 * FR #848: dual-transport live prepare proof harness (tabula password + SaaS Bearer).
 * Machine-local allowlist + C:\passwords / CredMan only; stdout is redacted via json-out.
 */
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { readAllowlist, selectInstance, defaultInstancesPath } from './allowlist.mjs';
import { inferAuthMode } from './credentials.mjs';
import { planDryRun } from './dry-run.mjs';
import { redact, errorText } from './json-out.mjs';

const PACKAGE_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const REPO_ROOT = path.resolve(PACKAGE_ROOT, '..', '..', '..');

export const DEFAULT_PINS_FILE = path.join(
  PACKAGE_ROOT,
  'fixtures',
  'live-prepare-proof-fr848.pins.json',
);

export function defaultEvidenceDir() {
  return path.join(REPO_ROOT, 'v2', 'tests', 'live-prepare-proof-fr848');
}

export function loadPins(pinsPath = DEFAULT_PINS_FILE) {
  const p = path.resolve(pinsPath);
  if (!fs.existsSync(p)) {
    return { ok: false, reason: 'pins_missing', path: p };
  }
  let doc;
  try {
    doc = JSON.parse(fs.readFileSync(p, 'utf8'));
  } catch (e) {
    return { ok: false, reason: 'pins_invalid_json', path: p, message: errorText(e) };
  }
  const formName = String(doc.formName || 'WWWSHOWCUST').trim();
  const proofs = Array.isArray(doc.proofs) ? doc.proofs : [];
  if (!formName || proofs.length < 1) {
    return { ok: false, reason: 'pins_incomplete', path: p };
  }
  return { ok: true, path: p, fr: Number(doc.fr) || 848, formName, proofs };
}

export function resolveProofInstanceId(proof) {
  const envKey = String(proof?.instanceIdEnv || '').trim();
  const fromEnv = envKey ? String(process.env[envKey] || '').trim() : '';
  if (fromEnv) return fromEnv;
  return String(proof?.defaultInstanceId || '').trim();
}

function spawnPrepareForm(wcfBin, { instanceId, instancesPath, formName, dryRun }) {
  const argv = [
    'prepare',
    'form',
    '--instance',
    instanceId,
    '--instances',
    instancesPath,
    '--name',
    formName,
  ];
  if (dryRun) argv.push('--dry-run');
  if (dryRun) {
    const plan = planDryRun(['node', 'priority-wcf.mjs', ...argv], { instancesPath });
    return { exitCode: plan.ok ? 0 : 2, body: { ...plan, action: 'prepare.form', dryRun: true, formName } };
  }
  const run = spawnSync(process.execPath, [wcfBin, ...argv], {
    encoding: 'utf8',
    cwd: PACKAGE_ROOT,
    env: process.env,
  });
  const lines = String(run.stdout || '')
    .trim()
    .split('\n')
    .filter(Boolean);
  let body = { ok: false, reason: 'wcf_no_output' };
  if (lines.length) {
    try {
      body = JSON.parse(lines[lines.length - 1]);
    } catch {
      body = {
        ok: false,
        reason: 'wcf_bad_json',
        stderr: String(run.stderr || '').slice(0, 500),
      };
    }
  }
  return { exitCode: run.status ?? 1, body };
}

function validateProofRow(picked, expectedAuth, { dryRun = false } = {}) {
  if (!picked.ok) return picked;
  const inst = picked.instance;
  const mode = inferAuthMode(inst);
  if (expectedAuth && mode !== expectedAuth) {
    return {
      ok: false,
      reason: 'auth_mode_mismatch',
      instanceId: inst.id,
      expectedAuth,
      actualAuth: mode,
    };
  }
  if (dryRun) {
    return { ok: true, instance: inst, authMode: mode };
  }
  if (!inst.allowLive) {
    return {
      ok: false,
      reason: 'writes_require_allowLive',
      instanceId: inst.id,
      message: 'prepare is a live write; set allowLive true on the allowlist row',
    };
  }
  return { ok: true, instance: inst, authMode: mode };
}

/**
 * @param {object} opts
 * @param {boolean} [opts.dryRun]
 * @param {string} [opts.instancesPath]
 * @param {string} [opts.formName]
 * @param {string} [opts.pinsPath]
 * @param {string} [opts.wcfBin]
 */
export function runLivePrepareProof({
  dryRun = false,
  instancesPath = defaultInstancesPath(),
  formName = '',
  pinsPath = DEFAULT_PINS_FILE,
  wcfBin = path.join(PACKAGE_ROOT, 'bin', 'priority-wcf.mjs'),
} = {}) {
  const pins = loadPins(pinsPath);
  if (!pins.ok) {
    return { ok: false, reason: pins.reason, detail: pins, proofs: [] };
  }
  const ename = String(formName || pins.formName || 'WWWSHOWCUST').trim();
  const allow = readAllowlist(instancesPath);
  if (!allow.ok) {
    return { ok: false, reason: allow.reason || 'no_instances_file', path: instancesPath, proofs: [] };
  }

  const proofResults = [];
  let allOk = true;
  for (const spec of pins.proofs) {
    const instanceId = resolveProofInstanceId(spec);
    const key = String(spec.key || instanceId);
    const expectedAuth = String(spec.authMode || '').trim().toLowerCase();
    const picked = selectInstance(allow, instanceId);
    const gate = validateProofRow(picked, expectedAuth, { dryRun });
    if (!gate.ok) {
      allOk = false;
      proofResults.push({
        key,
        instanceId,
        ok: false,
        reason: gate.reason,
        detail: gate,
      });
      continue;
    }
    const spawned = spawnPrepareForm(wcfBin, {
      instanceId: gate.instance?.id || instanceId,
      instancesPath,
      formName: ename,
      dryRun,
    });
    const stepOk = spawned.body?.ok === true;
    if (!stepOk) allOk = false;
    proofResults.push({
      key,
      instanceId: gate.instance?.id || instanceId,
      authMode: gate.authMode || expectedAuth,
      ok: stepOk,
      exitCode: spawned.exitCode,
      prepare: spawned.body,
    });
  }

  return {
    ok: allOk,
    fr: pins.fr,
    action: 'live-prepare-proof',
    dryRun: Boolean(dryRun),
    machine: os.hostname(),
    at: new Date().toISOString(),
    formName: ename,
    instancesPath,
    pinsPath: path.resolve(pinsPath),
    proofs: proofResults,
  };
}

export function writeEvidenceFile(doc, outPath) {
  const target = path.resolve(outPath);
  fs.mkdirSync(path.dirname(target), { recursive: true });
  const payload = redact(doc);
  fs.writeFileSync(target, `${JSON.stringify(payload, null, 2)}\n`, 'utf8');
  return { ok: true, path: target };
}