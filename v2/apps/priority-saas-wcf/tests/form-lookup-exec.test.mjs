import test from 'node:test';
import assert from 'node:assert/strict';
import { runPrepare } from '../lib/prepare.mjs';

function formFor(name, { empty = false, onActivate } = {}) {
  return {
    name,
    setSearchFilter: async () => {},
    getRows: async () =>
      empty
        ? { [name]: {} }
        : {
            [name]: {
              1: { ENAME: 'ZMED_RPTOUTPUT', TYPE: name === 'EXEC' ? 'F' : undefined, _idx: 1 },
            },
          },
    setActiveRow: async () => {},
    activateStart: onActivate || (async () => { throw new Error('stop'); }),
    endCurrentForm: async () => {},
  };
}

test('form prepare uses EXEC when EFORM has no row', async () => {
  const opened = [];
  const session = {
    priority: {
      formStart: async (ename) => {
        opened.push(ename);
        return formFor(ename, { empty: ename === 'EFORM' });
      },
    },
  };
  const r = await runPrepare(session, { company: 'demo' }, 'form', 'ZMED_RPTOUTPUT', {
    gate: false,
    messages: [],
  });
  assert.deepEqual(opened, ['EFORM', 'EXEC']);
  assert.equal(r.reason, 'form_on_exec_not_eform');
  assert.equal(r.activateCatalog, 'EXEC');
});

test('already connected is login_already_connected, not a second catalog', async () => {
  const opened = [];
  const session = {
    priority: {
      formStart: async (ename, onMsg) => {
        opened.push(ename);
        onMsg({ type: 'error', message: 'User x is already connected to the system' });
        return formFor(ename, { empty: true });
      },
    },
  };
  const r = await runPrepare(session, { company: 'demo' }, 'form', 'ZMED_RPTOUTPUT', {
    gate: false,
    messages: [],
  });
  assert.deepEqual(opened, ['EFORM']);
  assert.equal(r.reason, 'login_already_connected');
});