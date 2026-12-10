import test from 'node:test';
import assert from 'node:assert/strict';
import { errorText } from '../lib/json-out.mjs';
import { probeTenant } from '../lib/probe.mjs';

test('errorText keeps a string message', () => {
  assert.equal(errorText(new Error('API License')), 'API License');
});

test('errorText JSON-encodes an object message instead of [object Object]', () => {
  const err = new Error('placeholder');
  err.message = { message: 'form is unprepared', type: 'apiError' };
  const text = errorText(err);
  assert.equal(text.includes('[object Object]'), false);
  assert.equal(text.includes('form is unprepared'), true);
  assert.equal(text.includes('apiError'), true);
});

test('errorText redacts a password field inside an object message', () => {
  const err = new Error('x');
  err.message = { message: 'no', password: 'secret-value' };
  const text = errorText(err);
  assert.equal(text.includes('secret-value'), false);
  assert.equal(text.includes('<redacted>'), true);
});

test('probeTenant does not throw when global fetch is missing', async () => {
  const prev = globalThis.fetch;
  try {
    delete globalThis.fetch;
    const r = await probeTenant({ webuiUrl: 'https://example.invalid/webui/tabula' });
    assert.equal(r.ok, false);
    assert.equal(r.reason, 'probe_network');
    assert.equal(r.message, 'fetch is not defined');
  } finally {
    if (prev) globalThis.fetch = prev;
  }
});
