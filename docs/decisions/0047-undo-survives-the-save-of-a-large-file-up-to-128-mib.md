# 0047. Undo survives the save of a large file when it would put back at most 128 MiB

Date: 2026-12-20
Status: accepted 2026-12-20; the list of departures superseded by 0049
Supersedes: 0045 in part (the list of departures)

## Context

Notepad keeps its one level of undo across a save, and a run of typing goes on across it (R-032).
A file over 256 MiB is read from the disk while it shows (R-059), and a save puts a new file in
its place (R-031), so the text is then read from the new file and what the last edit took out is
gone with the old one, unless it is copied first. Stage 04 of the plan measured the copy
(`docs/design/editing.md`, 2026-12-20): 64 MiB take 0.18 s, 128 MiB 0.31 s and 256 MiB 0.63 s at
most, and ASCII text keeps twice its size in memory. Saving 1 GiB takes about 7 s. The owner was
given the figures and took the recommendation, in chat on 2026-12-20.

## Decision

After a save from which the text is read anew, the undo step is kept when the text it would put
back spans at most 128 MiB in the file, and dropped when it is larger. This is one more departure
from Notepad, added to the lists of ADR 0042 and ADR 0045, which otherwise stay as they are. A
file of up to 256 MiB is kept in memory and always keeps its undo.

## Alternatives rejected

- **A limit of 64 MiB.** It saves 0.13 s of a save of seconds, and drops more edits.
- **Dropping the step at every such save.** One letter typed could no longer be undone.
- **Keeping the old file's bytes open until the next edit, with no limit.** As Notepad, but the
  disk space of the old file, up to 4 GiB, would stay taken with nothing to show for it, and the
  text model would need a third source.

## Consequences

- Undo is grey after saving a file over 256 MiB whose last edit took out more than 128 MiB, as
  after Select All and Delete, or after a Replace All, which takes out the whole text.
- An invalid byte sequence that such an undo puts back comes back as `�`, the copy being text.
- `DocumentSaverTests` covers both sides of the limit, with a smaller one.
