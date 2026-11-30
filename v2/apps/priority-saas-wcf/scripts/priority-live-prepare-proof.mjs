#!/usr/bin/env node
/**
 * FR #848: live prepare proof (tabula password + SaaS Bearer).
 * Usage: node scripts/priority-live-prepare-proof.mjs run [--dry-run] [--instances <file>] [--out <file>]
 */
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { defaultInstancesPath } from '../lib/allowlist.mjs';
import { emit, fail, ok } from '../lib/json-out.mjs';
import {
  defaultEvidenceDir,
  DEFAULT_PINS_FILE,
  runLivePrepareProof,
  writeEvidenceFile,
} from '../lib/live-prepare-proof.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

function arg(name, fallback = '') {
  const i = process.argv.indexOf(name);
  if (i >= 0 && i + 1 < process.argv.length) return process.argv[i + 1];
  return fallback;
}

function hasFlag(name) {
  return process.argv.includes(name);
}

function defaultOutPath(dryRun) {
  const dir = defaultEvidenceDir();
  const stamp = new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19);
  const leaf = dryRun ? 'evidence-dry-run.sample.json' : `evidence-live-${stamp}Z.json`;
  return path.join(dir, leaf);
}

function cmdRun() {
  const dryRun = hasFlag('--dry-run');
  const instancesPath = arg('--instances') || defaultInstancesPath();
  const pinsPath = arg('--pins', DEFAULT_PINS_FILE);
  const formName = arg('--form', '');
  const outPath = arg('--out', defaultOutPath(dryRun));

  const result = runLivePrepareProof({
    dryRun,
    instancesPath,
    formName,
    pinsPath,
  });
  const written = writeEvidenceFile(result, outPath);
  if (!result.ok) {
    return fail(result.proofs?.length ? 'prepare_proof_failed' : result.reason || 'prepare_proof_failed', {
      ...result,
      evidencePath: written.path,
    });
  }
  return ok({ ...result, evidencePath: written.path });
}

function cmdHelp() {
  process.stdout.write(`priority-live-prepare-proof run [options]

Dual prepare form proof for FR #848 (password tabula DEV + SaaS Bearer).
Secrets only from C:\\passwords / CredMan via allowlist rows; never argv.

Options:
  --dry-run            plan prepare.form per pin without login (CI)
  --instances <file>   allowlist JSON (default: %USERPROFILE%\\.priority-saas-wcf\\instances.json)
  --pins <file>        instance id pins (default: fixtures/live-prepare-proof-fr848.pins.json)
  --form <ENAME>       override form name (default: WWWSHOWCUST)
  --out <file>         evidence JSON path (default: v2/tests/live-prepare-proof-fr848/evidence-*.json)

Env (instance id overrides):
  PRIORITY_LIVE_PREPARE_PROOF_TABULA_INSTANCE
  PRIORITY_LIVE_PREPARE_PROOF_SAAS_INSTANCE
`);
  process.exitCode = 0;
}

const verb = (process.argv[2] || '').toLowerCase();
if (!verb || verb === 'help' || hasFlag('--help')) {
  cmdHelp();
} else if (verb === 'run') {
  cmdRun();
} else {
  fail('verb_unknown', { need: 'run', got: verb }, 2);
}