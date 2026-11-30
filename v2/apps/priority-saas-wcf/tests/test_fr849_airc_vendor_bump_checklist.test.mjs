/**
 * FR #849: checklist doc exists before airc prepare default switch.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO = path.resolve(HERE, '..', '..', '..', '..');
const CHECKLIST = path.join(
  REPO,
  'docs',
  'airc-vendor-bump-before-prepare-default-checklist.md',
);

test('FR-849: checklist file exists under docs/', () => {
  assert.ok(fs.existsSync(CHECKLIST), CHECKLIST);
});

test('FR-849: checklist documents tag, vendor, flip default order', () => {
  const text = fs.readFileSync(CHECKLIST, 'utf8');
  assert.match(text, /FR #849/);
  assert.match(text, /\*\*1\. Tag\*\*|1\. Tag/i);
  assert.match(text, /\*\*2\. Vendor\*\*|2\. Vendor/i);
  assert.match(text, /\*\*3\. Flip default\*\*|3\. Flip default/i);
  assert.match(text, /#10026/);
  assert.match(text, /#10029/);
  assert.match(text, /airc\/priority-worker/);
});