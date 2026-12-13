import { errorText } from './json-out.mjs';
/**
 * SaaS prepare form | procedure | report (FR #339).
 * Ports run-formprep.mjs / run-repprep-via-exec.mjs onto accessToken sessions.
 */
import { catalogLookupMissReason, formGetRows, formStart } from './form.mjs';
import { enameSearchFilter } from './ename-scope.mjs';
import { messageHandler, safeEnd } from './session.mjs';
import { walkProcSteps } from './proc-walk.mjs';
import { evaluatePrepGate, fetchODataPrepSnapshot, gateUnavailable } from './gate.mjs';
import {
  appendFormPrepLineHints,
  buildFormPrepHintContext,
} from '../../../lib/form-prep-errmsg-hint.mjs';
import { applyWebFormPreparedClaim } from './form-prep-web-claim.mjs';

/**
 * FR #854: prepare and post-edit flows accept exactly one ENAME — never bulk pending.
 */
export function resolveScopedPrepareName({
  argv = [],
  requestDoc = null,
  nameFromRequest = '',
  nameFromFlag = '',
  nameFromFormFlag = '',
} = {}) {
  if (argv.includes('--names') || argv.includes('--all') || argv.includes('--pending')) {
    return {
      ok: false,
      reason: 'unscoped_prepare_names',
      need: 'single --name <ENAME> (never --names, --all, or --pending)',
    };
  }
  if (requestDoc && Object.prototype.hasOwnProperty.call(requestDoc, 'names')) {
    const names = requestDoc.names;
    if (Array.isArray(names)) {
      if (names.length !== 1) {
        return {
          ok: false,
          reason: 'unscoped_prepare_names',
          detail: 'request.names_must_be_one',
          need: 'request.name or a single-element request.names',
        };
      }
      const only = String(names[0] || '').trim();
      if (!only) {
        return { ok: false, reason: 'name_required', need: '--name <ENAME> or request.name' };
      }
      return resolveSinglePrepareName(only);
    }
    return {
      ok: false,
      reason: 'unscoped_prepare_names',
      detail: 'request.names_not_array',
    };
  }
  const name = String(nameFromRequest || nameFromFlag || nameFromFormFlag || '').trim();
  if (!name) {
    return { ok: false, reason: 'name_required', need: '--name <ENAME> or request.name' };
  }
  return resolveSinglePrepareName(name);
}

function resolveSinglePrepareName(name) {
  const trimmed = String(name || '').trim();
  if (!trimmed) {
    return { ok: false, reason: 'name_required', need: '--name <ENAME> or request.name' };
  }
  if (trimmed === '*' || trimmed.includes(',') || trimmed.includes(';')) {
    return {
      ok: false,
      reason: 'unscoped_prepare_names',
      need: 'one ENAME literal (no wildcards or lists)',
      name: trimmed,
    };
  }
  return { ok: true, name: trimmed };
}

const PRIORITY_CRASH_RE = /Priority program crashed/i;

const FORMPREP_ERRS_META_RE =
  /FORMPREPERRS (open|getRows) failed|FORMPREPERRS returned no rows after failed/i;

/** @param {unknown} messages @param {unknown} [errors] */
export function messagesIndicatePriorityCrash(messages, errors) {
  for (const m of messages || []) {
    const text = String(m?.message || m?.text || '').trim();
    if (text && PRIORITY_CRASH_RE.test(text)) return true;
  }
  for (const e of errors || []) {
    const text = String(e?.text || '').trim();
    if (text && PRIORITY_CRASH_RE.test(text)) return true;
  }
  return false;
}

/**
 * FR #1077: after a FORMPREP crash, prep.err is often not rewritten; FORMPREPERRS still lists the prior run.
 * @param {unknown} errors
 * @param {unknown} messages
 */
export function dropStaleFormprepErrsOnCrash(errors, messages) {
  const list = Array.isArray(errors) ? errors.filter(Boolean).map((e) => ({ ...e })) : [];
  if (!messagesIndicatePriorityCrash(messages, list)) {
    return { errors: list, staleOmitted: 0 };
  }
  const kept = [];
  let staleOmitted = 0;
  for (const e of list) {
    if (e.source === 'FORMPREPERRS' && e.text && !FORMPREP_ERRS_META_RE.test(String(e.text))) {
      staleOmitted += 1;
      continue;
    }
    kept.push(e);
  }
  return { errors: kept, staleOmitted };
}

