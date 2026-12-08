/**
 * FR #1044: WCF session / "already connected" helpers.
 * priority-web-sdk 3.0.x exports no server logout — sequential CLI must reuse a stable devicename.
 */

export function resolveDeviceName(instance, override = '') {
  const explicit = String(override || '').trim();
  if (explicit) return explicit;
  const fromRow = String(instance?.devicename || instance?.deviceName || '').trim();
  if (fromRow) return fromRow;
  const id = String(instance?.id || 'default').trim() || 'default';
  return `priority-saas-wcf-${id}`;
}

export function isAlreadyConnectedMessage(text) {
  const m = String(text || '');
  return (
    /already connected/i.test(m) ||
    /another device/i.test(m) ||
    /another workstation/i.test(m) ||
    /working in the system at another/i.test(m)
  );
}

export function alreadyConnectedFromMessages(messages) {
  for (const row of messages || []) {
    if (isAlreadyConnectedMessage(row?.message)) return true;
    if (String(row?.type || '').toLowerCase() === 'error' && String(row?.code || '') === 'ipwarning') {
      return true;
    }
  }
  return false;
}

/** Map empty catalog reads to login_already_connected when WCF surfaced ipwarning / connected elsewhere. */
export function reasonForEmptyNamedRow(messages, { defaultReason = 'name_missing' } = {}) {
  if (alreadyConnectedFromMessages(messages)) {
    const sample =
      (messages || []).map((m) => String(m?.message || '').trim()).find((t) => t.length > 0) ||
      'User already connected on another device';
    return { ok: false, reason: 'login_already_connected', message: sample.slice(0, 400) };
  }
  return { ok: false, reason: defaultReason };
}
