/**
 * FR #1043: prepare form falls back from EFORM to EXEC (TYPE=F) or surfaces form_on_exec_not_eform.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import { activatePrepareCatalog, runPrepare } from '../lib/prepare.mjs';

function mockForm(catalog, rows, { activateThrows } = {}) {
  const pack = {};
  rows.forEach((row, i) => {
    pack[i + 1] = row;
  });
  return {
    name: catalog,
    setSearchFilter: async () => {},
    setActiveRow: async () => {},
    getRows: async () => ({ [catalog]: pack }),
    activateStart: async () => {
      if (activateThrows) throw new Error(activateThrows);
      return { type: 'end', proc: { name: 'FORMPREPDRCT2' } };
    },
    end: async () => {},
  };
}

function mockPriority(catalogRows) {
  return {
    formStart: async (catalog) => mockForm(catalog, catalogRows[catalog] || []),
  };
}

test('FR-1043: activatePrepareCatalog uses EXEC when TYPE=F row present', async () => {
  const priority = mockPriority({
    EXEC: [{ ENAME: 'ZMED_RPTOUTPUT', TYPE: 'F', _idx: 1 }],
  });
  const r = await activatePrepareCatalog(priority, { company: 'co' }, [], {
    catalog: 'EXEC',
    procName: 'FORMPREPDRCT2',
    field: 'ENAME',
    name: 'ZMED_RPTOUTPUT',
    requireExecType: 'F',
  });
  assert.equal(r.ok, true);
  assert.equal(r.catalog, 'EXEC');
});

test('FR-1043: runPrepare form activates from EXEC when EFORM empty', async () => {
  const opened = [];
  const priority = {
    formStart: async (catalog) => {
      opened.push(catalog);
      if (catalog === 'EFORM') {
        return mockForm('EFORM', []);
      }
      return mockForm('EXEC', [{ ENAME: 'ZMED_RPTOUTPUT', TYPE: 'F', _idx: 2 }]);
    },
  };
  const r = await runPrepare({ priority }, { company: 'co' }, 'form', 'ZMED_RPTOUTPUT', {
    gate: false,
    messages: [],
    onStep: () => {},
  });
  assert.ok(opened.includes('EFORM'));
  assert.ok(opened.includes('EXEC'));
  if (r.ok === false && r.reason === 'name_missing') {
    assert.fail('must not report name_missing when EXEC has TYPE=F');
  }
  assert.notEqual(r.reason, 'name_missing');
});

test('FR-1043: runPrepare returns form_on_exec_not_eform when EXEC activate fails', async () => {
  const priority = {
    formStart: async (catalog) => {
      if (catalog === 'EFORM') {
        return mockForm('EFORM', []);
      }
      return mockForm('EXEC', [{ ENAME: 'ZMED_RPTOUTPUT', TYPE: 'F', _idx: 2 }], {
        activateThrows: 'proc blocked',
      });
    },
  };
  const r = await runPrepare({ priority }, { company: 'co' }, 'form', 'ZMED_RPTOUTPUT', {
    gate: false,
    messages: [],
  });
  assert.equal(r.ok, false);
  assert.equal(r.reason, 'form_on_exec_not_eform');
  assert.ok(Array.isArray(r.errors) && r.errors.length >= 1);
  assert.match(r.errors[0].text, /form_on_exec_not_eform|EXEC/i);
});

test('FR-1043: procedure prepare still name_missing when EXEC empty', async () => {
  const priority = mockPriority({ EXEC: [] });
  const r = await runPrepare({ priority }, { company: 'co' }, 'procedure', 'MISSING', {
    gate: false,
    messages: [],
  });
  assert.equal(r.reason, 'name_missing');
});