/**
 * FR #844: single thin WCF CLI + one prepare implementation in this package.
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const APP = path.resolve(HERE, '..');
const REPO = path.resolve(APP, '..', '..', '..');
const LIB = path.join(APP, 'lib');
const BIN = path.join(APP, 'bin');

const PREPARE_EXPORT = /export\s+(async\s+)?function\s+runPrepare\b/;

function walkMjs(dir) {
  const out = [];
  for (const ent of fs.readdirSync(dir, { withFileTypes: true })) {
    const p = path.join(dir, ent.name);
    if (ent.isDirectory()) out.push(...walkMjs(p));
    else if (ent.name.endsWith('.mjs')) out.push(p);
  }
  return out;
}

test('FR-844: package exposes one CLI bin entry (priority-wcf)', () => {
  const pkg = JSON.parse(fs.readFileSync(path.join(APP, 'package.json'), 'utf8'));
  const bins = Object.keys(pkg.bin || {});
  assert.deepEqual(bins, ['priority-wcf']);
  assert.equal(pkg.bin['priority-wcf'], './bin/priority-wcf.mjs');
  assert.ok(
    (pkg.description || '').match(/thin WCF|dual transport|SaaS/i),
    'package description names thin/dual-transport CLI',
  );
});

test('FR-844: bin/ has only priority-wcf.mjs', () => {
  const bins = fs.readdirSync(BIN).filter((f) => f.endsWith('.mjs'));
  assert.deepEqual(bins.sort(), ['priority-wcf.mjs']);
});

test('FR-844: single runPrepare export under lib/ (prepare.mjs only)', () => {
  const files = walkMjs(LIB);
  const withExport = files.filter((f) => PREPARE_EXPORT.test(fs.readFileSync(f, 'utf8')));
  assert.deepEqual(
    withExport.map((f) => path.basename(f)).sort(),
    ['prepare.mjs'],
    'only lib/prepare.mjs may export runPrepare',
  );
});

test('FR-844: no second prepare client module beside thin CLI', () => {
  const forbidden = [];
  for (const f of walkMjs(APP)) {
    const base = path.basename(f);
    if (base === 'prepare.mjs' && f.includes(`${path.sep}lib${path.sep}`)) continue;
    if (base.match(/^prepare(-client)?/i) && f.includes(`${path.sep}lib${path.sep}`)) {
      forbidden.push(path.relative(APP, f));
    }
    const rel = path.relative(APP, f);
    if (rel.startsWith(`lib${path.sep}`) && PREPARE_EXPORT.test(fs.readFileSync(f, 'utf8'))) {
      if (base !== 'prepare.mjs') forbidden.push(rel);
    }
  }
  assert.deepEqual(forbidden, []);
});

test('FR-844: README + catalog skill state priority-mcp source of truth', () => {
  const readme = fs.readFileSync(path.join(APP, 'README.md'), 'utf8');
  const skill = fs.readFileSync(
    path.join(REPO, 'v2', 'apps', 'mcp-catalog', 'catalog', 'priority-saas-wcf', 'SKILL.md'),
    'utf8',
  );
  const contract = fs.readFileSync(path.join(REPO, 'docs', 'wcf-cli-verb-contract.md'), 'utf8');
  for (const text of [readme, skill, contract]) {
    assert.match(text, /source of truth/i);
    assert.match(text, /bobiverse|airc\/priority-worker/i);
    assert.match(text, /vendor/i);
  }
  assert.match(readme, /docs\/wcf-cli-verb-contract\.md/);
});