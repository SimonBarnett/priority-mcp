import { errorText } from './json-out.mjs';
import fs from 'node:fs';
import path from 'node:path';

const JWT_RE = /eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+/;
const BEARER_RE = /\bBearer\s+[A-Za-z0-9._~+/-]{20,}/i;
const SUSPICIOUS_KEY_RE =
  /"(?:access_token|refresh_token|password|pwd|secret|authorization)"\s*:\s*"(?!<redacted)(?!<redacted-jwt>)[^"]{8,}"/i;

/**
 * Fail when committed evidence JSON may contain secrets (FR #848 CI gate).
 * @param {string} filePath
 */
export function scanFileForCommittedSecrets(filePath) {
  const rel = path.basename(filePath);
  let text;
  try {
    text = fs.readFileSync(filePath, 'utf8');
  } catch (e) {
    return { ok: false, file: rel, reason: 'unreadable', message: errorText(e) };
  }
  if (JWT_RE.test(text)) {
    return { ok: false, file: rel, reason: 'jwt_like' };
  }
  if (BEARER_RE.test(text)) {
    return { ok: false, file: rel, reason: 'bearer_token' };
  }
  if (SUSPICIOUS_KEY_RE.test(text)) {
    return { ok: false, file: rel, reason: 'secret_json_key' };
  }
  return { ok: true, file: rel };
}

/**
 * @param {string} dir
 * @param {{ glob?: RegExp }} [opts]
 */
export function scanEvidenceDirForSecrets(dir, opts = {}) {
  const root = path.resolve(dir);
  if (!fs.existsSync(root)) {
    return { ok: true, scanned: 0, files: [], skipped: 'dir_missing' };
  }
  const glob = opts.glob || /^evidence.*\.json$/i;
  const files = [];
  for (const name of fs.readdirSync(root)) {
    if (!glob.test(name)) continue;
    const full = path.join(root, name);
    if (!fs.statSync(full).isFile()) continue;
    files.push(scanFileForCommittedSecrets(full));
  }
  const bad = files.filter((f) => !f.ok);
  return {
    ok: bad.length === 0,
    scanned: files.length,
    files,
    failures: bad,
  };
}