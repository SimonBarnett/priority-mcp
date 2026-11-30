/** FR #854: ENAME = search filter used for scoped edit and prepare error scrape. */

export function enameSearchFilter(field, name) {
  const ename = String(name || '').trim();
  return {
    or: 0,
    QueryValues: [{ field, fromval: ename, toval: '', op: '=', sort: 0, isdesc: 0 }],
  };
}
