/**
 * FR #1064: Priority program crashed SDK line must appear in errors[] on prepare walk failure.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import {
  mergeSdkCrashMessagesIntoErrors,
  prepareFailExtra,
  runPrepare,
} from '../lib/prepare.mjs';

const CRASH_MSG =
  'Priority program crashed. Dump: cd_FORMPREP.exe_20261208_144930_384.dmp';

test('FR-1064: mergeSdkCrashMessagesIntoErrors appends crash when errors already has FORMPREPERRS', () => {
  const formprep = {
    source: 'FORMPREPERRS',
    severity: 'Warning',
    text: 'KEYCOL Cannot fetch unopened cursor',
  };
  const merged = mergeSdkCrashMessagesIntoErrors([formprep], [
    { type: 'error', message: CRASH_MSG },
  ]);
  assert.equal(merged.length, 2);
  assert.equal(merged[1].source, 'sdk');
  assert.equal(merged[1].severity, 'Blocker');
  assert.equal(merged[1].text, CRASH_MSG);
});

test('FR-1064: mergeSdkCrashMessagesIntoErrors is idempotent', () => {
  const sdk = { source: 'sdk', severity: 'Blocker', text: CRASH_MSG };
  const once = mergeSdkCrashMessagesIntoErrors([sdk], [{ type: 'error', message: CRASH_MSG }]);
  assert.equal(once.length, 1);
});

test('FR-1064: runPrepare walk failure surfaces crash in errors[] (mock)', async () => {
  const opened = [];
  const priority = {
    formStart: async (catalog, onMsg) => {
      opened.push(catalog);
      if (typeof onMsg === 'function') {
        onMsg({ type: 'error', message: CRASH_MSG });
      }
      if (catalog === 'FORMPREPERRS') {
        return {
          name: catalog,
          setSearchFilter: async () => {},
          getRows: async () => ({
            FORMPREPERRS: {
              1: { TYPE: 'W', ENAME: 'ZTEST', CMESSAGE: 'compile warning only' },
            },
          }),
          end: async () => {},
        };
      }
      return {
        name: catalog,
        setSearchFilter: async () => {},
        getRows: async () => ({
          [catalog]: { 1: { ENAME: 'ZTEST', TYPE: 'F', _idx: 1 } },
        }),
        setActiveRow: async () => {},
        activateStart: async () => ({
          type: 'report',
          proc: {
            url: async () => ({ type: 'end' }),
          },
        }),
        activateEnd: async () => {},
        end: async () => {},
      };
    },
  };
  const messages = [{ type: 'error', message: CRASH_MSG }];
  const r = await runPrepare({ priority }, { company: 'co' }, 'form', 'ZTEST', {
    gate: false,
    messages,
  });
  assert.equal(r.walkOk, false);
  assert.equal(r.formprepErrs, 0, 'stale FORMPREPERRS omitted on crash (FR #1077)');
  assert.ok(r.formprepErrsStaleOmitted >= 1);
  const crashRows = r.errors.filter((e) => /Priority program crashed/i.test(e.text));
  assert.equal(crashRows.length, 1, JSON.stringify(r.errors));
  assert.match(crashRows[0].text, /\.dmp/);
});

test('FR-1064: prepareFailExtra prepare_walk_failed keeps reason and includes crash in errors[]', () => {
  const extra = prepareFailExtra('prepare_walk_failed', {
    walkOk: false,
    formprepErrs: 1,
    errors: [{ source: 'FORMPREPERRS', severity: 'Warning', text: 'other' }],
    messages: [{ type: 'error', message: CRASH_MSG }],
  });
  assert.equal(extra.errors.filter((e) => e.text === CRASH_MSG).length, 1);
});