/**
 * FR #1064: copy SDK crash lines from messages into errors[] when absent (remote consoles truncate messages).
 * @param {unknown} errors
 * @param {unknown} messages
 */
export function mergeSdkCrashMessagesIntoErrors(errors, messages) {
  const list = Array.isArray(errors) ? errors.filter(Boolean).map((e) => ({ ...e })) : [];
  const known = new Set(list.map((e) => String(e.text || '').trim()).filter(Boolean));
  for (const m of messages || []) {
    const text = String(m?.message || m?.text || '').trim();
    if (!text || !PRIORITY_CRASH_RE.test(text)) continue;
    if (known.has(text)) continue;
    known.add(text);
    list.push({ source: 'sdk', severity: 'Blocker', text });
  }
  return list;
}

/**
 * FR #847: deterministic prepare stdout — failures never ship with errors: [].
 * @param {unknown} errors
 * @param {{ reason?: string, gate?: object, message?: string, stage?: string, name?: string, kind?: string }} ctx
 */
export function ensurePrepareErrors(errors, ctx = {}) {
  const list = Array.isArray(errors) ? errors.filter(Boolean).map((e) => ({ ...e })) : [];
  if (list.length > 0) return list;

  const gate = ctx.gate && typeof ctx.gate === 'object' ? ctx.gate : null;
  const parts = [];
  if (ctx.reason) parts.push(String(ctx.reason));
  if (ctx.stage && ctx.stage !== ctx.reason) parts.push(`stage=${ctx.stage}`);
  if (ctx.kind) parts.push(`kind=${ctx.kind}`);
  if (ctx.name) parts.push(`name=${ctx.name}`);
  if (gate?.status) parts.push(`gate.status=${gate.status}`);
  const gateText = [gate?.message, gate?.hint].find((v) => v && String(v).trim() !== '');
  if (gateText) parts.push(String(gateText).trim());
  if (ctx.message && !gateText) parts.push(String(ctx.message));

  const text =
    parts.filter(Boolean).join('; ') ||
    'prepare failed with no structured errors (FORMPREPERRS / walk / gate)';

  let source = 'prepare';
  if (ctx.stage === 'FORMPREPERRS' || String(ctx.reason || '').includes('formprep')) {
    source = 'FORMPREPERRS';
  } else if (gate?.source) {
    source = String(gate.source);
  } else if (gate?.status) {
    source = 'gate';
  } else if (ctx.stage) {
    source = String(ctx.stage);
  }

  return [{ source, severity: 'Blocker', text }];
}

function finalizePrepareFailureErrors(errors, messages, ctx) {
  const merged = mergeSdkCrashMessagesIntoErrors(errors, messages);
  const { errors: dropped, staleOmitted } = dropStaleFormprepErrsOnCrash(merged, messages);
  return {
    errors: ensurePrepareErrors(dropped, ctx),
    staleOmitted,
  };
}

/**
 * FR #1198: compile finished without FORMPREPERRS rows (walk reached end).
 * Distinct from walkOk (no Blocker rows in the walk scrape) and preparedClaim (gate).
 * @param {object} result
 */
export function prepareCompileOk(result) {
  if (!result || typeof result !== 'object') return false;
  if (result.compileOk === true) return true;
  if (result.compileOk === false) return false;
  const formprepErrs = Number(result.formprepErrs ?? 0);
  return result.ended === true && formprepErrs === 0;
}

/** @param {object} result */
export function sealPrepareResult(result) {
  if (!result || typeof result !== 'object') return result;
  if (result.compileOk === undefined) {
    result.compileOk = prepareCompileOk(result);
  }
  if (result.ok === true) {
    if (!Array.isArray(result.errors)) result.errors = [];
    return result;
  }
  const finalized = finalizePrepareFailureErrors(result.errors, result.messages, {
    reason: result.reason,
    gate: result.gate,
    message: result.message,
    stage: result.stage,
    name: result.name,
    kind: result.kind,
  });
  result.errors = finalized.errors;
  if (finalized.staleOmitted > 0) {
    result.formprepErrsStaleOmitted = finalized.staleOmitted;
    result.formprepErrs = result.errors.filter((e) => e.source === 'FORMPREPERRS').length;
  }
  return result;
}

