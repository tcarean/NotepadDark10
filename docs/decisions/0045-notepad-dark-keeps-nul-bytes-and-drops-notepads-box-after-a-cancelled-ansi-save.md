# 0045. Notepad Dark keeps NUL bytes and drops Notepad's box after a cancelled ANSI save

Date: 2026-12-18
Status: accepted 2026-12-18; the list of departures superseded by 0047
Supersedes: 0042 in part (the list of departures)

## Context

Stage 01 of the plan measured the facts of Notepad the specification left open
(`docs/notepad-reference.md`, 2026-12-18), and three of them were behaviour no requirement
covered. Notepad shows a NUL byte as a space and writes it back as a space (`20`), so opening and
saving a file changes bytes the user never touched. After Cancel in string 27 (saving in ANSI a
text that ANSI cannot hold) Notepad shows a box `The operation completed successfully.`, which
reads as an error and follows a save that did not happen. The switches `/a` and `/w` force ANSI
and UTF-16 LE. The reference screenshots show Microsoft's program, and those of the Open and
Save As dialogs the owner's folders. The owner took every recommendation put to them, in chat on
2026-12-18.

## Decision

- **Two more departures from Notepad**, added to ADR 0042's list: a NUL byte shows as a space, as
  in Notepad, and is written back as `00` unless edited (R-074); after Cancel in string 27
  nothing more shows and no new file is left behind (R-073). Every other departure stays as
  ADR 0042 lists it.
- **`/a` and `/w` are kept**, as Notepad's (R-072): not a departure.
- **The reference screenshots stay out of git**, in `tests/testdata/large/notepad-reference/`,
  listed in the manifest with their hashes; the measured numbers are committed as the
  `notepad-*` fixtures (`tests/testdata/README.md`).

## Alternatives rejected

- **NUL written back as a space, as Notepad does.** It changes a file's bytes on a save the user
  made for another edit; R-028 already keeps the bytes of invalid sequences as they were for the
  same reason, and a NUL deserves no less.
- **The box after a cancelled save, as Notepad shows it.** Its text says the operation succeeded
  when nothing was saved.
- **Screenshots in git.** They are Microsoft's program and the owner's folders, in a repository
  under the GPL (ADR 0043).

## Consequences

- The text model keeps the bytes a file holds where it shows a space for NUL (stage 03), and the
  save flow (stage 08) shows nothing after Cancel in string 27; each has an acceptance test
  named for its requirement, in stage 09, which closes both.
- A test that compares with a screenshot skips, with a clear message, when the screenshots are
  absent, as every large test file does; the fixtures carry the numbers in every clone.
