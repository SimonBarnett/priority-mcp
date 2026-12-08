/**
 * FR #1042: formStart must pass SDK retrieve-rows flag 1; miss reasons distinguish empty query.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import {
  FORM_START_RUN_QUERY,
  catalogLookupMissReason,
  formStart,
} from '../lib/form.mjs';
test('FR-1042: FORM_START_RUN_QUERY is 1', () => {
  assert.equal(FORM_START_RUN_QUERY, 1);
});

test('FR-1042: catalogLookupMissReason', () => {
  assert.equal(catalogLookupMissReason({ count: 1 }), null);
  assert.equal(catalogLookupMissReason({ count: 0, filterApplied: false }), 'catalog_query_empty');
  assert.equal(catalogLookupMissReason({ count: 0, filterApplied: true }), 'name_missing');
});

test('FR-1042: formStart passes retrieve-rows flag to priority.formStart', async () => {
  let lastFlag;
  const priority = {
    formStart: async (_ename, _onMsg, _p3, _company, flag) => {
      lastFlag = flag;
      return { name: 'EFORM', getRows: async () => ({ EFORM: { 1: { ENAME: 'X' } } }) };
    },
  };
  const form = await formStart(priority, 'EFORM', 'DEVCO', { messages: [] });
  assert.equal(lastFlag, 1);
  assert.ok(form);
});