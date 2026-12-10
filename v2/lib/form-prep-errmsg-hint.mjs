/**
 * FR #1070 / FR #1080: FORMPREPERRS agent hints.
 * Authority: docs/skill-sources/programming/FORM_PREP_ERRMSG_MESSAGES.md
 *            docs/skill-sources/programming/FORM_PREP_CHOOSE_FIELD.md
 */

const NO_MSG_RE = /no message number\s+(\d+)\s+for\s+/i;

const COLUMN_TRIG_MARKERS =
  /CHECK-FIELD|CHOOSE-FIELD|POST-FIELD|PRE-FIELD|SEARCH-FIELD|DEFAULT|FORMAT|ZOOM/i;

const INSERT_PARSE_RE = /\/INSERT,\s*line\s+\d+:\s*parse error/i;
const FILL_CHOOSE_CURSOR_RE = /FILL_CHOOSE_\w+/i;

/**
 * @param {Iterable<unknown>} parts SDK messages, walk errors, prep.err scrape lines, etc.
 * @returns {string}
 */
export function buildFormPrepHintContext(parts) {
  const texts = [];
  for (const p of parts || []) {
    if (typeof p === 'string') {
      const s = p.trim();
      if (s) texts.push(s);
    } else if (p && typeof p === 'object') {
      for (const key of ['text', 'message', 'MESSAGE', 'CMESSAGE']) {
        if (p[key] !== undefined && p[key] !== null) {
          const s = String(p[key]).trim();
          if (s) texts.push(s);
        }
      }
    }
  }
  return texts.join('\n');
}

/**
 * FORMPREPERRS may say FORM/INSERT for a CHOOSE-FIELD body; prep.err names FILL_CHOOSE_*.
 * @param {string} line
 * @param {string} [contextText]
 * @returns {string}
 */
export function appendChooseFieldParseHint(line, contextText = '') {
  const raw = String(line || '').trim();
  if (!raw) return raw;
  const ctx = String(contextText || '');
  if (!FILL_CHOOSE_CURSOR_RE.test(ctx)) return raw;
  if (!INSERT_PARSE_RE.test(raw)) return raw;

  let out = raw.replace(/\/INSERT,/i, '/CHOOSE-FIELD,');
  if (out.includes('FR #1080')) return out;

  out +=
    ' [priority-mcp FR #1080: compile step is CHOOSE-FIELD (prep.err cursor FILL_CHOOSE_*), not row INSERT. ' +
    'Edit **FORMCLTRIGTEXT** for the column (TRIG -1 / CHOOSE-FIELD); this form may have **zero** FORMTRIGTEXT rows. ' +
    'CHOOSE query on this build: **two** SELECT columns only — remove the third sort literal (parse error at the comma). ' +
    'Playbook: docs/skill-sources/programming/FORM_PREP_CHOOSE_FIELD.md]';

  return out;
}

/**
 * @param {string} line FORMPREPERRS line (with or without TYPE: prefix)
 * @param {string} [contextText] walk/sdk/prep.err text for FR #1080 relabel
 * @returns {string}
 */
export function appendFormPrepLineHints(line, contextText = '') {
  let out = appendChooseFieldParseHint(line, contextText);
  out = appendErrmsgDictionaryHint(out);
  return out;
}

/**
 * @param {string} line FORMPREPERRS line (with or without TYPE: prefix)
 * @returns {string} line plus an agent hint when it matches the missing-message pattern
 */
export function appendErrmsgDictionaryHint(line) {
  const raw = String(line || '').trim();
  if (!raw) return raw;
  const m = raw.match(NO_MSG_RE);
  if (!m) return raw;

  const num = m[1];
  const columnTrig = COLUMN_TRIG_MARKERS.test(raw);
  const primaryTable = columnTrig ? 'TRIGCLMSG' : 'TRIGMSG';
  const contTable = columnTrig ? 'TRIGCLMSGTEXT' : 'TRIGMSGTEXT';
  const hint =
    ` [priority-mcp FR #1070: system DB only; EXEC = form T$EXEC/EXEC.EXEC; NUM=${num}. ` +
    `Row/form trigger (FORMTRIGTEXT) → TRIGMSG (+ TRIGMSGTEXT). ` +
    `Column trigger (FORMCLTRIGTEXT) → TRIGCLMSG (+ TRIGCLMSGTEXT). ` +
    `Form Generator Error & Warning Messages → FORMMSG. ` +
    `EXTMSG is not ERRMSG/WRNMSG text. ` +
    `This line looks like a ${columnTrig ? 'column' : 'row/form'} trigger — check ${primaryTable} first (+ ${contTable} if multi-line). ` +
    `Custom messages: NUM > 500. Do not UPDATE EXECPREPLOCK.UPD.]`;

  return raw + hint;
}