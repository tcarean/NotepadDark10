# Requirements

The source of truth for behaviour. Code follows this file, not the reverse. A behaviour change is
first an edit here (status `draft`), then a test, then code (status `implemented`).

Rules for entries:

- IDs are `R-NNN`, assigned once, never reused. A dropped requirement keeps its ID with status `dropped`.
- Status is one of `draft`, `accepted`, `implemented`, `dropped`.
- Describe observable behaviour, with one concrete example that includes numbers. No adjectives.
- Tests carry the ID in their name: `R001_NoArguments_WritesNothing_Exit0`.
- Error behaviour is a requirement too.

| ID | Status | Requirement |
| --- | --- | --- |
| R-001 | implemented | NotepadDark10 does nothing yet: run with or without arguments, it writes nothing to standard output or standard error and exits with code `0`. Example: `notepaddark10 one --two 3` prints `0` characters and exits `0`. |

## Dropped

None yet. Move rows here with status `dropped` and one line saying why.
