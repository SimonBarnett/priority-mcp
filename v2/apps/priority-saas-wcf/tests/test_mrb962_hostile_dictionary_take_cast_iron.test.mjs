/**
 * MRB #962 hostile pin: FR #856 CAST IRON + manual TAKETRIG discipline stay contiguous.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO = path.resolve(HERE, '..', '..', '..', '..');
const DOC = path.join(REPO, 'docs', 'dictionary-take-version-revision-dev.md');
const VERSION_REV = path.join(
  REPO,
  'docs',
  'skill-sources',
  'programming',
  'VERSION_REVISION.md',
);

test('MRB-962: TAKETRIG manual step cites HOWCREATED=M (no auto-flag after SQL)', () => {
  const text = fs.readFileSync(DOC, 'utf8');
  assert.match(text, /TAKETRIG[\s\S]{0,120}HOWCREATED=M/);
  assert.match(text, /FORMTRIGTEXT/);
  assert.match(text, /VERSION_REVISION\.md/);
});

test('MRB-962: CAST IRON prepare JSON is not shipping', () => {
  const text = fs.readFileSync(DOC, 'utf8');
  assert.match(text, /`prepare` success JSON is not shipping/);
});

test('MRB-962: VERSION_REVISION mirror exists on disk', () => {
  assert.ok(fs.existsSync(VERSION_REV), VERSION_REV);
});