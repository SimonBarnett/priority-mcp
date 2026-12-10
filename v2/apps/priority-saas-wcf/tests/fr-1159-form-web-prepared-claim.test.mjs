/**
 * FR #1159: FORMPREPDRCT2 must not set preparedClaim when only EXECPREPLOCK gate passes.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import {
  applyWebFormPreparedClaim,
  isDirectFormReprepProc,
} from '../lib/form-prep-web-claim.mjs';
import { evaluatePrepGate } from '../lib/gate.mjs';
import { runPrepare } from '../lib/prepare.mjs';

test('isDirectFormReprepProc flags FORMPREPDRCT2 only', () => {
  assert.equal(isDirectFormReprepProc('FORMPREPDRCT2'), true);
  assert.equal(isDirectFormReprepProc('FORMPREPDRCT2'.toLowerCase()), true);
  assert.equal(isDirectFormReprepProc('FORMPREPDRCT'), false);
});

test('applyWebFormPreparedClaim withholds preparedClaim for form + FORMPREPDRCT2', () => {
  const gate = evaluatePrepGate(
    { upd: 'Y', lastPrepDate: '100' },
    { upd: 'N', lastPrepDate: '200', source: 'odata' },
  );
  assert.equal(gate.preparedClaim, true);
  const r = applyWebFormPreparedClaim({ kind: 'form', proc: 'FORMPREPDRCT2', gate });
  assert.equal(r.preparedClaim, false);
  assert.equal(r.reason, 'form_direct_reprep_not_web_prepared');
  assert.equal(r.gate.dictPreparedClaim, true);
  assert.equal(r.gate.status, 'dict_prepared_not_web');
  assert.match(String(r.hint || ''), /without -T|1158/i);
});

test('applyWebFormPreparedClaim passes through procedure gate', () => {
  const gate = evaluatePrepGate(
    { upd: 'Y', lastPrepDate: '1' },
    { upd: 'N', lastPrepDate: '2', source: 'odata' },
  );
  const r = applyWebFormPreparedClaim({ kind: 'procedure', proc: 'REPPREPDIRECT2', gate });
  assert.equal(r.preparedClaim, true);
  assert.equal(r.reason, undefined);
});

test('runPrepare integrates web withheld claim on mocked walk', async () => {
  const endedProc = { type: 'end', proc: { name: 'FORMPREPDRCT2' } };
  const form = {
    name: 'EFORM',
    setSearchFilter: async () => {},
    getRows: async () => ({
      EFORM: {
        0: { _idx: 1, ENAME: 'Z1' },
      },
    }),
    setActiveRow: async () => {},
    activateStart: async () => endedProc,
    activateEnd: async () => {},
    end: async () => {},
  };
  const session = {
    priority: {
      formStart: async (name) => {
        if (name === 'FORMPREPERRS') {
          return {
            setSearchFilter: async () => {},
            getRows: async () => ({ FORMPREPERRS: {} }),
            end: async () => {},
          };
        }
        return form;
      },
    },
  };
  const before = { ok: true, status: 'snapshot', upd: 'Y', lastPrepDate: '10' };
  const after = { ok: true, status: 'snapshot', upd: 'N', lastPrepDate: '20' };
  let calls = 0;
  const fetchImpl = async () => {
    calls += 1;
    return {
      ok: true,
      status: 200,
      text: async () =>
        JSON.stringify({
          value: [
            {
              ENAME: 'Z1',
              UPD: calls === 1 ? 'Y' : 'N',
              LASTPREPDATE: calls === 1 ? '10' : '20',
            },
          ],
        }),
    };
  };
  const r = await runPrepare(
    session,
    { company: 'co', odataBase: 'https://example.invalid/odata/tab.ini,3/co' },
    'form',
    'Z1',
    { gate: true, accessToken: 'test', fetchImpl, beforeSnapshot: before },
  );
  assert.equal(r.walkOk, true);
  assert.equal(r.preparedClaim, false);
  assert.equal(r.ok, false);
  assert.equal(r.reason, 'form_direct_reprep_not_web_prepared');
  assert.equal(r.gate?.dictPreparedClaim, true);
});