/**
 * FR #1158: proc-walk inputOptions sends PROGPARAM choice value, not display index.
 * Offline fakes only.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import {
  walkProcSteps,
  procedureOptionSelection,
  matchProcedureOption,
} from '../lib/proc-walk.mjs';

const FORMPREP_PREP_TYPE = [
  { field: 1, name: 'CH1', title: 'Unprepared Forms', value: 25 },
  { field: 2, name: 'CHA', title: 'Reprepare All', value: 23 },
  { field: 3, name: 'CH2', title: 'Selected Forms', value: 8 },
];

test('procedureOptionSelection prefers value over display field', () => {
  assert.equal(procedureOptionSelection({ field: 3, value: 8 }), 8);
});

test('FORMPREP Prep. Type: CH2 name maps to CHO 8 when value absent', () => {
  const ctx = { prepTypeStep: true };
  assert.equal(procedureOptionSelection({ field: 3, name: 'CH2' }, ctx), 8);
  assert.equal(procedureOptionSelection({ field: 1, name: 'CH1' }, ctx), 25);
});

test('FR #1158: continue --option matching field index sends CHO value 8', async () => {
  const seen = [];
  const proc = {
    inputOptions: async (_ok, selection) => {
      seen.push(selection);
      return {
        type: 'inputFields',
        proc,
        input: { EditField: [{ field: 'ENM', title: 'Form', value: '' }] },
      };
    },
    inputFields: async () => ({ type: 'end', proc }),
  };
  await walkProcSteps(
    {
      type: 'inputOptions',
      proc: { ...proc, name: 'FORMPREP', title: 'Form Preparation' },
      input: { title: 'Prep. Type', Options: FORMPREP_PREP_TYPE },
    },
    { chosenOption: '3', maxSteps: 8, deadlineMs: 5000 },
  );
  assert.equal(seen.length, 1);
  assert.equal(seen[0], 8);
});

test('FR #1158: --option CH2 or 8 also selects Selected Forms', async () => {
  for (const chosen of ['CH2', '8', 'Selected Forms']) {
    const seen = [];
    const proc = {
      inputOptions: async (_ok, selection) => {
        seen.push(selection);
        return { type: 'end', proc };
      },
    };
    await walkProcSteps(
      {
        type: 'inputOptions',
        proc: { ...proc, name: 'FORMPREP' },
        input: { title: 'Prep. Type', Options: FORMPREP_PREP_TYPE },
      },
      { chosenOption: chosen, maxSteps: 4, deadlineMs: 5000 },
    );
    assert.equal(seen[0], 8, `chosen=${chosen}`);
  }
});

test('matchProcedureOption resolves by value and name', () => {
  assert.equal(matchProcedureOption(FORMPREP_PREP_TYPE, 'CH2').name, 'CH2');
  assert.equal(matchProcedureOption(FORMPREP_PREP_TYPE, '8').value, 8);
});

test('Legacy string field ids unchanged when no value or Prep. Type', async () => {
  const seen = [];
  const proc = {
    inputOptions: async (_ok, field) => {
      seen.push(field);
      return { type: 'end', proc };
    },
  };
  await walkProcSteps(
    {
      type: 'inputOptions',
      proc,
      input: {
        title: 'Pick one',
        Options: [
          { field: 'A', title: 'One' },
          { field: 'B', title: 'Two' },
        ],
      },
    },
    { chosenOption: 'B', maxSteps: 4, deadlineMs: 5000 },
  );
  assert.deepEqual(seen, ['B']);
});