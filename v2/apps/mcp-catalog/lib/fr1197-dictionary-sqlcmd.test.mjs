/**
 * FR #1197: dictionary / procedure SQL must document sqlcmd -I and PROGRAMS IDENTITY_INSERT.
 */
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import test from 'node:test';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const dictionarySkill = readFileSync(
  join(root, 'catalog', 'priority-dictionary-sql', 'SKILL.md'),
  'utf8',
);
const dictionarySql = readFileSync(
  join(
    root,
    '..',
    '..',
    '..',
    'docs',
    'skill-sources',
    'programming',
    'DICTIONARY_SQL.md',
  ),
  'utf8',
);
const prepareProcedure = readFileSync(
  join(
    root,
    '..',
    '..',
    '..',
    'docs',
    'skill-sources',
    'programming',
    'PREPARE_PROCEDURE.md',
  ),
  'utf8',
);

test('FR #1197 documents sqlcmd -I and PROGRAMS IDENTITY_INSERT', () => {
  for (const text of [dictionarySkill, dictionarySql, prepareProcedure]) {
    assert.match(text, /sqlcmd -I/);
    assert.match(text, /QUOTED_IDENTIFIER/);
    assert.match(text, /IDENTITY_INSERT.*PROGRAMS/s);
    assert.match(text, /544|explicit.*PROG/);
  }
});