#!/usr/bin/env node
/**
 * FR #855: DEV loop helper — create → prepare → smoke → shell-compile (deterministic JSON per step).
 * Usage: node scripts/priority-dev-cycle.mjs run --request <file> --instance <id> [--instances <file>] [--dry-run] [--pin <file>]
 */
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { defaultInstancesPath } from '../lib/allowlist.mjs';
import { fail, ok } from '../lib/json-out.mjs';
import { runDevCycle } from '../lib/dev-cycle.mjs';
import { loadRequestFile } from '../lib/request-file.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

function arg(name, fallback = '') {
  const i = process.argv.indexOf(name);
  if (i >= 0 && i + 1 < process.argv.length) return process.argv[i + 1];
  return fallback;
}

function hasFlag(name) {
  return process.argv.includes(name);
}

function cmdRun() {
  const reqPath = arg('--request');
  if (!reqPath) return fail('request_required', { need: '--request <file>' }, 2);
  const loaded = loadRequestFile(reqPath);
  if (!loaded.ok) return fail(loaded.reason || 'request_invalid', loaded, 2);

  const instanceId = arg('--instance') || loaded.doc.instanceId || '';
  const doc = { ...loaded.doc, instanceId };
  const instancesPath = arg('--instances') || defaultInstancesPath();
  const pinPath = arg('--pin', '');
  const dryRun = hasFlag('--dry-run');

  const result = runDevCycle({
    request: doc,
    instancesPath,
    pinPath,
    dryRun,
  });
  if (!result.ok) return fail(result.reason || 'dev_cycle_failed', result);
  return ok(result);
}

function cmdHelp() {
  process.stdout.write(`priority-dev-cycle run --request <file> --instance <id> [options]

Chain create → prepare → smoke → shell-compile. Stops on first step with ok:false.
Shell compile uses v2 pin.json ENAMEs only (never invented procedure names).

Options:
  --instances <file>   allowlist JSON (default: user instances file)
  --dry-run            plan each WCF step without login; shell step returns pinned ENAMEs only
  --pin <file>         override shell-compile pin.json path

Request JSON:
  entityKind   form | procedure | report | interface | table
  name         ENAME for the entity
  skipCreate   optional; when true, start at prepare/smoke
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