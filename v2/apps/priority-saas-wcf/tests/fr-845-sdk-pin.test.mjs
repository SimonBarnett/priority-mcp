/**
 * FR #845: priority-web-sdk exact pin in package.json / package-lock.json.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const EXACT = /^\d+\.\d+\.\d+$/;

function readJson(name) {
  return JSON.parse(fs.readFileSync(path.join(ROOT, name), 'utf8'));
}

test('package.json: priority-web-sdk is exact semver (no ^/~)', () => {
  const pj = readJson('package.json');
  const ver = pj.dependencies?.['priority-web-sdk'];
  assert.equal(typeof ver, 'string', 'priority-web-sdk dependency missing');
  assert.match(ver, EXACT, `unpinned or range version: ${ver}`);
  assert.doesNotMatch(ver, /^[\^~><=]/);
});

test('package-lock.json: root and node_modules match package.json pin', () => {
  const pj = readJson('package.json');
  const lock = readJson('package-lock.json');
  const want = pj.dependencies['priority-web-sdk'];
  const root = lock.packages?.['']?.dependencies?.['priority-web-sdk'];
  assert.equal(root, want);
  const resolved = lock.packages?.['node_modules/priority-web-sdk']?.version;
  assert.equal(resolved, want);
});