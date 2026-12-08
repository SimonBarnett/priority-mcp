import test from 'node:test';
import assert from 'node:assert/strict';
import { appendErrmsgDictionaryHint } from '../../../lib/form-prep-errmsg-hint.mjs';

test('appendErrmsgDictionaryHint leaves unrelated lines unchanged', () => {
  const line = 'E: Variable with two different types : SORT';
  assert.equal(appendErrmsgDictionaryHint(line), line);
});

test('appendErrmsgDictionaryHint adds TRIGCLMSG hint for column triggers', () => {
  const line =
    'E: There is no message number 1 for ZZZZ form (appears in ABCD_CHECK-FIELD trigger).';
  const out = appendErrmsgDictionaryHint(line);
  assert.match(out, /TRIGCLMSG/);
  assert.match(out, /NUM=1/);
  assert.match(out, /EXECPREPLOCK\.UPD/);
});

test('appendErrmsgDictionaryHint adds TRIGMSG hint for row triggers', () => {
  const line = 'There is no message number 501 for MYFORM form (appears in XXXX_POST-FORM trigger).';
  const out = appendErrmsgDictionaryHint(line);
  assert.match(out, /TRIGMSG/);
  assert.match(out, /NUM=501/);
  assert.doesNotMatch(out, /TRIGCLMSG first/);
});