/**
 * Merge CLI fail() extra with prepare fields; enforce errors[] when ok:false.
 * @param {string} reason
 * @param {object} extra
 */
export function prepareFailExtra(reason, extra = {}) {
  const out = { ...extra };
  if (out.ok === true) return out;
  const finalized = finalizePrepareFailureErrors(out.errors, out.messages, {
    reason,
    gate: out.gate,
    message: out.message,
    stage: out.stage,
    name: out.name,
    kind: out.kind,
  });
  out.errors = finalized.errors;
  if (finalized.staleOmitted > 0) {
    out.formprepErrsStaleOmitted = finalized.staleOmitted;
    out.formprepErrs = out.errors.filter((e) => e.source === 'FORMPREPERRS').length;
  }
  return out;
}

export function prepareKindDefaults(kind) {
  const k = String(kind || '')
    .trim()
    .toLowerCase();
  if (k === 'form') {
    return {
      kind: 'form',
      catalogForm: 'EFORM',
      proc: 'FORMPREPDRCT2',
      errorForm: 'FORMPREPERRS',
      searchField: 'ENAME',
    };
  }
  if (k === 'procedure' || k === 'proc' || k === 'report') {
    return {
      kind: k === 'report' ? 'report' : 'procedure',
      catalogForm: 'EXEC',
      proc: 'REPPREPDIRECT2',
      errorForm: '',
      searchField: 'ENAME',
    };
  }
  // FR #411 / FR-029: interface uses EXEC + OData gate like report, but never invents a proc.
  // Proc must come from config/interface-prep.json (or opts.proc).
  if (k === 'interface') {
    return {
      kind: 'interface',
      catalogForm: 'EXEC',
      proc: '',
      errorForm: '',
      searchField: 'ENAME',
    };
  }
  throw new Error('unknown_prepare_kind:' + kind);
}

export function rowsFromPack(errRows, formNameHint) {
  if (!errRows || typeof errRows !== 'object') return [];
  const pack = errRows[formNameHint] || errRows[Object.keys(errRows)[0]] || {};
  const rows = [];
  for (const key of Object.keys(pack)) {
    if (key === 'undefined') continue;
    const row = pack[key];
    if (!row || typeof row !== 'object') continue;
    rows.push(row);
  }
  return rows;
}

function typeSeverityFromRow(type) {
  const t = String(type || '')
    .trim()
    .toUpperCase();
  if (t === 'I' || t === 'INFO' || t === 'INFORMATION') return 'Info';
  return 'Warning';
}

function trimFormPrepField(v) {
  if (v === undefined || v === null) return '';
  return String(v).trim();
}

/**
 * FR #1063: FORMPREPERRS splits one sentence across MESSAGE and CMESSAGE.
 * MESSAGE is cut at the column width. CMESSAGE is the rest, with no extra space
 * (`mis` + `sing from …`, `sy` + `mbol …`). Preferring either column hides half.
 */
export function pickFormPrepErrText(row) {
  const c = trimFormPrepField(row.CMESSAGE);
  const m = trimFormPrepField(row.MESSAGE);
  if (m && c) {
    if (m.includes(c)) return m;
    if (c.includes(m)) return c;
    return m + c;
  }
  if (m || c) return m || c;
  const order = [row.TEXT, row.ERRMSG, row.MSG, row.TITLE];
  return order.find((v) => trimFormPrepField(v) !== '');
}

export function rowToPrepError(row, wantedName, hintContext = '') {
  const type = row.TYPE;
  const msg = pickFormPrepErrText(row);
  const blob = Object.keys(row)
    .filter(
      (k) =>
        k !== 'metadata' && row[k] !== undefined && row[k] !== null && String(row[k]).trim() !== '',
    )
    .map((k) => k + '=' + String(row[k]).trim())
    .join('; ');
  const text = msg ? String(msg).trim() : blob;
  if (!text) return null;
  let line = type ? String(type).trim() + ': ' + text : text;
  line = appendFormPrepLineHints(line, hintContext);
  const mentions = wantedName ? new RegExp(wantedName, 'i').test(line) : false;
  return {
    source: 'FORMPREPERRS',
    severity: typeSeverityFromRow(type),
    formHint: mentions ? wantedName : '',
    text: line,
  };
}

