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

(filled at wrap-up)
