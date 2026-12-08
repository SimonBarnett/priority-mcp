/**
 * FR #1070: FORMPREPERRS "no message number N" — point agents at the right dictionary table.
 * Authority: docs/skill-sources/programming/FORM_PREP_ERRMSG_MESSAGES.md
 */

const NO_MSG_RE = /no message number\s+(\d+)\s+for\s+/i;

const COLUMN_TRIG_MARKERS =
  /CHECK-FIELD|CHOOSE-FIELD|POST-FIELD|PRE-FIELD|SEARCH-FIELD|DEFAULT|FORMAT|ZOOM/i;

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