import { errorText } from './json-out.mjs';
/**
 * FR #853: create named Z-prefixed dictionary stubs via generator forms (no MSSQL).
 */
import { checkDictionaryTitle } from './title-check.mjs';
import { formInsertRow, formStart } from './form.mjs';
import { safeEnd } from './session.mjs';

export const STUB_TYPES = Object.freeze({
  form: { catalogForm: 'EFORM', kind: 'form' },
  procedure: { catalogForm: 'EPROG', kind: 'procedure' },
  proc: { catalogForm: 'EPROG', kind: 'procedure' },
  report: { catalogForm: 'EREP', kind: 'report' },
  interface: { catalogForm: 'EINTER', kind: 'interface' },
});

const STUB_TYPE_ALIASES = Object.keys(STUB_TYPES);

/** Priority internal ENAME on DEV custom entities is Z-prefixed. */
const Z_ENAME = /^Z[A-Z0-9_]+$/;

export function resolveStubType(raw) {
  const key = String(raw || '')
    .trim()
    .toLowerCase();
  if (!key) return { ok: false, reason: 'stub_type_required' };
  const spec = STUB_TYPES[key];
  if (!spec) {
    return {
      ok: false,
      reason: 'stub_type_unknown',
      type: key,
      allowed: STUB_TYPE_ALIASES.filter((k) => k !== 'proc'),
    };
  }
  return { ok: true, ...spec, inputType: key };
}

export function validateStubName(name) {
  const n = String(name || '')
    .trim()
    .toUpperCase();
  if (!n) return { ok: false, reason: 'name_required' };
  if (!Z_ENAME.test(n)) {
    return { ok: false, reason: 'stub_name_not_z', name: n, need: 'Z-prefixed ENAME on DEV' };
  }
  return { ok: true, name: n };
}

/**
 * @returns {{ ok: true, name: string, title: string, fields: object } | { ok: false, reason: string }}
 */
export function stubRowFields(spec = {}) {
  const nameCheck = validateStubName(spec.name);
  if (!nameCheck.ok) return nameCheck;
  let title = String(spec.title ?? '').trim();
  if (title) {
    const tc = checkDictionaryTitle(title);
    if (!tc.ok) return tc;
  } else {
    title = nameCheck.name;
    if (title.length > 20) {
      const tc = checkDictionaryTitle(title);
      if (!tc.ok) title = title.slice(0, 20);
    }
  }
  const fields = { ENAME: nameCheck.name, TITLE: title };
  const extra = spec.extra;
  if (extra && typeof extra === 'object' && !Array.isArray(extra)) {
    for (const [k, v] of Object.entries(extra)) {
      if (k === 'ENAME') continue;
      fields[k] = v;
    }
  }
  return { ok: true, name: nameCheck.name, title, fields };
}

export async function createEntityStub(session, instance, typeSpec, spec = {}) {
  const row = stubRowFields(spec);
  if (!row.ok) return row;
  const messages = Array.isArray(spec.messages) ? spec.messages : [];
  let form;
  try {
    form = await formStart(session.priority, typeSpec.catalogForm, instance?.company, { messages });
    const inserted = await formInsertRow(form, row.fields);
    await safeEnd(form);
    return {
      ok: true,
      type: typeSpec.kind,
      catalogForm: typeSpec.catalogForm,
      name: row.name,
      title: row.title,
      fields: Object.keys(row.fields),
      ...inserted,
    };
  } catch (e) {
    if (form) await safeEnd(form);
    return {
      ok: false,
      reason: 'stub_create_failed',
      catalogForm: typeSpec.catalogForm,
      name: row.name,
      message: errorText(e),
    };
  }
}