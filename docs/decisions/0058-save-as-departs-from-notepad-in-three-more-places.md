# 0058. Save As departs from Notepad in three more places

Date: 2026-12-23
Status: accepted 2026-12-23; the list of departures superseded by 0059
Supersedes: 0057 in part (the list of departures)

## Context

Stage 08 of the plan built the save flows (R-026, R-030) before Notepad's own were measured in full.
Stage 09 measured two that differ (`docs/notepad-reference.md`, "Open and Save As" and "Saving and
opening errors"), and its code review found a third:

- Save As of a file that is gone, itself or with its folder, offers no name in Notepad: it gives
  Windows the file, and Windows finds none. The program offers the file's name, as the test
  `R030_CtrlSOnAFileThatCannotBeWritten_OpensSaveAs_OfferingItsName` has expected since stage 08.
- After Save in the save prompt, a Save As that fails shows its message in Notepad, then opens again with
  the same name. In the program the action stops there, as R-026 says, with the text and its changes in
  the window.
- Of a path of over 259 characters on a share, Windows takes the first ones alone, and can find a folder
  by them (measured on `\\localhost`). Notepad gives Windows the path without a look at what it finds (read
  from its disassembly, not tried with such a path); the program offers only what has the file's name.

Asked after the code review, the owner accepted the three on 2026-12-23.

## Decision

The three stay as the program has them, and join the lists of ADR 0042, ADR 0045, ADR 0047, ADR 0049,
ADR 0050, ADR 0052, ADR 0054, ADR 0055, ADR 0056 and ADR 0057, which otherwise stay as they are:

1. **Save As of a file that is gone offers its name.** The name goes in as a text, so that Windows adds
   `.txt` to one whose extension it does not know (`notes.bak.txt`), as to a name typed.
2. **A Save As that fails after the save prompt is not opened again.**
3. **Save As of a file on a share, by a path of over 259 characters, offers its name** in the same way.

## Alternatives rejected

- **No name for a file that is gone, as Notepad.** The user would type again the name the title still
  shows, to save the only copy left of the text.
- **Save As opened again after it fails.** The user who asked to close the window is then held in a
  dialog, with Cancel the only way back to the text; the program gives the text back at once, and
  closing asks again.
- **Whatever Windows finds on the share.** A folder's name would be offered for the file's.

## Consequences

- `R030_CtrlSOnAFileThatCannotBeWritten_OpensSaveAs_OfferingItsName`,
  `R026_ASaveCancelledOrFailed_StopsTheAction` and `R025_SaveAs_OffersTheNameOfTheFileItself` hold the
  three.
