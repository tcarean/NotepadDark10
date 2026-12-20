# 0049. A save that cannot replace the file as it was is refused

Date: 2026-12-20
Status: accepted 2026-12-20; the list of departures superseded by 0050
Supersedes: 0047 in part (the list of departures)

## Context

A save writes a new file and puts it in the original's place (R-031, ADR 0042). The review rounds of
stage 04 met two files the user may write, so that writing in place would do, but for which that
does not work. Where the user may not change permissions, as on a share that grants no more than
Change, the new file keeps what its folder gives it, and that can let in users the original does
not. And `ReplaceFile` takes no named stream of a file (`a.txt:note`): it fails with error 123.
What Notepad does with either was not measured; it writes in place, so it most likely saves both.
The owner accepted both refusals, in chat on 2026-12-20.

## Decision

Both saves are refused before any text is written, as a file that cannot be written is (R-030): Ctrl+S
opens Save As, and the text keeps its changes and its `*`. They are two more departures from
Notepad, added to the lists of ADR 0042, ADR 0045 and ADR 0047, which otherwise stay as they are.

## Alternatives rejected

- **Saving with the folder's permissions.** A private text would become readable by others, for good
  and without a word.
- **Writing such a file in place.** A save that fails half way would leave it half-written, which
  R-031 forbids, and a second way to save would have to be built and tested.

## Consequences

- When the folder's permissions let in nobody more, the save goes on, and an entry only the original
  had, as another user's, is lost (`docs/design/editing.md`, "The permissions").
- When the original's permissions become stricter while the text is written, and the new file's may
  not be changed, the save is refused at the replace, the original untouched.
- `DocumentSaverTests` covers both: `R031_AStricterFileWhosePermissionsTheUserMayNotChange_IsDenied`,
  `R031_AccessTakenAwayThatTheNewFileWouldKeep_IsDenied` and
  `AStreamOfAFile_IsDeniedBeforeAnythingIsWritten`. A real share was not tried: OWNER RIGHTS on a
  local file stands in for it.
