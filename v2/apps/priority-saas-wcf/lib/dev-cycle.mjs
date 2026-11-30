/**
 * FR #855: create → prepare → smoke → shell-compile with deterministic JSON per step.
 * Stops on first ok:false. Shell step uses pinned ENAMEs only (shell-pin.mjs).
 */
import { spawnSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { readAllowlist, selectInstance, defaultInstancesPath } from './allowlist.mjs';
import { planDryRun } from './dry-run.mjs';
import { resolveTableCreateDictionary } from './table-dictionary.mjs';
import { readShellCompilePin } from './shell-pin.mjs';

const PACKAGE_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');

export const DEV_CYCLE_STEP_ORDER = Object.freeze(['create', 'prepare', 'smoke', 'shell']);

const PREPARE_KIND = Object.freeze({
  form: 'form',
  procedure: 'procedure',
  report: 'report',
  interface: 'interface',
});

const SMOKE_VERB = Object.freeze({
  form: 'form.start',
  procedure: 'proc.start',
  report: 'report.run',
  interface: 'interface.run',
});

export function parseDevCycleRequest(doc) {
  if (!doc || typeof doc !== 'object' || Array.isArray(doc)) {
    return { ok: false, reason: 'request_invalid', detail: 'object_required' };
  }
  const entityKind = String(doc.entityKind || doc.kind || '').trim().toLowerCase();
  const name = String(doc.name || doc.ename || '').trim();
  if (!entityKind) {
    return { ok: false, reason: 'request_invalid', detail: 'entityKind_required' };
  }
  if (!name) {
    return { ok: false, reason: 'request_invalid', detail: 'name_required' };
  }
  const allowed = new Set(['form', 'procedure', 'report', 'interface', 'table']);
  if (!allowed.has(entityKind)) {
    return { ok: false, reason: 'request_invalid', detail: 'entityKind_unknown', entityKind };
  }
  return {
    ok: true,
    entityKind,
    name,
    skipCreate: Boolean(doc.skipCreate),
    instanceId: String(doc.instanceId || '').trim(),
  };
}

function resolveEntityCreateStub(instance, entityKind) {
  const df = instance?.dictionaryForms;
  const block = df?.entityCreate;
  if (!block || typeof block !== 'object' || Array.isArray(block)) {
    return {
      ok: false,
      reason: 'dictionary_forms_unavailable',
      need: 'instance.dictionaryForms.entityCreate.' + entityKind,
    };
  }
  const pin = block[entityKind];
  if (!pin || typeof pin !== 'object' || Array.isArray(pin)) {
    return {
      ok: false,
      reason: 'dictionary_forms_unavailable',
      need: 'instance.dictionaryForms.entityCreate.' + entityKind,
    };
  }
  const generatorForm = String(pin.generatorForm || pin.form || pin.catalogForm || '').trim();
  if (!generatorForm) {
    return {
      ok: false,
      reason: 'dictionary_forms_unavailable',
      need: 'dictionaryForms.entityCreate.' + entityKind + '.generatorForm',
    };
  }
  return { ok: true, generatorForm, titleField: pin.titleField ? String(pin.titleField) : 'TITLE' };
}

export function buildDevCycleSteps(req, instance) {
  const steps = [];
  if (!req.skipCreate) {
    steps.push({ id: 'create', entityKind: req.entityKind, name: req.name });
  }
  if (req.entityKind !== 'table' && PREPARE_KIND[req.entityKind]) {
    steps.push({ id: 'prepare', entityKind: req.entityKind, name: req.name });
  }
  if (req.entityKind !== 'table' && SMOKE_VERB[req.entityKind]) {
    steps.push({ id: 'smoke', entityKind: req.entityKind, name: req.name });
  }
  steps.push({ id: 'shell', entityKind: req.entityKind, name: req.name });
  return { ok: true, steps, skipped: { prepare: req.entityKind === 'table', smoke: req.entityKind === 'table' } };
}

function wcfArgvForStep(step, { instanceId, instancesPath, name, dryRun }) {
  const base = ['--instance', instanceId, '--instances', instancesPath];
  if (dryRun) base.push('--dry-run');
  const id = step.id;
  const kind = step.entityKind;
  if (id === 'prepare') {
    const pk = PREPARE_KIND[kind];
    return ['prepare', pk, '--name', name, ...base];
  }
  if (id === 'smoke') {
    if (kind === 'form') return ['form', 'start', '--form', name, ...base];
    if (kind === 'procedure') return ['proc', 'start', '--name', name, ...base];
    if (kind === 'report') return ['report', 'run', '--name', name, ...base];
    if (kind === 'interface') return ['interface', 'run', '--name', name, ...base];
  }
  if (id === 'create' && kind === 'table') {
    return ['table', 'create', '--name', name, ...base];
  }
  return null;
}

function planCreateStep(step, instance, { instanceId, instancesPath, name, dryRun }) {
  if (step.entityKind === 'table') {
    const dict = resolveTableCreateDictionary(instance);
    if (!dict.ok) return dict;
    const argv = wcfArgvForStep(step, { instanceId, instancesPath, name, dryRun });
    if (!argv) return { ok: false, reason: 'step_argv_missing', step: step.id };
    const plan = planDryRun(['node', 'priority-wcf.mjs', ...argv], { instancesPath });
    return {
      ok: plan.ok,
      step: 'create',
      action: 'table.create',
      reason: plan.reason,
      instanceId: plan.instanceId || instanceId,
      verb: plan.verb || 'table.create',
      write: plan.write,
      dictionaryForms: dict.config,
      dryRun: Boolean(dryRun),
    };
  }
  const stub = resolveEntityCreateStub(instance, step.entityKind);
  if (!stub.ok) return { ...stub, step: 'create' };
  return {
    ok: true,
    step: 'create',
    action: 'create.stub',
    entityKind: step.entityKind,
    name,
    generatorForm: stub.generatorForm,
    dryRun: Boolean(dryRun),
    write: true,
  };
}

function planShellStep(pinRead, { instanceId, name, dryRun }) {
  if (!pinRead.ok) return { ...pinRead, step: 'shell' };
  return {
    ok: true,
    step: 'shell',
    action: 'shell-compile',
    skill: pinRead.pin.skill,
    instanceId,
    entityName: name,
    prepareUpgradeEname: pinRead.pin.PrepareUpgradeEname,
    prepareUpgradeType: pinRead.pin.PrepareUpgradeType,
    installUpgradeEname: pinRead.pin.InstallUpgradeEname,
    pinPath: pinRead.path,
    dryRun: Boolean(dryRun),
    write: true,
  };
}

function spawnWcfJson(wcfBin, argv, env) {
  const run = spawnSync(process.execPath, [wcfBin, ...argv], {
    encoding: 'utf8',
    env: { ...process.env, ...env },
    cwd: PACKAGE_ROOT,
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
      body = { ok: false, reason: 'wcf_bad_json', stdout: run.stdout, stderr: run.stderr };
    }
  }
  return { exitCode: run.status ?? 1, body };
}

export function runDevCycle({
  request,
  instancesPath = defaultInstancesPath(),
  wcfBin = path.join(PACKAGE_ROOT, 'bin', 'priority-wcf.mjs'),
  pinPath = '',
  dryRun = false,
  env = {},
}) {
  const parsed = parseDevCycleRequest(request);
  if (!parsed.ok) return { ok: false, reason: parsed.reason, detail: parsed.detail, steps: [] };

  const instanceId = String(request.instanceId || parsed.instanceId || '').trim();
  if (!instanceId) {
    return { ok: false, reason: 'instance_required', steps: [] };
  }

  const allow = readAllowlist(instancesPath);
  const picked = selectInstance(allow, instanceId);
  if (!picked.ok) {
    return { ok: false, reason: picked.reason || 'instance_unknown', instanceId, steps: [] };
  }

  const plan = buildDevCycleSteps(parsed, picked.instance);
  if (!plan.ok) return plan;

  const pinRead = readShellCompilePin(pinPath);
  const results = [];
  for (const step of plan.steps) {
    let one;
    if (step.id === 'create') {
      one = planCreateStep(step, picked.instance, { instanceId, instancesPath, name: parsed.name, dryRun });
    } else if (step.id === 'shell') {
      one = planShellStep(pinRead, { instanceId, name: parsed.name, dryRun });
    } else {
      const argv = wcfArgvForStep(step, { instanceId, instancesPath, name: parsed.name, dryRun });
      if (!argv) {
        one = { ok: false, step: step.id, reason: 'step_argv_missing' };
      } else if (dryRun) {
        const p = planDryRun(['node', 'priority-wcf.mjs', ...argv], { instancesPath });
        const action =
          step.id === 'prepare'
            ? 'prepare.' + PREPARE_KIND[step.entityKind]
            : step.id === 'smoke'
              ? SMOKE_VERB[step.entityKind]
              : step.id;
        one = {
          ok: p.ok,
          step: step.id,
          action,
          reason: p.reason,
          instanceId: p.instanceId || instanceId,
          verb: p.verb,
          write: p.write,
          dryRun: true,
        };
      } else {
        const spawned = spawnWcfJson(wcfBin, argv, env);
        one = { ...spawned.body, step: step.id, exitCode: spawned.exitCode };
      }
    }
    results.push(one);
    if (!one.ok) {
      return {
        ok: false,
        reason: one.reason || 'step_failed',
        failedStep: step.id,
        instanceId,
        entityKind: parsed.entityKind,
        name: parsed.name,
        steps: results,
        skipped: plan.skipped,
      };
    }
  }

  return {
    ok: true,
    action: 'dev-cycle',
    instanceId,
    entityKind: parsed.entityKind,
    name: parsed.name,
    dryRun: Boolean(dryRun),
    steps: results,
    skipped: plan.skipped,
  };
}