/** FR #854: keep only errors for the named entity (reply budget). */
export function rowMatchesPrepareScope(row, wantedName) {
  if (!wantedName) return true;
  const want = String(wantedName).trim().toUpperCase();
  const en = String(row.ENAME || row.FORMNAME || row.NAME || '').trim().toUpperCase();
  if (en && en === want) return true;
  const item = rowToPrepError(row, wantedName);
  if (!item) return false;
  return Boolean(item.formHint);
}

export function collectFormPrepErrsFromRows(
  rows,
  wantedName,
  { scoped = true, hintContext = '' } = {},
) {
  const out = [];
  let omitted = 0;
  for (const row of rows || []) {
    if (scoped && wantedName && !rowMatchesPrepareScope(row, wantedName)) {
      omitted += 1;
      continue;
    }
    const item = rowToPrepError(row, wantedName, hintContext);
    if (item) out.push(item);
  }
  if (scoped && omitted > 0) {
    out.omittedUnscoped = omitted;
  }
  return out;
}

async function collectAllRows(form) {
  const all = [];
  const seen = new Set();
  const win = Number(form.windowSize) || 20;
  let from = 1;
  for (let page = 0; page < 25; page += 1) {
    const raw = await form.getRows(from);
    const rows = rowsFromPack(raw, form.name);
    if (rows.length === 0) break;
    let added = 0;
    for (const row of rows) {
      const sig = JSON.stringify(row);
      if (seen.has(sig)) continue;
      seen.add(sig);
      all.push(row);
      added += 1;
    }
    if (rows.length < win || added === 0) break;
    from += rows.length;
  }
  return all;
}

async function scrapeFormPrepErrs(priority, company, wantedName, messages, hintContext = '') {
  const errors = [];
  let errForm = null;
  const ref = { f: null };
  const onMsg = messageHandler(messages, ref);
  try {
    errForm = await priority.formStart('FORMPREPERRS', onMsg, null, { company }, 1);
    ref.f = errForm;
    if (wantedName && typeof errForm.setSearchFilter === 'function') {
      await errForm.setSearchFilter(enameSearchFilter('ENAME', wantedName));
    }
  } catch (e) {
    errors.push({
      source: 'FORMPREPERRS',
      severity: 'Info',
      text: 'FORMPREPERRS open failed: ' + errorText(e),
    });
    return { errors, formprepErrsOmitted: 0 };
  }
  try {
    const rows = await collectAllRows(errForm);
    const scopedErrs = collectFormPrepErrsFromRows(rows, wantedName, {
      scoped: true,
      hintContext,
    });
    const omitted = scopedErrs.omittedUnscoped || 0;
    errors.push(...scopedErrs.filter((e) => e && e.source));
    if (omitted > 0) errors._formprepOmitted = omitted;
  } catch (e) {
    errors.push({
      source: 'FORMPREPERRS',
      severity: 'Info',
      text: 'FORMPREPERRS getRows failed: ' + errorText(e),
    });
  }
  await safeEnd(errForm);
  const omitted = errors._formprepOmitted || 0;
  delete errors._formprepOmitted;
  return { errors, formprepErrsOmitted: omitted };
}

function pickNamedRowIndex(rows, name) {
  const want = String(name || '').trim();
  let idx = Number(rows?.[0]?._idx);
  if (!rows?.length) return idx;
  for (const row of rows) {
    if (String(row.ENAME || row.NAME || '').trim() === want) {
      idx = Number(row._idx);
      break;
    }
  }
  return idx;
}

function alreadyConnected(messages) {
  const text = (messages || []).map((m) => String(m?.message || '')).join('\n');
  return /already connected/i.test(text);
}

function execRowType(row) {
  return String(row?.TYPE || '')
    .trim()
    .toUpperCase();
}

/**
 * FR #1043: shared catalog open + activate for prepare.
 * @param {{ catalog: string, procName: string, field: string, name: string, requireExecType?: string }} ctx
 */
