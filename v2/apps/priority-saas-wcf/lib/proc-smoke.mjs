/**
 * FR #851: proc start / report run smoke — urls[] and errors[] for agent verification (no GUI).
 */
import { runProcStart } from './proc.mjs';

/**
 * Normalize walk result fields for stdout (always arrays; no walkSteps).
 * @param {object} result
 * @param {string} action proc.start | report.run
 */
export function procSmokeReply(result, action) {
  const urls = Array.isArray(result.urls) ? [...result.urls] : [];
  const errors = Array.isArray(result.errors) ? [...result.errors] : [];
  const out = {
    action,
    name: result.name,
    ptype: result.ptype,
    urls,
    errors,
    ended: result.ended,
    steps: result.steps,
    lastType: result.lastType,
  };
  if (result.empty === true) out.empty = true;
  if (result.reason === 'needs_input' && result.options) {
    out.options = result.options;
  }
  return out;
}

/**
 * @param {object} session
 * @param {object} instance
 * @param {string} ename
 * @param {object} [opts] passed to runProcStart (ptype, inputValues, …)
 */
export async function runProcStartSmoke(session, instance, ename, opts = {}) {
  return runProcStart(session, instance, ename, opts);
}