# 0055. A save that fails while it writes says why

Date: 2026-12-22
Status: accepted 2026-12-22; the list of departures superseded by 0056
Supersedes: 0054 in part (the list of departures)

## Context

R-030 left open what Notepad shows when a save fails once the name is chosen. Measured in stage 08
(`docs/notepad-reference.md`, "Saving and opening errors"): string 26 when Windows denies access,
and Windows' text for the error when the file cannot be made, never string 14. But when the file
opens and the write fails, provoked by locking the file's bytes from another process, Notepad
shows `The operation completed successfully.` after Save As, the text of no error, and after
Ctrl+S it opens Save As without a word. ADR 0045 already refused that box after a cancelled save,
because it says the opposite of what happened. A full disk itself was not measured, no small
volume being at hand. In this program every write goes to a new file (R-031), so a full disk is
the likeliest failure of a save, and Save As on the same disk would fail again. Asked in the
session, the owner accepted the recommendation below on 2026-12-22.

## Decision

A save that fails while it writes shows Windows' text for the error that stopped it, after Save As
and, on a full disk, after Ctrl+S too: `There is not enough space on the disk.`, captioned with the
program's name, with the warning icon and `OK` (R-030, R-031). Every other failure of Ctrl+S, but for
a file over 4 GiB, which shows string 7 (ADR 0048), opens Save As without a message, as in Notepad.
This is one more departure from Notepad, added to the lists of ADR 0042, ADR 0045, ADR 0047,
ADR 0049, ADR 0050, ADR 0052 and ADR 0054, which otherwise stay as they are.

## Alternatives rejected

- **Notepad's box, as measured.** It tells the user that a save succeeded when nothing was saved.
- **String 14**, `Cannot create the ... file.`, which the plan had foreseen. Notepad was not seen to
  show it, and "Make sure that the path and file name are correct" sends the user to look for the
  wrong cause.
- **Save As after Ctrl+S on a full disk, without a word.** The user would not learn that the disk is
  full, and would try the same disk again.

## Consequences

- An error that carries no code of Windows' shows string 14 on a save and string 1 on an open:
  the text of code 0 is the very box refused here.
- `R031_AFullDisk_ShowsWindowsText_AndLeavesTheFileAsItWas`,
  `R030_AnErrorWithoutACode_ShowsStrings1And14` and
  `R030_CtrlSOnAFileThatCannotBeWritten_OpensSaveAs_OfferingItsName` hold the three cases. The full
  disk is an error thrown while the new file is flushed, not a real one.
