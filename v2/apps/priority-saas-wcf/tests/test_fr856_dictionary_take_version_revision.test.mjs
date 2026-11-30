/**
 * FR #856: doc exists listing TAKE rules for dictionary edits before shell compile.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const REPO = path.resolve(HERE, '..', '..', '..', '..');
const DOC = path.join(REPO, 'docs', 'dictionary-take-version-revision-dev.md');

test('FR-856: TAKE doc exists under docs/', () => {
  assert.ok(fs.existsSync(DOC), DOC);
});

test('FR-856: doc covers entity kinds and shell-compile link', () => {
  const text = fs.readFileSync(DOC, 'utf8');
  assert.match(text, /FR #856/);
  assert.match(text, /DBI/);
  assert.match(text, /TAKEFORMCOL/);
  assert.match(text, /TAKEPROCSTEP/);
  assert.match(text, /TAKEREPCOL/);
  assert.match(text, /Interface/i);
  assert.match(text, /priority-shell-compile/);
  assert.match(text, /v2\/config\/pin\.json/);
  assert.match(text, /#841/);
  assert.doesNotMatch(text, /ZEMG_[A-Z0-9_]+/);
});