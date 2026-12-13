/**
 * FR #1198: --no-gate separates compileOk from gate / walkOk; CLI ok must not inherit runPrepare ok:false.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import { ok } from '../lib/json-out.mjs';
import {
  prepareCompileOk,
  sealPrepareResult,
} from '../lib/prepare.mjs';

function cliPrepareSuccessPayload(result, { noGate = false } = {}) {
  const compileOk = prepareCompileOk(result);
  if (!result.walkOk && !(noGate && compileOk)) {
    return { ok: false, reason: 'prepare_walk_failed', compileOk, ...result };
  }
  if (noGate && !compileOk) {
    return { ok: false, reason: 'prepare_compile_failed', compileOk: false, ...result };
  }
  if (!result.preparedClaim && !noGate) {
    return { ok: false, reason: 'prepare_gate_failed', compileOk, ...result };
  }
  const { ok: _prepOk, reason: _prepReason, ...prepFields } = result;
  return {
    ...prepFields,
    ok: true,
    compileOk,
    ...(noGate ? { gateSkipped: true, preparedClaim: false } : {}),
  };
}

test('FR-1198: prepareCompileOk true when ended and formprepErrs 0 even if walkOk false', () => {
  const r = {
    ended: true,
    walkOk: false,
    formprepErrs: 0,
    errors: [{ source: 'sdk', severity: 'Blocker', text: 'unresolved :$.' }],
  };
  assert.equal(prepareCompileOk(r), true);
});

test('FR-1198: prepareCompileOk false when walk did not end', () => {
  assert.equal(prepareCompileOk({ ended: false, formprepErrs: 0, walkOk: false }), false);
});

test('FR-1198: sealPrepareResult adds compileOk', () => {
  const sealed = sealPrepareResult({
    ok: false,
    walkOk: false,
    ended: true,
    formprepErrs: 0,
    errors: [{ source: 'sdk', severity: 'Blocker', text: 'warn' }],
    messages: [],
    kind: 'procedure',
    name: 'Z1',
  });
  assert.equal(sealed.compileOk, true);
});

test('FR-1198: --no-gate success payload has ok true and gateSkipped', () => {
  const run = sealPrepareResult({
    ok: false,
    walkOk: true,
    compileOk: true,
    preparedClaim: false,
    ended: true,
    formprepErrs: 0,
    reason: 'prepare_gate_skipped',
    gate: { status: 'skipped', preparedClaim: false },
    errors: [],
    messages: [],
    kind: 'form',
    name: 'Z1',
  });
  const cli = cliPrepareSuccessPayload(run, { noGate: true });
  assert.equal(cli.ok, true);
  assert.equal(cli.gateSkipped, true);
  assert.equal(cli.preparedClaim, false);
  assert.equal(cli.compileOk, true);
  assert.equal('reason' in cli, false);
});

test('FR-1198: spreading runPrepare into ok() must not force ok false', () => {
  const run = {
    ok: false,
    walkOk: true,
    compileOk: true,
    preparedClaim: false,
    ended: true,
    formprepErrs: 0,
    errors: [],
  };
  const { ok: _prepOk, reason: _prepReason, ...prepFields } = run;
  const payload = ok({ ...prepFields, compileOk: true, gateSkipped: true });
  assert.equal(payload.ok, true);
});

test('FR-1198: gated prepare still fails when preparedClaim false', () => {
  const run = sealPrepareResult({
    ok: false,
    walkOk: true,
    compileOk: true,
    preparedClaim: false,
    ended: true,
    formprepErrs: 0,
    gate: { status: 'unavailable', preparedClaim: false },
    errors: [{ source: 'gate', severity: 'Blocker', text: 'no gate' }],
    messages: [],
    kind: 'form',
    name: 'Z1',
  });
  const cli = cliPrepareSuccessPayload(run, { noGate: false });
  assert.equal(cli.ok, false);
  assert.equal(cli.reason, 'prepare_gate_failed');
});