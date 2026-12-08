import test from 'node:test';
import assert from 'node:assert/strict';
import {
  appendChooseFieldParseHint,
  appendErrmsgDictionaryHint,
  appendFormPrepLineHints,
  buildFormPrepHintContext,
} from '../../../lib/form-prep-errmsg-hint.mjs';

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

test('FR #1080: appendChooseFieldParseHint relabels INSERT when FILL_CHOOSE in context', () => {
  const line = 'E: ZMED_RPTPARAMS/INSERT, line 7: parse error at or near symbol ,';
  const ctx =
    "DECLARE FILL_CHOOSE_F118651_PARAMTYPE CURSOR FOR\nSELECT 'CHAR', 'Char', '1' FROM DUMMY";
  const out = appendChooseFieldParseHint(line, ctx);
  assert.match(out, /\/CHOOSE-FIELD,/);
  assert.doesNotMatch(out, /\/INSERT,/);
  assert.match(out, /FORMCLTRIGTEXT/);
  assert.match(out, /two/);
});

test('FR #1080: no relabel without FILL_CHOOSE context', () => {
  const line = 'E: MYFORM/INSERT, line 3: parse error at or near symbol X';
  assert.equal(appendChooseFieldParseHint(line, 'ordinary prep message'), line);
});

test('buildFormPrepHintContext collects sdk error text', () => {
  const ctx = buildFormPrepHintContext([
    { source: 'sdk', text: 'DECLARE FILL_CHOOSE_ABC CURSOR FOR' },
    { message: 'ignored if no FILL_CHOOSE' },
  ]);
  assert.match(ctx, /FILL_CHOOSE_ABC/);
});

test('appendFormPrepLineHints chains choose then errmsg hints', () => {
  const ctx = 'FILL_CHOOSE_X';
  const line =
    'There is no message number 1 for ZZZZ form (appears in ABCD_CHECK-FIELD trigger).';
  const out = appendFormPrepLineHints(line, ctx);
  assert.match(out, /TRIGCLMSG/);
  assert.doesNotMatch(out, /\/INSERT,/);
});