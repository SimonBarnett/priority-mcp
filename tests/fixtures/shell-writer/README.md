# Shell writer golden fixtures

Decoded UTF-16 LE envelope text for offline `priority-shell.exe` tests (FR #1115).

| file | source shape | trim |
| --- | --- | --- |
| `dbi-min.txt` | Desktop shell 8363 | Begin, Title, NOTE, two DBI blocks, End — representative DBI bodies |
| `bring-min.txt` | Desktop shell 8037 | Header plus first BRING lines only (body trimmed for repo size) |

JSON specs that round-trip these files: `dbi-min.spec.json`, `bring-min.spec.json`.