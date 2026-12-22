# 2026-12-18 Notepad Dark, stage 08: the message boxes, the save prompt and the file flows

Branch: `feature/Add-the-message-boxes-and-file-flows`. Needs: 07. Closes: R-004, R-020, R-026,
R-029, R-030, R-031; builds toward R-015, R-022, R-025 and R-056.
Read first: R-004, R-020, R-022, R-025 to R-031; in `docs/notepad-reference.md`: "Strings",
"The save prompt" and stage 01's fact 24 (every message box); `docs/design/window-model.md`,
`docs/design/editing.md`.

## Goal

New, Open, Save, Save As and Exit work as Notepad's, with the save prompt and Notepad's
messages, drawn by the program so that a theme can reach them. Open and Save As use WPF's stock
file dialogs for now, without the Encoding list, which is stage 09.

## Measure first

1. From the screenshots of fact 24: the rule Windows sizes a message box by (the widest text
   line allowed, the margins, the icon's place, the buttons' size and spacing, the strip under
   them), checked against the short and the long path of at least three messages. Write the
   rule into the reference; the window below implements that rule, not the samples.
2. The same for the save prompt: where the instruction wraps for a path of 200 characters.

## Design

Core, `NotepadDark10.Core.Shell`:

- `Messages`: one factory per message Notepad shows, giving caption, text, icon, buttons and
  default button as stage 01 measured: strings 1, 2, 6, 7, 8, 13, 14, 15, 26, 27, 31 (the last
  with the caption of string 30). `IMessageBoxes.Show(message)` returns the button.
- `ISavePrompt.Ask(pathOrUntitled)` returns `Save`, `DontSave` or `Cancel` (strings 3001 to
  3003, R-026).
- `IFileDialogs`: `ShowOpen(request)` returns a path and an encoding choice (`Auto-Detect` or a
  kind) or nothing; `ShowSaveAs(request)` takes the offered name, the folder and the encoding,
  and returns a path and a kind or nothing.
- `IBackgroundRunner.Run(work, whenDone)`: runs `work` on a worker and `whenDone` on the UI
  thread; the tests' fake runs both at once. While work runs the model is `IsBusy`: it refuses
  commands and input, and the window stays live (R-055, R-056).
- The flows, in `WindowModel`:
  - `ConfirmDiscard()`: with changes, the prompt; `Save` runs the save flow and goes on only
    if it saved; `Cancel` stops. Called by New, Open, a dropped file and every way of closing.
  - New (R-020): an empty document, UTF-8, CRLF, the caret at the start.
  - Open (R-022): `ConfirmDiscard`, the dialog, `FileOpener` on the runner for a file over
    16 MiB, then the new document, or the message of its `OpenError` (strings 26, 1, 8) with
    the old document kept.
  - Save (R-025): an `Untitled` document goes to Save As. In ANSI, when
    `HasCharactersAnsiCannotHold`, string 27 with OK and Cancel first. `DocumentSaver` on the
    runner; on `SaveError`, string 14 with the path, and the changes and the `*` stay (R-030).
  - Save As: the dialog, then as Save with the chosen path and encoding.
  - `RequestClose()`: `ConfirmDiscard`; the window closes only on true. The same for Windows
    ending the session, where false cancels the shutdown (R-026).
- The title and the status bar follow the document after each flow (R-004, R-029).

App:

- `MessageBoxWindow` and `SavePromptWindow`: modal, owned by the window that asked, sized by
  the rules measured above, in the fonts Windows uses for them; the default button, Esc for
  Cancel, the buttons' access keys, the icon's sound. Their templates for `Button` (idle, under
  the mouse, pressed, default, focused, disabled) join `Themes/Controls/`, their colours the
  palette.
- `StockFileDialogs` implements `IFileDialogs` over WPF's `OpenFileDialog` and
  `SaveFileDialog` with the two filters of strings 20 and 21; stage 09 replaces it.
- `DispatcherRunner` implements `IBackgroundRunner`; a wait cursor while busy.
- `MainWindow.Closing` and `Application.SessionEnding` call `RequestClose()`.

## Steps

1. Core tests first, red, with fake dialogs, prompts and a temporary folder:
   `R020_` New after an edit with each answer, and R-020's example; `R026_` each of New, Open,
   Exit and session end with each answer, the prompt's text for `Untitled` and for a full path,
   a save that fails or is cancelled stopping the action; `R004_` the three titles of R-004's
   example through type, Save As; `R029_` the status bar for LF, CR and CRLF files and R-029's
   example through Save; `R030_` strings 26, 1 and 14 with the path in them, the `*` kept, and
   a file another handle appends to opening; `R031_` a save that fails leaves the file
   (through the flow; stage 04 tested the saver); `R022_` and `R025_` with the fake dialog
   (they close in stage 09); the busy state refusing a command while a save runs.
