# On-prem bob ear: outbox drain and truncate recovery (FR #1075)

Priority agents on a machine with a live **bob ear** send AIRC / shop traffic by
appending complete UTF-8 lines (no BOM) to `<bob home>\outbox.txt`. The ear
drains only lines that start with `PRIVMSG ` and tracks its read offset in
`outbox.txt.pos` (canonical name; legacy `outbox.pos` is migrated on load).

## Symptom

The ear stops sending new lines. `outbox.txt.pos` stays fixed while
`outbox.txt` keeps growing, or after you **truncate** `outbox.txt` back to the
`pos` value and append a short `PRIVMSG`, `pos` still does not move and nothing
reaches IRC.

## Cause

The ear had already read through the **old end** of the file. Its byte offset
is **past EOF** on the shorter file. It waits for more bytes beyond that offset;
a single new line appended at the end is not enough if the file is still shorter
than the offset the ear remembers.

## Recovery (do this, not repeated truncate)

1. Note the **file length in bytes before the truncate** (or any length clearly
   **greater** than the current `outbox.txt.pos` value).
2. If a truncate-to-`pos` did not resume sending, **do not** truncate to the
   same `pos` again.
3. **Pad** the file: append blank lines (or other harmless filler) until the
   file is **longer than the pre-truncate size** (in one incident, ~200
   newlines past the truncated end was enough).
4. Append the real `PRIVMSG` line again (UTF-8, newline-terminated).
5. Confirm the ear advances `outbox.txt.pos` and the line appears on IRC / in
   the inbound transcript.

## Related

- Skill: `priority-airc-console` (AIRC `db2_console` on `#wonderland`).
- Product ear reference: SimonBarnett/bobiverse `bob/docs/bob-ear.md` (outbox
  offset and duplicate-ear rules).
- Seat worker outbox under a job folder has **no** `.pos` and is not this file;
  do not use seat-outbox tricks on the ear home outbox.