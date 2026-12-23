# 2026-12-18 Notepad Dark, stage 09: Open and Save As with the Encoding list

Branch: `feature/Add-the-Encoding-list-to-Open-and-Save-As`. Needs: 08. Closes: R-021, R-022,
R-024, R-025, R-028, R-072, R-073, R-074; builds toward R-023.
Read first: R-021 to R-025, R-028, R-072 to R-074; in `docs/notepad-reference.md`: "Encoding
box of the Open and Save As dialogs" and stage 01's facts 19, 21, 22, 23 and 25;
`docs/design/window-model.md`.

## Goal

Open and Save As are Windows' own dialogs with Notepad's `&Encoding:` list in them; a file
named on the command line or dropped on the window opens; New Window starts another window.
ADR 0042 gives the Encoding list a stage of its own, feasibility first.

## Measure first

A scratch WPF program that shows Windows' file dialog through COM (`IFileOpenDialog`,
`IFileSaveDialog`, `IFileDialogCustomize`, `IFileDialogEvents`), declared with
`GeneratedComInterface` (or classic `ComImport` if the generated one cannot create the dialog):

1. The label `&Encoding:` and a drop-down list added with `StartVisualGroup`, `AddComboBox`,
   `AddControlItem` and `EndVisualGroup` stand where Notepad's stand, in Open and in Save As
   (stage 01's screenshots). The chosen item is read back after OK.
2. The filters of strings 20 and 21, the titles `Open` and `Save As`, the offered name `*.txt`.
3. `.txt` is added to a name without an extension only under the first filter: by
   `SetDefaultExtension` switched in `OnTypeChange`, or as stage 01 measured Notepad does it.
4. The dialog is modal to its owner window, is drawn for the owner's monitor scaling, and
   returns a path longer than 260 characters whole.

If 1 cannot be made to match, report with the screenshots: the owner chooses between the
nearest placement and another way.

## Design

App:

- `Interop/FileDialogs/`: the COM interfaces and the class IDs; nothing else knows COM.
- `ShellFileDialogs` implements `IFileDialogs`: Open lists `Auto-Detect` (selected), `ANSI`,
  `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `UTF-8 with BOM`; Save As lists what stage 01 measured,
  set to the document's encoding, with the name `*.txt` for an `Untitled` text and the file's
  own name otherwise, in the folder Notepad would start in. Windows' own overwrite question
  stays Windows'. It replaces `StockFileDialogs`, which is deleted.
- Drop: the window allows drops of files; one file goes to `WindowModel.OpenPath`; several as
  stage 01 measured.
- `App.OnStartup` hands `Environment.CommandLine` to Core and acts on the request.

Core, `NotepadDark10.Core.Shell`:

- `CommandLine.Parse(raw)`: skips the program's own path, then gives `Empty`, `Open(path)`,
  `Print(path)` or `PrintTo(path, printer, driver, port)`. For `Open` the rest of the line is
  one path, with or without quotes, spaces kept (R-023); `/a` and `/w` as stage 01 measured.
  `Print` and `PrintTo` are parsed now and carried out in stage 18; until then the program
  exits at once for them, without a window.
- `WindowModel.OpenPath(path, encoding)`: `ConfirmDiscard`, then as Open. `StartWith(request)`:
  for a path that does not exist, the name without an extension and string 2 with its answers,
  each as stage 01 measured (fact 21).
- New Window (R-021): `IShell.StartNewWindow()`; nothing in this window changes. Where the new
  window appears follows fact 25.
- The encoding chosen in Open is passed to `FileOpener` (a kind, or detect); the status bar
  shows the result (R-028).

## Steps

1. Core tests first, red: `R023_` the parse table: no argument, a plain path, a quoted path, an
   unquoted path with spaces (R-023's example), `/p`, `/pt` with four quoted arguments, the
   switches of stage 01, a path that does not exist with each answer to string 2; `R022_`
   R-022's example (`é` as the byte `E9` opens as `ANSI`); `R025_` R-025's example (`ăîș` saved
   as `ro` in UTF-8 writes `ro.txt`, 6 bytes, and in ANSI asks string 27 first); `R028_` each
   mark and R-028's two examples through Open with `Auto-Detect`, and a forced kind;
   `R021_` the shell asked once, the window's document untouched; `R024_` `OpenPath` after the
   prompt, for each answer; `R072_` R-072's example, with `/a` and with `/w`; `R073_` R-073's
   example, nothing shown after Cancel and no file written, and the same over an existing
   `ro.txt`, whose bytes, size and times stay; `R074_` R-074's example, the NUL
   written back as `00`.
2. In-process UI tests, red: a `Drop` event carrying one file reaches `OpenPath`.
3. The interop, `ShellFileDialogs`, the drop, the startup.
4. `Category=Desktop`, driving the real dialogs through UI Automation: Open with `ANSI` chosen
   shows `ANSI` in the status bar; Save As offers `*.txt` and the document's encoding, and
   `ro` under the first filter becomes `ro.txt`; Ctrl+Shift+N gives two processes; the program
   started with `C:\...\a b.txt` unquoted opens it; started with a missing path shows string 2.
5. `docs/design/file-dialogs.md` with its row: the COM pieces, the Encoding group, the
   extension rule. `docs/design/window-model.md`: startup.
6. `README.md` (opening a file from the command line), `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- By hand, beside Notepad: Open and Save As side by side; the Encoding list in the same place
  with the same items.
- The eight requirements set to `implemented`.

## What deviated

- **Notepad's code was read, not only its behaviour.** `dumpbin` disassembles `notepad.exe` in under a
  second, and the calls to Windows show how it sets up its dialogs, takes the command line apart and
  answers a drop. Each fact was then tried on the renamed copy, on a desktop of its own; those only read are
  marked so in the reference.
- **Drag and drop was measured without the owner**: a `WM_DROPFILES` sent to the copy, which is what
  Explorer's drop becomes for a window that accepts files as Notepad's does. Of several files the first
  opens (R-024). No drop was made with the mouse, in Notepad or in the program.
- **No event of the dialogs is listened to.** Windows adds the extension by the default one and the type
  selected, so `OnTypeChange` and `IFileDialogEvents` are not declared.
- **`Environment.CommandLine` is not used**: .NET puts it together again from the arguments, and a path
  without quotes loses its double spaces. The App calls `GetCommandLineW`.
- **`StartRequest` is one record with an action**, and `/pt` keeps the printer alone: Notepad reads neither
  the driver nor the port.
- **`FileOpener` with `UTF-8` given** took a file with a mark for `UTF-8 with BOM`. The list made that
  reachable; the mark is now text, as in Notepad.
- **Corrected by the owner's answers on 2026-12-23:** what OK in string 27 writes and shows (R-025,
  ADR 0056), with new expected bytes in `R025_SavingInAnsi_WhatAnsiCannotHold_Asks_AndOkSaves`; a missing
  folder on the command line, which asks nothing (R-023); the recent files (R-079, new). The text Notepad
  keeps when Windows restarts it is the draft R-080, for a stage of its own.
