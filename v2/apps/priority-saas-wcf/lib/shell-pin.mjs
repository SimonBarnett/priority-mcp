/** Load shell compile/install pins — never invent procedure ENAMEs (v2/config + plugin pin.json). */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { stripBom } from './allowlist.mjs';

const PACKAGE_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const REPO_V2 = path.resolve(PACKAGE_ROOT, '..', '..');

const GUESS_TOKENS = new Set([
  '',
  'UNKNOWN',
  '<PIN>',
  'TODO',
  'FIXME',
  'TBC',
  'CHANGEME',
  'PREPUPG',
  'INSTUPG',
  'PREPAREUPGRADE',
  'INSTALLUPGRADE',
  'PREPUPGRADE',
  'INSTUPGRADE',
]);

function tokenEmpty(value) {
  if (value == null) return true;
  const s = String(value).trim();
  if (!s) return true;
  return GUESS_TOKENS.has(s.toUpperCase());
}

export function defaultShellPinPaths() {
  return [
    path.join(REPO_V2, 'plugins', 'priority-shell-compile', 'pin.json'),
    path.join(REPO_V2, 'config', 'pin.json'),
  ];
}

export function readShellCompilePin(pinPath) {
  const tried = [];
  const candidates = pinPath ? [pinPath] : defaultShellPinPaths();
  for (const p of candidates) {
    tried.push(p);
    if (!p || !fs.existsSync(p)) continue;
    let raw;
    try {
      raw = stripBom(fs.readFileSync(p, 'utf8'));
    } catch {
      return { ok: false, reason: 'pin_read_failed', path: p };
    }
    let doc;
    try {
      doc = JSON.parse(raw);
    } catch {
      return { ok: false, reason: 'pin_invalid_json', path: p };
    }
    if (doc.PinComplete !== true) {
      return { ok: false, reason: 'pin_incomplete', path: p };
    }
    const prep = doc.PrepareUpgradeEname;
    const inst = doc.InstallUpgradeEname;
    if (tokenEmpty(prep) || tokenEmpty(inst)) {
      return { ok: false, reason: 'pin_ename_missing', path: p, need: 'PrepareUpgradeEname,InstallUpgradeEname' };
    }
    return {
      ok: true,
      path: p,
      pin: {
        PrepareUpgradeEname: String(prep).trim(),
        PrepareUpgradeType: String(doc.PrepareUpgradeType || 'P').trim(),
        InstallUpgradeEname: String(inst).trim(),
        InstallUpgradeType: String(doc.InstallUpgradeType || 'P').trim(),
        VersionRevisionsEname: tokenEmpty(doc.VersionRevisionsEname) ? '' : String(doc.VersionRevisionsEname).trim(),
        skill: 'priority-shell-compile',
      },
    };
  }
  return { ok: false, reason: 'pin_not_found', paths: tried };
}