export async function activatePrepareCatalog(priority, instance, messages, ctx) {
  const { catalog, procName, field, name, requireExecType } = ctx;
  const form = await formStart(priority, catalog, instance.company, { messages });
  await form.setSearchFilter(enameSearchFilter(field, name));
  const got = await formGetRows(form, 1);
  const miss = catalogLookupMissReason({ filterApplied: true, count: got.count });
  if (miss || !got.rows?.length) {
    await safeEnd(form);
    return { ok: false, reason: miss || 'name_missing', catalog, name };
  }
  const row = got.rows.find(
    (r) => String(r.ENAME || r.NAME || '').trim() === String(name || '').trim(),
  );
  if (requireExecType) {
    const rowType = execRowType(row || got.rows[0]);
    if (rowType !== requireExecType) {
      await safeEnd(form);
      return {
        ok: false,
        reason: 'name_missing',
        catalog,
        name,
        execType: rowType || undefined,
      };
    }
  }
  const idx = pickNamedRowIndex(got.rows, name);
  if (typeof form.setActiveRow === 'function') {
    await form.setActiveRow(idx);
  }
  let step;
  try {
    step = await form.activateStart(procName, 'P', null);
  } catch (e) {
    await safeEnd(form);
    return {
      ok: false,
      reason: 'activate_failed',
      message: errorText(e),
      catalog,
      proc: procName,
      name,
    };
  }
  return { ok: true, form, step, catalog, proc: procName };
}

async function searchActivate(priority, instance, defaults, name, messages, { procOverride } = {}) {
  const catalog = defaults.catalogForm;
  const procName = procOverride || defaults.proc;
  const field = defaults.searchField || 'ENAME';
  const primary = await activatePrepareCatalog(priority, instance, messages, {
    catalog,
    procName,
    field,
    name,
  });
  if (primary.ok) return primary;

  const eformMiss =
    defaults.kind === 'form' &&
    catalog === 'EFORM' &&
    primary.reason === 'name_missing';
  if (!eformMiss) return primary;

  if (alreadyConnected(messages)) {
    return { ok: false, reason: 'session_busy', catalog, name, message: 'already connected' };
  }

  const execProbe = await activatePrepareCatalog(priority, instance, messages, {
    catalog: 'EXEC',
    procName,
    field,
    name,
    requireExecType: 'F',
  });
  if (execProbe.ok) {
    return { ...execProbe, eformAbsent: true, catalogSearched: 'EFORM' };
  }
  if (execProbe.reason === 'name_missing') {
    return primary;
  }
  return {
    ok: false,
    reason: 'form_on_exec_not_eform',
    stage: execProbe.reason || 'form_on_exec_not_eform',
    message:
      'Form exists on EXEC (TYPE=F) but not on EFORM; not reported as name_missing.',
    catalog: 'EFORM',
    activateCatalog: 'EXEC',
    name,
    proc: procName,
    detail: execProbe.reason,
    ...(execProbe.message ? { activateMessage: execProbe.message } : {}),
  };
}

/**
 * Run prepare walk for one named form/procedure/report.
 */