- **Departures found on the way:** ADR 0057. Notepad's Open finds the encoding from the first 1,024 bytes.
- **A path over 260 characters** comes back with short names where the disk keeps them, the folders' and the
  file's own.
- **R-023 stays `accepted`:** stage 18 prints.
- **Beside Notepad** the dialogs were compared by their fixtures, control by control, not by eye. The 20
  desktop tests passed in one run on 2026-12-23, seven of them new, on the code before the review.
- **Left as stage 08 built them:** after Save in the save prompt, a Save As that fails opens again in Notepad
  with the same name, where the program stops the action (R-026); and for a file that is gone by then
  Notepad's Save As offers no name, where the program offers the file's (R-025). ADR 0058, which
  the owner accepted on 2026-12-23.
- **The review loop** (2026-12-23). The first round, on the whole diff, found that Save As offered
  `notes.bak.txt` for `notes.bak`, as it was given the name and not the file (the feasibility test had tried
  the two calls on `.txt` and `.log` alone); that Windows' refusal of a dialog could end the program with its
  text, for the errors the framework makes other exceptions of; and that a name typed in other letters
  showed so in the title. The second, on those fixes, found that a stream of a file with a name of one letter
  then ended the program at its start, and that on a share a long path could offer a folder's name. Each was
  fixed after a red test. The third, on those, found nothing above low.
- **The low findings left:** a file opened by a short name the framework does not expand (`\\?\C:\...\ALONGN~1.BAK`,
  or in a folder under one the user may not list) shows that name, and Save As offers it with `.txt`; a file
  that is gone is offered in the letters typed on the command line, not in the disk's, and by no name when
  its path stood in quotes with a folder's short name; a path of over 260 characters dropped by a program other
  than Explorer is not found.
- **A second review loop**, which the owner asked for on 2026-12-23. Its first round, on the whole diff, found
  what no document named: a file that starts with `.LOG`, which Notepad opens with the time and date at its
  end. Measured, then built at the owner's word (R-081). It also found two more cases of the order of UTF-16
  (ADR 0057, its second departure widened) and that Save As does not encrypt the new file of an encrypted one
  (ADR 0059): the owner keeps both as they are. Fixed after a red test: after OK in string 27 the window went
  on showing the lost characters when the saved file could not be read again; and counting the bytes of text
  typed that ANSI cannot hold had become slow (`SingleByteCodec.GetByteCount`), as each character was looked up.
  The second round, on those fixes, found nothing above low, which ended the loop: a save in ANSI that loses
  characters has Notepad put the time and date into a `.LOG` text again, built at the owner's word (R-081); and
  the new file a Save writes beside an encrypted one is not encrypted (ADR 0059, accepted). Measuring the first
  showed that Notepad's view then goes to the start of the text, where ours stays (ADR 0056, accepted). What was
  written after the second round, the second time and date and the test below, no review has read.
- **`R026_TheSessionEnding_WaitsForThePrompt` failed once** on 2026-12-23, after three runs in which it passed:
  windows of Windows' own for the input methods go while the test asks them, as the program ends, and the 0
  they leave was taken for a refusal (6 times in 56 on desktops of their own, each from such a window). At the
  owner's word a 0 counts only from a window that is still there. All 22 desktop tests then passed in one run, on
  the code of the second loop and what was written after it. They need the app that starts them in front, and
  plain text on the clipboard: two runs before had failed for want of those.
- **Desktop tests after the review** (2026-12-23), 22 with the two new cases of
  `R025_SaveAs_OffersAFilesName_WithNothingAdded`. In the first run two failed: the tests set the name in Save As
  without the dialog being told, which it takes no longer now that it is given the file, as in Notepad. At
  the owner's word they type it (`FileDialogs.Choose`), and in the second run both passed. In that run
  `R022_BothDialogs_HoldTheEncodingList_WhereNotepadsDo`, which had passed in the first, read `ANSI` as selected
  for `UTF-8`: it read the selection from the open list, where the item under the mouse counts as selected
  (shown on a desktop of its own; the list's own selection stays `UTF-8`). At the owner's word it reads it
  with the list closed. In the third run all 22 passed, on the code committed.
