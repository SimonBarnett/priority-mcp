import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import test from 'node:test';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const page = readFileSync(join(root, 'app', 'docs', 'windbi-entity-dump', 'page.tsx'), 'utf8');
const button = readFileSync(
  join(root, 'app', 'docs', 'windbi-entity-dump', 'CopyScriptButton.tsx'),
  'utf8',
);
const script = readFileSync(join(root, 'content', 'windbi-entity-dump.sql'), 'utf8');
const home = readFileSync(join(root, 'app', 'page.tsx'), 'utf8');

test('windbi entity dump page explains airc alternative, the walk, and private git', () => {
  assert.match(page, /alternative to installing/);
  assert.match(page, /SaaS/);
  assert.match(page, /private/);
  assert.match(page, /one trigger at a time/);
  assert.match(page, /CopyScriptButton/);
  assert.match(page, /content', 'windbi-entity-dump.sql'/);
  assert.match(home, /\/docs\/windbi-entity-dump/);
  assert.match(button, /Copy script/);
  assert.match(script, /:ENAME = 'ZMER_WWWSHOWSERIAL'/);
  assert.match(script, /ASCII ADDTO :OUTFILE/);
  assert.match(script, /=== done ===/);
});
