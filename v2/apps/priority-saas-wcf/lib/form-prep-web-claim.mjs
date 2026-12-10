/**
 * FR #1159: FORMPREPDRCT2 runs EXECUTE RMFORMPREP '-T' (direct .p rewrite).
 * EXECPREPLOCK.UPD=N + LASTPREPDATE advanced is dictionary compile state, not
 * web form-open readiness. Withhold top-level preparedClaim until full FORMPREP
 * (RMFORMPREP without -T) is driven — see FR #1158 walker work.
 */

const DIRECT_FORM_REPREP_PROCS = new Set(['FORMPREPDRCT2']);

export function isDirectFormReprepProc(procName) {
  const proc = String(procName || '')
    .trim()
    .toUpperCase();
  return DIRECT_FORM_REPREP_PROCS.has(proc);
}

/**
 * @param {{ kind?: string, proc?: string, gate?: object | null }} ctx
 * @returns {{ gate: object | null, preparedClaim: boolean, reason?: string, message?: string, hint?: string }}
 */
export function applyWebFormPreparedClaim({ kind, proc, gate }) {
  const g = gate && typeof gate === 'object' ? { ...gate } : gate;
  const baseClaim = Boolean(g?.preparedClaim);

  if (String(kind || '').toLowerCase() !== 'form') {
    return { gate: g, preparedClaim: baseClaim };
  }
  if (!isDirectFormReprepProc(proc)) {
    return { gate: g, preparedClaim: baseClaim };
  }
  if (!baseClaim) {
    return { gate: g, preparedClaim: false };
  }

  const message =
    'EXECPREPLOCK.UPD=N and LASTPREPDATE advanced after FORMPREPDRCT2 (RMFORMPREP -T) ' +
    'does not prove the web client will open the form.';
  const hint =
    'Web acceptance needs full Form Preparation compile (RMFORMPREP without -T). ' +
    'Drive the Form Preparation program (walker FR #1158) or interactive prep. ' +
    'Never SQL-flip EXECPREPLOCK.UPD or T$EXEC.UPD to fake prepared.';

  return {
    gate: {
      ...g,
      dictPreparedClaim: true,
      preparedClaim: false,
      status: 'dict_prepared_not_web',
      message,
      hint,
    },
    preparedClaim: false,
    reason: 'form_direct_reprep_not_web_prepared',
    message,
    hint,
  };
}