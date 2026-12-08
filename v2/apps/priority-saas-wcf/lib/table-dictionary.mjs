import { errorText } from './json-out.mjs';
/**
 * FR #852: table create via Web SDK dictionary forms (no MSSQL sqlProfile).
 * Instance pins form names in allowlist `dictionaryForms.tableCreate` — never invent ENAMEs.
 */
import { formStart, formInsertRow, formSubformSetFields, safeEnd } from './form.mjs';

/**
 * @returns {{ ok: true, config: object } | { ok: false, reason: 'dictionary_forms_unavailable', need?: string, detail?: string }}
 */
export function resolveTableCreateDictionary(instance) {
  const df = instance && instance.dictionaryForms;
  if (!df || typeof df !== 'object' || Array.isArray(df)) {
    return {
      ok: false,
      reason: 'dictionary_forms_unavailable',
      need: 'instance.dictionaryForms.tableCreate',
    };
  }
  const tc = df.tableCreate;
  if (tc === true) {
    return {
      ok: true,
      config: {
        catalogForm: 'CATALOG',
        columnsForm: 'COLUMNS',
        tableField: 'TNAME',
        columnFields: { name: 'CNAME', type: 'CTYPE', title: 'TITLE' },
      },
    };
  }
  if (!tc || typeof tc !== 'object' || Array.isArray(tc)) {
    return {
      ok: false,
      reason: 'dictionary_forms_unavailable',
      need: 'instance.dictionaryForms.tableCreate',
    };
  }
  const catalogForm = String(tc.catalogForm || tc.form || '').trim();
  if (!catalogForm) {
    return {
      ok: false,
      reason: 'dictionary_forms_unavailable',
      need: 'dictionaryForms.tableCreate.catalogForm',
      detail: 'catalogForm_required',
    };
  }
  return { ok: true, config: tc };
}

export function instanceHasDictionaryTableCreate(instance) {
  return resolveTableCreateDictionary(instance).ok;
}

function columnFieldsMap(config) {
  const cf = config.columnFields && typeof config.columnFields === 'object' ? config.columnFields : {};
  return {
    name: String(cf.name || 'CNAME').trim(),
    type: String(cf.type || 'CTYPE').trim(),
    title: String(cf.title || 'TITLE').trim(),
  };
}

/**
 * Walk dictionary forms to register a table + columns (HTTPS / priority-web-sdk only).
 */
export async function createTableViaDictionaryForms(session, instance, spec = {}, opts = {}) {
  const priority = session?.priority;
  if (!priority) return { ok: false, reason: 'session_required' };
  const table = String(spec.table || spec.name || '').trim();
  const columns = Array.isArray(spec.columns) ? spec.columns : [];
  if (!table) return { ok: false, reason: 'name_required' };
  if (!columns.length) return { ok: false, reason: 'columns_required' };

  const dict = spec.config ? { ok: true, config: spec.config } : resolveTableCreateDictionary(instance);
  if (!dict.ok) return dict;

  const config = dict.config;
  const catalogForm = String(config.catalogForm || config.form || '').trim();
  const tableField = String(config.tableField || 'TNAME').trim();
  const titleField = config.titleField ? String(config.titleField).trim() : '';
  const columnsForm = config.columnsForm ? String(config.columnsForm).trim() : '';
  const colMap = columnFieldsMap(config);

  const start = opts.formStart || formStart;
  const insert = opts.formInsertRow || formInsertRow;
  const subform = opts.formSubformSetFields || formSubformSetFields;
  const end = opts.safeEnd || safeEnd;

  const walk = [];
  let parentForm;
  try {
    parentForm = await start(priority, catalogForm, instance.company, { messages: [] });
    walk.push({ step: 'formStart', form: catalogForm });

    const tableRow = { [tableField]: table };
    if (titleField && spec.tableTitle) tableRow[titleField] = String(spec.tableTitle);
    const ins = await insert(parentForm, tableRow);
    walk.push({ step: 'insertTable', table, saved: ins.saved, via: ins.via });

    if (columnsForm) {
      for (const col of columns) {
        const fields = {
          [colMap.name]: col.name,
          [colMap.type]: col.type,
        };
        if (col.title) fields[colMap.title] = col.title;
        const { child, set } = await subform(parentForm, columnsForm, fields, { messages: [] });
        walk.push({ step: 'insertColumn', column: col.name, fieldsSet: set.set });
        if (child) await end(child);
      }
    }

    return {
      ok: true,
      table,
      columns,
      via: 'dictionary_forms',
      catalogForm,
      walk,
    };
  } catch (e) {
    return {
      ok: false,
      reason: 'table_create_walk_failed',
      message: errorText(e),
      walk,
    };
  } finally {
    if (parentForm) await end(parentForm);
  }
}