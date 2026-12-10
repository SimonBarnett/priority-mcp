/**
 * FR #606 links stay. FR #731 replaces the card chrome with plan-mcp.ntsa.uk document formatting.
 */
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import test from 'node:test';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const page = readFileSync(join(root, 'app', 'page.tsx'), 'utf8');
const css = readFileSync(join(root, 'app', 'globals.css'), 'utf8');

test('fr606 home links bob.ntsa.uk and priority-mcp GitHub', () => {
  assert.match(page, /https:\/\/bob\.ntsa\.uk\/?/);
  assert.match(page, /https:\/\/github\.com\/SimonBarnett\/priority-mcp/);
  assert.match(page, /bob\.ntsa\.uk/);
  assert.match(page, /GitHub/);
});

test('home uses the bob.ntsa.uk fleet shell', () => {
  assert.match(css, /--paper:/);
  assert.match(css, /site-header/);
  assert.match(page, /SkillGroups/);
  assert.match(page, /https:\/\/bob\.ntsa\.uk\/downloads/);
  assert.match(page, /className="site-header"|SiteFrame/);
});
