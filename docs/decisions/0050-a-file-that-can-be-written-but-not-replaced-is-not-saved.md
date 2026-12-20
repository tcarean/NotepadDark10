# 0050. A file that can be written but not replaced is not saved

Date: 2026-12-20
Status: accepted 2026-12-20; the list of departures superseded by 0052
Supersedes: 0049 in part (the list of departures)

## Context

A save makes a new file in the original's folder and puts it in the original's place (R-031, ADR
0042). That takes more than the right to write the original: the right to add a file to its folder,
the right to delete it, and no other program that holds it without sharing deletes. A review of
stage 04 found three kinds of file that Notepad saves and this program does not. Notepad was
measured on 2026-12-20 (`docs/notepad-reference.md`, "Saving and opening errors"): it writes in
place, and saved all three without a message. A file another program has open for writing is no
such case: there Notepad opens Save As too. The owner accepted the three refusals, in chat on
2026-12-20.

## Decision

A save is refused, though the user may write the file, when:

- the user may not add files to its folder (`AccessDenied`);
- the user may not delete it (`AccessDenied`);
- another program has it open for reading without sharing deletes, and does not let it go within
  about 2 s (`InUse`).

Ctrl+S then opens Save As, as for a file that cannot be written (R-030), the original stays as it
was, and the text keeps its changes and its `*`. They are three more departures from Notepad, added
to the lists of ADR 0042, ADR 0045, ADR 0047 and ADR 0049, which otherwise stay as they are.

## Alternatives rejected

- **Writing such a file in place, as Notepad does.** A save that fails half way would leave it
  half-written, which R-031 forbids, and a second way to save would have to be built and tested.
- **Writing in place after a copy of the original is put elsewhere.** The original would still be
  half-written after a crash, and the user would have to find the copy and know what it is.

## Consequences

- A file like `hosts`, when the user was given rights on the file alone, is saved by Notepad and
  not by this program: the user saves it under another name, or gets rights on the folder.
- The first two are refused before any text is written; the third only at the replace, after the
  whole new file was written, which is then deleted.
- `DocumentSaverTests` covers them: `AFileInAFolderThatTakesNoNewOnes_IsDenied`,
  `AFileTheUserMayWriteButNotDelete_IsDeniedBeforeANewFileIsMade` and
  `AFileAnotherProgramHolds_IsInUse`.
