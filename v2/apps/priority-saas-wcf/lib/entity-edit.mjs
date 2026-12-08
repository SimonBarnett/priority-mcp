import { errorText } from './json-out.mjs';
/**
 * FR #854: dictionary entity edit scoped to one ENAME (never whole catalog).
 */
import { INTERFACE_MAP_FORM } from './interface-map.mjs';
import { enameSearchFilter } from './ename-scope.mjs';
import {
  catalogLookupMissReason,
  formGetRows,
  formSave,
  formSetFields,
  formStart,
  safeEnd,
} from './form.mjs';
import { alreadyConnectedFromMessages, reasonForEmptyNamedRow } from './session-connect.mjs';

export { enameSearchFilter };

const EDIT_BY_KIND = {
  form: { kind: 'form', catalogForm: 'EFORM', searchField: 'ENAME' },
  procedure: { kind: 'procedure', catalogForm: 'EXEC', searchField: 'ENAME' },
  proc: { kind: 'procedure', catalogForm: 'EXEC', searchField: 'ENAME' },
  report: { kind: 'report', catalogForm: 'EXEC', searchField: 'ENAME' },
  interface: { kind: 'interface', catalogForm: INTERFACE_MAP_FORM, searchField: 'ENAME' },
};

export function entityEditCatalog(kind) {
  const k = String(kind || '')
    .trim()
    .toLowerCase();
  const hit = EDIT_BY_KIND[k];
  if (!hit) throw new Error('unknown_entity_edit_kind:' + kind);
  return { ...hit };
}

function pickNamedRow(rows, name) {
  if (!rows?.length) return null;
  const want = String(name || '').trim();
  let row = rows[0];
  for (const candidate of rows) {
    const rowName = String(candidate.ENAME || candidate.NAME || '').trim();
    if (rowName === want) {
      row = candidate;
      break;
    }
  }
  return row;
}

/**
 * Open catalog form with ENAME filter, fieldUpdate, optional save.
 * @param {{ prepareAfter?: boolean }} opts — prepareAfter is handled by caller (runPrepare).
 */
export async function editNamedEntity(session, instance, kind, name, fields, opts = {}) {
  const ename = String(name || '').trim();
  if (!ename) return { ok: false, reason: 'name_required' };
  const fieldMap =
    fields && typeof fields === 'object' && !Array.isArray(fields) ? { ...fields } : {};
  if (Object.keys(fieldMap).length < 1) {
    return { ok: false, reason: 'fields_required', need: '--fields or request.fields' };
  }
  let catalog;
  try {
    catalog = entityEditCatalog(kind);
  } catch {
    return { ok: false, reason: 'entity_kind_unknown', kind };
  }
  if (!session?.priority) {
    return { ok: false, reason: session?.reason || 'session_required' };
  }
  const start = opts.formStart || formStart;
  const getRows = opts.formGetRows || formGetRows;
  const setFields = opts.formSetFields || formSetFields;
  const save = opts.formSave || formSave;
  const end = opts.safeEnd || safeEnd;
  const searchField = catalog.searchField || 'ENAME';
  const msgs = opts.messages || [];
  let form;
  try {
    form = await start(session.priority, catalog.catalogForm, instance?.company, {
      messages: msgs,
    });
    let filterApplied = false;
    if (typeof form.setSearchFilter === 'function') {
      await form.setSearchFilter(enameSearchFilter(searchField, ename));
      filterApplied = true;
    }
    const got = await getRows(form, 1);
    const miss = catalogLookupMissReason({
      filterApplied,
      count: got?.count ?? 0,
    });
    if (miss || !got?.rows?.length) {
      if (alreadyConnectedFromMessages(msgs)) {
        const busy = reasonForEmptyNamedRow(msgs);
        return {
          ok: false,
          reason: busy.reason,
          message: busy.message,
          catalog: catalog.catalogForm,
          name: ename,
          kind: catalog.kind,
        };
      }
      return {
        ok: false,
        reason: miss || 'name_missing',
        catalog: catalog.catalogForm,
        name: ename,
        kind: catalog.kind,
      };
    }
    const row = pickNamedRow(got.rows, ename);
    if (!row || String(row.ENAME || row.NAME || '').trim() !== ename) {
      return {
        ok: false,
        reason: 'name_missing',
        catalog: catalog.catalogForm,
        name: ename,
        kind: catalog.kind,
        detail: 'row_mismatch',
      };
    }
    if (typeof form.setActiveRow === 'function') {
      await form.setActiveRow(Number(row._idx));
    }
    const set = await setFields(form, fieldMap);
    let saved = null;
    if (opts.save !== false) {
      saved = await save(form);
    }
    return {
      ok: true,
      action: 'entity.edit',
      kind: catalog.kind,
      catalog: catalog.catalogForm,
      name: ename,
      fields: Object.keys(fieldMap),
      set,
      saved,
      scoped: true,
    };
  } catch (e) {
    return {
      ok: false,
      reason: 'entity_edit_failed',
      kind,
      name: ename,
      message: errorText(e),
    };
  } finally {
    if (form) await end(form);
  }
}