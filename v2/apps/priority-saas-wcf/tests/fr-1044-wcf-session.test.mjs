/**
 * FR #1044: stable devicename, login_already_connected classification, entity/prepare empty rows.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import {
  resolveDeviceName,
  isAlreadyConnectedMessage,
  alreadyConnectedFromMessages,
  reasonForEmptyNamedRow,
} from '../lib/session-connect.mjs';
import { buildLoginConfig, messageHandler } from '../lib/session.mjs';
import { runPrepare } from '../lib/prepare.mjs';
import { editNamedEntity } from '../lib/entity-edit.mjs';
import { exitCodeForFail } from '../lib/json-out.mjs';

test('FR-1044: resolveDeviceName stable per allowlist id', () => {
  assert.equal(resolveDeviceName({ id: 'tenant-a' }), 'priority-saas-wcf-tenant-a');
  assert.equal(resolveDeviceName({ id: 'tenant-a' }), 'priority-saas-wcf-tenant-a');
  assert.equal(resolveDeviceName({ id: 'x', devicename: 'seat-2' }), 'seat-2');
  assert.equal(resolveDeviceName({ id: 'x' }, 'override'), 'override');
});

test('FR-1044: buildLoginConfig uses stable devicename not agent-runId', () => {
  const cfg = buildLoginConfig(
    { id: 'dev', user: 'u', company: 'co', url: 'https://x/wcf/service.svc' },
    { accessToken: 't' },
    { tabulaini: 'tab.ini', url: 'https://x/wcf/service.svc' },
  );
  assert.equal(cfg.devicename, 'priority-saas-wcf-dev');
  assert.doesNotMatch(cfg.devicename, /^agent-/);
});

test('FR-1044: already connected message detection', () => {
  assert.equal(isAlreadyConnectedMessage('User foo is already connected to the system'), true);
  assert.equal(alreadyConnectedFromMessages([{ type: 'error', code: 'ipwarning', message: 'x' }]), true);
  assert.equal(reasonForEmptyNamedRow([{ message: 'already connected elsewhere' }]).reason, 'login_already_connected');
});

test('FR-1044: exit 3 for login_already_connected', () => {
  assert.equal(exitCodeForFail('login_already_connected'), 3);
});

test('FR-1044: messageHandler auto warningConfirm on ipwarning', () => {
  const bag = [];
  const calls = [];
  const form = { warningConfirm: (n) => calls.push(n) };
  const onMsg = messageHandler(bag, { f: form });
  onMsg({ type: 'error', code: 'ipwarning', message: 'connected elsewhere' });
  assert.deepEqual(calls, [1]);
  assert.equal(bag.length, 1);
});

test('FR-1044: prepare empty row + already connected -> login_already_connected', async () => {
  const session = {
    priority: {
      formStart: async (ename, onMsg) => {
        onMsg({ type: 'error', message: 'User x is already connected to the system' });
        return {
          name: ename,
          setSearchFilter: async () => {},
          getRows: async () => ({ [ename]: {} }),
          setActiveRow: async () => {},
          activateStart: async () => {
            throw new Error('stop');
          },
          endCurrentForm: async () => {},
        };
      },
    },
  };
  const messages = [];
  const r = await runPrepare(session, { company: 'demo' }, 'form', 'SOME_ENAME', {
    gate: false,
    messages,
  });
  assert.equal(r.reason, 'login_already_connected');
});

test('FR-1044: entity edit empty row + already connected -> login_already_connected', async () => {
  const messages = [];
  const session = {
    priority: {
      formStart: async (_ename, onMsg) => {
        onMsg({ type: 'error', code: 'ipwarning', message: 'another workstation' });
        return {
          setSearchFilter: async () => {},
          getRows: async () => ({ count: 0, rows: [] }),
          endCurrentForm: async () => {},
        };
      },
    },
  };
  const r = await editNamedEntity(
    session,
    { company: 'demo' },
    'form',
    'MYFORM',
    { TITLE: 'x' },
    { messages },
  );
  assert.equal(r.reason, 'login_already_connected');
});