2. In-process UI tests, red: each message of `Messages` and the save prompt, for a short and a
   long path, laid out within 2 px of its fixture (`R006_`), with its texts, default button and
   access keys.
3. The code.
4. `Category=Desktop`: type, Ctrl+S, name the file in the dialog, read the file's bytes; change
   it, close, `Don't Save`; open it again through Ctrl+O; save to a read-only file and read
   string 14 from the box.
5. `docs/design/window-model.md`: the flows and the busy state. `docs/design/app-windows.md`,
   new, with its row: how the program's own boxes are sized and themed.
6. `README.md`, `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- By hand, beside Notepad: the save prompt and three message boxes side by side, Light.
- V-003 again through the flow (the model's Save on `big-1g.txt`), within 15 s.
- The six requirements set to `implemented`.

## What deviated

- **Measured on a desktop of its own.** `MessageBoxW` and `TaskDialogIndirect` called from a scratch
  program gave the fixtures' boxes to the pixel, so the rules were read from some 60 boxes made for it,
  on a separate Windows desktop that showed nothing on the owner's, and the wrapping from
  `DrawTextEx`. The reference had the message boxes' font wrong: Segoe UI 8 pt, not 9.
- **String 14 is never shown for a file error, nor string 1.** Notepad shows string 26 when Windows
  denies access, on saving too, and else Windows' text for the error. R-030 says so now. Both strings
  stay in `Messages` for an error that has no code.
- **A write that fails** shows, in Notepad, the text of no error. Not copied: ADR 0055, a departure the
  owner accepted on 2026-12-22.
- **Two new rows, put to the owner as drafts and accepted on 2026-12-22:** an empty `Untitled` text has
  no changes (R-077, as measured in Notepad, against the letter of R-004 and R-026), and what a held
  file that can no longer be read shows (R-078), which the Progress table had left to this stage. Both
  are `implemented`.
- **The prompt shortens a long path**, which stage 01 had not noted: UI Automation reads it whole. The
  rule is in the reference, and `BoxText` follows it.
- **`IBackgroundRunner.Run(work)` gives the result back** instead of calling `whenDone`: it runs the
  dispatcher meanwhile, as a dialog does, so every flow is a plain method that answers whether it was
  done, and the end of the session can wait for a save. Small files are saved on the UI thread too, not
  on the runner, so that what is typed right after Ctrl+S is not refused.
- **`ShowOpen` takes no request, and `SaveAsRequest` no folder**: Notepad's dialogs open in the folder
  Windows last used them in.
- **The desktop test of a file that cannot be written** saves over one whose permissions deny it: over a
  read-only file Windows' dialog itself refuses. It reads string 26 from the box, not string 14.
- **V-003** now measures the window model's Save: 8.998 s, its recorded figure kept.
- **Beside Notepad by hand:** the prompt and the box of string 26, read from the screen; the other
  boxes against their fixtures, in the gate, not by eye.
- **Added on the way:** the view keeps its top line across a save that reads the text anew
  (`SaveRequest.ViewTop`), and `AppProcess` answers the save prompt when a test ends.
- **A desktop test of stage 07 was red:** `R010_TiltingTheWheel_ScrollsAcross` gave 0 where it expects 24,
  six runs of six, one of them on stage 07's own build. `DesktopInput.Tilt` moved the pointer and tilted at
  once, before the program knew that the pointer was over the text. At the owner's word it now waits
  between the two (`Settle`), and the test is green; what it expects is unchanged.
- **Not done:** Ctrl+C in a message box, which copies its text in Windows' (stage 20).
- **The review loop** (2026-12-22). The first round, on the whole diff, found that a held file which
  could no longer be read left the view on the old text after an edit, New or Open, and could end the
  program (R-078); that an open dialog held the end of the session with nothing to save (R-026); that a
  file error while the window closes would close it, its changes lost; and that Ctrl+S on a read-only ANSI
  file asked string 27 before Save As. Each was fixed after a red test. The second, on those fixes, found
  nothing above low; its two wrong sentences and a test that asked the wrong question were corrected.
- **The low findings, fixed at the owner's word** (2026-12-22): whether a large ANSI text's file can be
  written is asked by the runner; a file that fails in the middle of any flow is told by the flow, at the
  end of the session too; Save As opens before string 27 whenever the file can be found refused before the
  text is written; a large file being opened no longer holds the end of the session; the size of a file
  opened through a symbolic link is the file's. The last has a test that runs only where Windows lets the
  user make such a link, which the reference machine does not: there it is skipped, and was not seen red.
  A third round, on these, found two low ones they had brought, fixed too after a red test: every file was
  opened on the UI thread for its size, and the file `CanWrite` tries could stay behind. Those last two
  fixes had no round of their own.