export async function runPrepare(session, instance, kind, name, opts = {}) {
  const defaults = prepareKindDefaults(kind);
  if (opts.proc) defaults.proc = opts.proc;
  const messages = opts.messages || [];
  const priority = session.priority;
  const errors = [];

  // FR #411: interface prepare must not invent a proc (CLI gates before login; this is the belt).
  if (defaults.kind === 'interface' && !String(defaults.proc || '').trim()) {
    return sealPrepareResult({
      ok: false,
      walkOk: false,
      preparedClaim: false,
      reason: 'interface_prep_unknown',
      stage: 'interface_prep_unknown',
      kind: defaults.kind,
      name,
      messages,
      errors,
    });
  }

  let beforeGate = null;
  if (opts.gate !== false && instance.odataBase) {
    beforeGate = await fetchODataPrepSnapshot(instance, name, {
      accessToken: opts.accessToken,
      fetchImpl: opts.fetchImpl,
    });
  }

  const started = await searchActivate(priority, instance, defaults, name, messages, {
    procOverride: opts.proc,
  });
  if (!started.ok) {
    return sealPrepareResult({
      ok: false,
      walkOk: false,
      preparedClaim: false,
      stage: started.reason,
      kind: defaults.kind,
      name,
      ...started,
      messages,
      errors,
    });
  }

  const walk = await walkProcSteps(started.step, {
    nameHint: name,
    maxSteps: opts.maxSteps,
    deadlineMs: opts.deadlineMs,
    onStep: opts.onStep,
    onNeedsInput: opts.onNeedsInput,
  });
  if (walk.reason === 'needs_input') {
    return sealPrepareResult({
      ok: false,
      walkOk: false,
      preparedClaim: false,
      reason: 'needs_input',
      options: walk.options,
      snapshot: walk.snapshot,
      stage: 'needs_input',
      kind: defaults.kind,
      name,
      catalog: started.catalog,
      proc: started.proc,
      steps: walk.stepCount,
      lastType: walk.lastType,
      ended: false,
      errors,
      messages,
      urls: walk.urls || [],
    });
  }
  errors.push(...walk.errors);

  const formPrepHintContext = buildFormPrepHintContext([...messages, ...walk.errors]);

  let formprepErrsOmitted = 0;
  if (defaults.errorForm === 'FORMPREPERRS') {
    const scraped = await scrapeFormPrepErrs(
      priority,
      instance.company,
      name,
      messages,
      formPrepHintContext,
    );
    formprepErrsOmitted = scraped.formprepErrsOmitted || 0;
    errors.push(...scraped.errors);
    if (!walk.ended && scraped.errors.length === 0) {
      errors.push({
        source: 'FORMPREPERRS',
        severity: 'Info',
        text: 'FORMPREPERRS returned no rows after failed/incomplete prep',
      });
    }
  }

  try {
    await started.form.activateEnd?.();
  } catch {
    /* ignore */
  }
  await safeEnd(started.form);

  const blockers = errors.filter((e) => e.severity === 'Blocker');
  const walkOk = walk.ended && blockers.length === 0;

  let gate = gateUnavailable('no_sql_no_odata');
  if (opts.gate === false) {
    gate = {
      ok: false,
      status: 'skipped',
      preparedClaim: false,
      message:
        'Prep gate skipped (--no-gate); use compileOk and prep file mtime for compile proof, not preparedClaim.',
    };
  } else if (instance.odataBase) {
    const after = await fetchODataPrepSnapshot(instance, name, {
      accessToken: opts.accessToken,
      fetchImpl: opts.fetchImpl,
    });
    if (after.ok && after.status === 'snapshot') {
      const beforeSnap =
        beforeGate && beforeGate.ok && beforeGate.status === 'snapshot'
          ? beforeGate
          : opts.beforeSnapshot || null;
      gate = evaluatePrepGate(beforeSnap, after);
    } else {
      gate = after;
    }
  }

  const webClaim = applyWebFormPreparedClaim({
    kind: defaults.kind,
    proc: started.proc || defaults.proc,
    gate,
  });
  gate = webClaim.gate ?? gate;
  const preparedClaim = Boolean(webClaim.preparedClaim);
  const gateStatus = String(gate?.status || '');
  // FR #698: surface OData dictionary miss separately so agents do not re-prep forever.
  let reason = webClaim.reason;
  let message = webClaim.message;
  let hint = webClaim.hint;
  if (walkOk && !preparedClaim && !reason && /^odata_http_/.test(gateStatus)) {
    reason = 'prepare_gate_unreachable';
    message = gate.message;
    hint = gate.hint;
  } else if (walkOk && !preparedClaim && !reason && gateStatus === 'skipped') {
    reason = 'prepare_gate_skipped';
    message = gate.message;
    hint = gate.hint;
  }
  const formprepErrs = errors.filter((e) => e.source === 'FORMPREPERRS').length;
  const compileOk = walk.ended && formprepErrs === 0;
  return sealPrepareResult({
    ok: walkOk && preparedClaim,
    walkOk,
    compileOk,
    preparedClaim,
    ...(reason ? { reason, message, hint } : {}),
    stage: walk.ended ? 'walked' : 'incomplete',
    kind: defaults.kind,
    name,
    catalog: started.catalog,
    proc: started.proc,
    steps: walk.stepCount,
    lastType: walk.lastType,
    ended: walk.ended,
    formprepErrs,
    ...(formprepErrsOmitted > 0 ? { formprepErrsOmitted } : {}),
    errors,
    gate,
    messages,
    urls: walk.urls || [],
  });
}
