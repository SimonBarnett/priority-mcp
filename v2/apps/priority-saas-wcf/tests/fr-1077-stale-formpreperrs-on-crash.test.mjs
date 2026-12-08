/**
 * FR #1077: FORMPREP crash must not replay stale FORMPREPERRS from the prior prep.err.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import {
  dropStaleFormprepErrsOnCrash,
  prepareFailExtra,
  runPrepare,
} from '../lib/prepare.mjs';

const CRASH_MSG =
  'Priority program crashed. Dump: cd_FORMPREP.exe_20261208_153721_274.dmp';
const STALE_LINE =
  'Warning: parse error at or near symbol Unknown procedure';

test('FR-1077: dropStaleFormprepErrsOnCrash strips prior-run FORMPREPERRS when crash present', () => {
  const { errors, staleOmitted } = dropStaleFormprepErrsOnCrash(
    [
      { source: 'FORMPREPERRS', severity: 'Warning', text: STALE_LINE },
      { source: 'sdk', severity: 'Blocker', text: CRASH_MSG },
    ],
    [{ type: 'error', message: CRASH_MSG }],
  );
  assert.equal(staleOmitted, 1);
  assert.equal(errors.filter((e) => e.source === 'FORMPREPERRS').length, 0);
  assert.equal(errors.filter((e) => e.text === CRASH_MSG).length, 1);
});

test('FR-1077: dropStaleFormprepErrsOnCrash keeps FORMPREPERRS when no crash', () => {
  const { errors, staleOmitted } = dropStaleFormprepErrsOnCrash(
    [{ source: 'FORMPREPERRS', severity: 'Warning', text: STALE_LINE }],
    [],
  );
  assert.equal(staleOmitted, 0);
  assert.equal(errors.length, 1);
});

test('FR-1077: prepareFailExtra prepare_walk_failed drops stale FORMPREPERRS, keeps dump line', () => {
  const extra = prepareFailExtra('prepare_walk_failed', {
    walkOk: false,
    formprepErrs: 3,
    errors: [
      { source: 'FORMPREPERRS', severity: 'Warning', text: STALE_LINE },
      { source: 'FORMPREPERRS', severity: 'Warning', text: 'Warning: other stale' },
    ],
    messages: [{ type: 'error', message: CRASH_MSG }],
  });
  assert.equal(extra.formprepErrs, 0);
  assert.equal(extra.formprepErrsStaleOmitted, 2);
  assert.equal(extra.errors.filter((e) => /Priority program crashed/i.test(e.text)).length, 1);
});

test('FR-1077: runPrepare omits stale FORMPREPERRS after crash (mock)', async () => {
  const priority = {
    formStart: async (catalog, onMsg) => {
      if (typeof onMsg === 'function') {
        onMsg({ type: 'error', message: CRASH_MSG });
      }
      if (catalog === 'FORMPREPERRS') {
        return {
          name: catalog,
          setSearchFilter: async () => {},
          getRows: async () => ({
            FORMPREPERRS: {
              1: {
                TYPE: 'W',
                ENAME: 'ZMED_RPTOUTPUT',
                CMESSAGE: 'parse error at or near symbol Unknown procedure',
              },
              2: { TYPE: 'W', ENAME: 'ZMED_RPTOUTPUT', CMESSAGE: 'second stale line' },
              3: { TYPE: 'W', ENAME: 'ZMED_RPTOUTPUT', CMESSAGE: 'third stale line' },
            },
          }),
          end: async () => {},
        };
      }
      return {
        name: catalog,
        setSearchFilter: async () => {},
        getRows: async () => ({
          [catalog]: { 1: { ENAME: 'ZMED_RPTOUTPUT', TYPE: 'F', _idx: 1 } },
        }),
        setActiveRow: async () => {},
        activateStart: async () => ({
          type: 'report',
          proc: { url: async () => ({ type: 'end' }) },
        }),
        activateEnd: async () => {},
        end: async () => {},
      };
    },
  };
  const r = await runPrepare({ priority }, { company: 'co' }, 'form', 'ZMED_RPTOUTPUT', {
    gate: false,
    messages: [{ type: 'error', message: CRASH_MSG }],
  });
  assert.equal(r.formprepErrs, 0);
  assert.equal(r.formprepErrsStaleOmitted, 3);
  assert.equal(r.errors.filter((e) => /parse error/i.test(e.text)).length, 0);
  assert.match(
    r.errors.find((e) => /Priority program crashed/i.test(e.text))?.text || '',
    /\.dmp/,
  );
});