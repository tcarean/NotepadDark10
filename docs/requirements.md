# Requirements

The source of truth for behaviour. Code follows this file, not the reverse. A behaviour change is
first an edit here (status `draft`), then a test, then code (status `implemented`).

Rules for entries:

- IDs are `R-NNN`, assigned once, never reused. A dropped requirement keeps its ID with status `dropped`.
- Status is one of `draft`, `accepted`, `implemented`, `dropped`.
- Describe observable behaviour, with one concrete example that includes numbers. No adjectives.
- Tests carry the ID in their name: `R004_ANewWindow_IsTitledUntitled`.
- Error behaviour is a requirement too.

## What NotepadDark10 becomes

Notepad Dark for Windows 10 is a copy of the Notepad of Windows 10, identical to it except where a
requirement below says otherwise: a menu of dark themes, its own name, a Help menu without help,
an About window with its own copyright, and large files, up to 4 GiB. "As Notepad" means Notepad
10.0.19041.4522 as measured on the owner's machine and recorded in `docs/notepad-reference.md`;
"string N" is the text of that file's Strings table with that ID, with "Notepad" replaced as R-003
says; "(to measure)" marks a fact of Notepad that file's "To measure" list holds, measured before
it is built. Behaviour this file does not specify is Notepad's, and a difference from Notepad not
listed in ADR 0042 or ADR 0045 is a bug. Why the copy departs from Notepad where it does is in
those two records (ADR 0045 adds two departures to ADR 0042's list); the platform is ADR 0041,
the licence ADR 0043.

### How the figures are measured

A figure for speed or memory holds on the owner's machine (`docs/notepad-reference.md`, "The
reference") and is measured by a validation case before its requirement is `implemented`.

- **Files.** The validation case generates them. `big-1g.txt` is 1,073,741,824 bytes of ASCII:
  13,421,772 lines of 78 characters followed by CRLF, then a last line of 64 characters with no
  line end, 13,421,773 lines in all. Line n is n in 10 digits, a space, and then the letters `a`
  to `z` repeated over and over up to its length; on lines 1 to 1,000,000 the last 6 letters are
  `needle` instead. No line holds `zzz`. `one-line-100m.txt` is 104,857,600 bytes of the letter
  `a`, with no line end.
- **Cache.** The file is on the SSD and out of Windows' file cache: written before a restart and
  not read since, or with the standby list emptied (RAMMap, as administrator).
- **Time.** A time runs from the moment the action reaches the program (OK in the Open dialog,
  the key pressed, the click) to the first frame on screen that shows its result; for a file
  given on the command line, from the start of the process.
- **Memory.** Memory is the process's private bytes, sampled every 100 ms from the action until
  10 s after it.

## Product

| ID | Status | Requirement |
| --- | --- | --- |
| R-002 | accepted | Notepad Dark for Windows 10 is a WPF application on .NET 10 for x64 Windows 10 version 22H2 (build 19045). It needs nothing installed beforehand: its installer (R-063) brings what it needs. Later builds, Windows 11 among them, are not refused and not tested. Example: in a virtual machine with Windows 10 22H2 x64 and no .NET runtime, installing it and starting it from the Start menu shows the main window. Error: on a build below 19045, on 32-bit Windows or on ARM64 Windows, the installer shows `Notepad Dark for Windows 10 needs 64-bit (x64) Windows 10 version 22H2 or later.` and installs nothing. |
| R-003 | accepted | The program calls itself `Notepad Dark for Windows 10` wherever Notepad calls itself `Notepad`: the title (R-004), the caption of every message box and of the save prompt, the Help item `&About Notepad Dark for Windows 10` and the window it opens, `About Notepad Dark for Windows 10`, the caption `Notepad Dark for Windows 10 - Goto Line`, the Start menu shortcut and the entry in Settings > Apps. Its executable is `NotepadDark10.exe`. Example: searching for `zzz` in a text without it shows a message box captioned `Notepad Dark for Windows 10` that reads `Cannot find "zzz"`. |
| R-004 | accepted | The window's title is `<*><name> - Notepad Dark for Windows 10`: `*` while the text has changes not saved (an Undo that brings back the saved text leaves it), then the file's name with its extension and without its folder, or `Untitled` before the text is first saved. Example: a new window is titled `Untitled - Notepad Dark for Windows 10`; after typing `a`, `*Untitled - Notepad Dark for Windows 10`; after saving it as `C:\Notes\list.txt`, `list.txt - Notepad Dark for Windows 10`. |
| R-005 | accepted | The program has its own icon, not taken from Windows: a notepad page in the Graphite colours, drawn in the plan and approved by the owner before the first release; one `.ico` with images of 16, 20, 24, 32, 40, 48, 64 and 256 px, shown on the title bar, the taskbar, Alt+Tab, the Start menu, Settings > Apps and the About window. Example: at 100 % scaling the title bar shows the 16 x 16 image. |
| R-006 | accepted | With the theme Light (R-013), the main window and each window the program draws (R-015) have the controls, texts, access keys, sizes and positions of Notepad's, within 2 px at 100 % scaling, except for the title (R-004), the icon (R-005), the Options menu (R-013), the Help menu (R-009) and the About window (R-047). A test checks it: each control's bounding rectangle, read through UI Automation, against the same control's in Notepad, and the reference screenshots of `docs/notepad-reference.md` for the look. The text area draws with WPF's display text formatting and its font size rounded to whole pixels, as GDI rounds it, so that Consolas 11 pt advances 8 px a character, as in Notepad; glyphs may still differ by antialiasing. Example: the Go To Line dialog's client area is 249 x 98 px (166 x 60 DLU in MS Shell Dlg 8 pt), with `Go To` at 55,39 DLU. |

## Menus and keys

| ID | Status | Requirement |
| --- | --- | --- |
| R-008 | accepted | The menu bar holds `&File`, `&Edit`, `F&ormat`, `&View`, `O&ptions`, `&Help`. File, Edit, Format and View hold exactly Notepad's items, separators, access keys and shortcut texts (`docs/notepad-reference.md`, "Menus"). Example: the Edit menu holds 13 items in 4 groups; its 7th is `&Find...` with `Ctrl+F` right-aligned. |
| R-009 | accepted | The Help menu holds one item, `&About Notepad Dark for Windows 10`: Notepad's `View &Help`, `Send &Feedback` and the separator after them are gone, and F1 does nothing. Example: Alt+H opens a menu of 1 item; F1 in the text area changes nothing. |
| R-010 | accepted | Every key of Notepad's accelerator tables except F1, and every key of its text area (`docs/notepad-reference.md`, "Accelerators"), does what it does in Notepad, whatever the keyboard layout; Ctrl with the mouse wheel zooms (R-045). Example: Ctrl+W closes the window as Exit does, with the save prompt first when there are changes; Ctrl+Numpad 0 restores the zoom to 100 %. |
| R-011 | accepted | Menu items are enabled and checked as in Notepad (`docs/notepad-reference.md`, "Enabled and checked"). Example: with `alpha` selected, Cut, Copy, Delete and Search with Bing are enabled; with Word Wrap on, Go To is grey; with an empty text, Find, Find Next and Find Previous are grey and Replace is enabled. |
| R-012 | accepted | Right-click, Shift+F10 and the Menu key in the text area open a context menu with `&Undo`, `Cu&t`, `&Copy`, `&Paste`, `&Delete` and `Select &All`, in Notepad's order and groups, enabled as in Notepad's context menu (`docs/notepad-reference.md`, "Enabled and checked"): unlike the Edit menu, it greys Select All when the whole text is selected; Notepad's right-to-left reading order and Unicode control character items are left out (ADR 0042); it has no `Search with Bing...`, as Notepad's has none. Example: right-clicking with `beta` selected shows Cut enabled; with nothing selected, Cut is grey; after Ctrl+A, Select All is grey. |
| R-075 | draft | The text area's context menu leaves out the items Windows adds to Notepad's when an input method is installed, `Open IME` and `Reconversion` (measured on the reference machine; a departure no ADR lists yet). Example: with the Japanese input method installed, right-clicking the text area shows no `Open IME`. |

## Themes

| ID | Status | Requirement |
| --- | --- | --- |
| R-013 | accepted | Between View and Help, the menu `O&ptions` holds the submenu `&Theme` with 9 items in 4 groups, split by separators: `&Light`; `&Carbon`, `&Graphite`, `&Ash` (neutral greys); `&Midnight`, `&Slate`, `S&teel` (greys toward blue); `&Forest`, `Sag&e` (greys toward green). The current theme carries a radio mark. Choosing one applies it at once, without a restart, to the whole window and to its open Find or Replace dialog, and saves it (R-050). Example: Alt+P, T, G turns the window to Graphite, and Options > Theme then shows the mark on `Graphite`. |
| R-014 | accepted | Light uses Windows' own colours, as Notepad does, so the window looks as Notepad's (R-006). Each dark theme uses the colours of the table "Theme colours" below. Example: in Graphite the text area is `#1E1E1E` with text `#D4D4D4`, and selected text is `#FFFFFF` on `#2F5F93`. |
| R-015 | accepted | A theme colours the title bar, the menu bar and every menu, the text area with its caret and selection, the scroll bars, the status bar, and every window the program draws: Find, Replace, Go To Line, Font, Page Setup, Printing, About, the save prompt and the message boxes (ADR 0042). For a dark theme the title bar is Windows' dark title bar, redrawn at once when the theme changes; with Windows' `Show accent colour on title bars` on, it keeps the accent colour, as every window does. Windows' own dialogs, Open, Save As and Print, keep Windows' colours (Page Setup has no `&Printer...`, R-048). Example: in Slate the Find dialog's background is `#242F3D`, its `Find what` box `#1B2430` with a `#77818D` border. |
| R-016 | accepted | In every dark theme the WCAG 2 contrast ratio is at least: 7.0 for the text area's text on its background; 7.0 for menu and status bar text on theirs; 4.5 for selected text on the selection, focused or not; 4.5 for menu text on the item under the mouse; 3.0 for grey (disabled) text on the menus' colour; 3.0 for the scroll thumb on its track; 3.0 for borders, separators and the focus rectangle on the menus' colour; 4.5 for links on the menus' colour. A unit test computes them from the program's theme table, and another checks that table against the table "Theme colours" below. Example: Steel, the lowest in each, measures 9.80, 8.84, 5.27 (5.89 unfocused), 6.45, 3.50, 3.07, 3.15 and 4.67. |
| R-017 | accepted | While a Windows high-contrast theme is on, the window uses Windows' high-contrast colours whatever theme is chosen; choosing a theme meanwhile is saved and shows once high contrast is off. Example: with High Contrast Black on, choosing Forest leaves the window in High Contrast Black; turning high contrast off shows Forest. |
| R-018 | accepted | A user with no settings (R-050) starts with the theme Graphite. Example: the first start after installing shows the text area `#1E1E1E`. |
| R-019 | accepted | A theme chosen in one window applies to that window and to every window opened after it; windows already open keep theirs until they close, and a window writes the theme to the settings only when its Theme menu is used. Example: with two windows open, choosing Ash in the first leaves the second as it was; New Window then opens in Ash; closing the second window leaves Ash saved. |

## File

| ID | Status | Requirement |
| --- | --- | --- |
| R-020 | accepted | New (Ctrl+N) shows the save prompt (R-026) first when there are changes, then empties the window: an `Untitled` text in UTF-8 with Windows (CRLF) line ends, the caret at line 1, column 1. Cancel in the prompt leaves everything as it was. Example: after editing `list.txt`, Ctrl+N then `Don't Save` shows `Untitled - Notepad Dark for Windows 10` and the status bar parts `Ln 1, Col 1`, `Windows (CRLF)`, `UTF-8`. |
| R-021 | accepted | New Window (Ctrl+Shift+N) starts another Notepad Dark process with an empty `Untitled` window; the first window is unchanged. Example: with `list.txt` open, Ctrl+Shift+N shows a second window titled `Untitled - Notepad Dark for Windows 10`, and the taskbar shows 2 windows. |
| R-022 | accepted | Open (Ctrl+O) shows the save prompt first when there are changes, then Windows' Open dialog titled `Open`, with the filters `Text Documents (*.txt)` (selected) and `All Files  (*.*)` (two spaces, as Notepad shows it) and Notepad's `&Encoding:` list (`Auto-Detect` selected, `ANSI`, `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `UTF-8 with BOM`). The file opens in the chosen encoding, or the detected one (R-028). Example: opening `C:\Notes\list.txt`, 3 lines whose second holds `é` as the single byte `E9`, shows its 3 lines, the title `list.txt - Notepad Dark for Windows 10` and the status bar part `ANSI`. |
| R-023 | accepted | `NotepadDark10.exe <path>` opens `<path>`, taking the rest of the command line as one path, quoted or not; a name without an extension that does not exist opens `<name>.txt` when that exists. A path that does not exist asks string 2, naming the path as typed, with `.txt` added to a name without an extension: Yes creates the file, empty, and opens it; No opens an empty `Untitled` window; Cancel ends the program with no window. `NotepadDark10.exe /p <path>` prints the file on the default printer with the saved page setup, shows no main window, and exits; `/pt <path> <printer> <driver> <port>` prints on `<printer>` (to measure in stage 18: what Notepad shows and does with `/p` and `/pt`). Example: `NotepadDark10.exe C:\My Notes\a b.txt`, without quotes, opens `C:\My Notes\a b.txt`. |
| R-024 | accepted | Dropping a file from Explorer on the window opens it as Open does, after the save prompt when there are changes. (To measure in stage 09: what Notepad does with one file dropped, and with two at once.) Example: dropping `C:\Notes\list.txt` on an unchanged window shows `list.txt - Notepad Dark for Windows 10`. |
| R-025 | accepted | Save (Ctrl+S) writes the text to its file in its encoding and line ends; an `Untitled` text goes through Save As. Save As (Ctrl+Shift+S) shows Windows' Save As dialog titled `Save As`, with the two filters, the name `*.txt` for an `Untitled` text and the file's name for a named one (none, as Notepad, for a file named on the command line by a path written with `/`), and the `&Encoding:` list as Notepad's (`ANSI`, `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `UTF-8 with BOM`; no `Auto-Detect`), set to the text's encoding; with the filter `Text Documents (*.txt)`, a name without an extension, or with one Windows does not know as a file type, gets `.txt` (`notes.bak` is saved as `notes.bak.txt`, `notes.log` as `notes.log`; to measure in stage 09: which names get `.txt` with the filter `All Files  (*.*)`). Saving in ANSI a text with characters ANSI cannot hold asks string 27 with OK and Cancel; Cancel saves nothing. Example: an `Untitled` text `ăîș` saved as `C:\Notes\ro` in UTF-8 writes `C:\Notes\ro.txt`, 6 bytes, no byte order mark; saved in ANSI, it asks string 27 first. |
| R-026 | accepted | New, Open, a dropped file, Exit, Ctrl+W, Alt+F4, the close button and Windows shutting down, when the text has changes, first ask: a dialog captioned `Notepad Dark for Windows 10`, the text `Do you want to save changes to <full path, or Untitled>?` and the buttons `&Save`, `Do&n't Save` and `Cancel` (also Esc). Save saves, through Save As for an `Untitled` text, then goes on; a save that fails or is cancelled stops the action. Example: closing a changed `C:\Notes\list.txt` asks `Do you want to save changes to C:\Notes\list.txt?`. |
| R-027 | accepted | Exit (File > Exit, Ctrl+W, Alt+F4, the close button) closes the window after the save prompt and saves the settings (R-050). Example: Ctrl+W on an unchanged `list.txt` closes the window at once. |
| R-028 | accepted | Opened with `Auto-Detect`, a file's encoding is: `UTF-8 with BOM` when it starts with `EF BB BF`; `UTF-16 LE` with `FF FE`; `UTF-16 BE` with `FE FF`; otherwise `UTF-16 LE` when Notepad reads the file so without a mark, a check made before the UTF-8 one: when Windows' `IsTextUnicode`, asked for every test, answers true, unless the only test it reports passed is `IS_TEXT_UNICODE_STATISTICS` and the file is under 100 bytes (measured: ASCII text in UTF-16 LE, `68 00 65 00 ...`, valid UTF-8 too, opens as `UTF-16 LE`; the same text in UTF-16 BE opens as `UTF-8`, each `00` showing as a space; `п` 49 times in UTF-16 LE, 98 bytes, opens as `UTF-8`, 50 times, 100 bytes, as `UTF-16 LE`; `docs/notepad-reference.md`, "Encodings without a byte order mark"); otherwise `UTF-8` when the bytes examined are valid UTF-8, otherwise `ANSI` (the Windows ANSI code page, 1252 on the reference machine). A file of up to 256 MiB is examined whole; a larger one by its first 64 MiB, a figure confirmed or changed by measurement in the plan. A byte sequence that is invalid in the chosen encoding shows as `�` (U+FFFD), as many as Notepad shows (`docs/notepad-reference.md`, "Encodings without a byte order mark": one for a sequence cut short, two for `C3 C3`), and is written back unchanged unless edited. The status bar shows the encoding's name, and Save keeps it. Example: the bytes `61 E9 62` open as `ANSI`, showing `aéb`; the bytes `61 C3 A9 62` open as `UTF-8`, showing `aéb`. |
| R-029 | accepted | A file's line end is the first one in it: CRLF shows `Windows (CRLF)`, LF `Unix (LF)`, CR `Macintosh (CR)`; a file without one is Windows (CRLF). Enter inserts that line end, pasted line ends become it, and the line ends already in the file are written back as they were. In a file that mixes them, every CR LF, LF and CR ends a line, and the first one decides (`a`, LF, CR, `b` is 3 lines, `Unix (LF)`). Example: the file `a`, LF, `b`, LF shows `Unix (LF)`; Enter after `b` and Save write `a`, LF, `b`, LF, LF. |
| R-030 | accepted | A file the user may not read shows string 26; a file another program holds so that it cannot be read shows, as Notepad does, Windows' text for it, `The process cannot access the file because it is being used by another process.`, without the path, captioned as string 9 and with the warning icon; a file another program holds open for writing, as a log being written, opens (R-059 says what shows of it). Save of a file that cannot be written (read-only, held by another program) opens Save As offering the file's name, as Notepad does; a save that fails once the name is chosen (a missing folder, a full disk) shows string 14 (to measure in stage 08: what Notepad shows there). Either way the text keeps its changes and its `*`. Example: Ctrl+S on the read-only `C:\Notes\ro.txt` opens Save As offering `ro.txt`, and the title keeps its `*`. |
| R-031 | accepted | Save writes the whole text to a new file in the original's folder, then puts it in the original's place (ADR 0042): a save that fails at any point leaves the original as it was, never half-written. It needs free space for the whole new file. The saved file keeps the original's attributes, permissions and creation time; a hard link to the original goes on showing the old content. Example: saving a 1 GiB text over a 1 GiB file on a disk with 500 MiB free shows the message of R-030, and the file keeps its earlier size and content. |
| R-072 | accepted | As Notepad's, the switches `/a` and `/w` before the path (in either case) open the file as `ANSI` and as `UTF-16 LE` whatever its bytes. Example: `NotepadDark10.exe /a C:\Notes\u8.txt`, a file holding the UTF-8 bytes `61 C3 A9`, shows `aÃ©` and the status bar part `ANSI`. |
| R-073 | accepted | After Cancel in string 27 nothing more shows, no new file is left behind and a file the save would have replaced keeps its bytes, as R-031 says (Notepad then shows a box `The operation completed successfully.`, which reads as an error, and is not copied: ADR 0045). Example: an `Untitled` text `ăîș` saved as `C:\Notes\ro.txt` in ANSI, then Cancel, shows the window again with `*Untitled` and creates no `ro.txt`. |
| R-074 | accepted | A NUL byte (`00`) in a file shows as a space, as in Notepad, and is written back as `00` unless edited (Notepad writes `20`; ADR 0045). Example: the bytes of `hello`, `00` and `world` show `hello world`; typing `x` at the end and Save write the same bytes and `78`. |

## Edit

| ID | Status | Requirement |
| --- | --- | --- |
| R-032 | accepted | Undo (Ctrl+Z, Alt+Backspace) has Notepad's one level: it reverts the last edit, and Undo again puts it back. An edit is: a run of typing at one place, spaces and Enter included, which a caret move elsewhere ends; a run of Backspace or of Delete; a deletion and the typing that follows it at the same place; a paste, a cut, a replace, a Replace All (to measure in stage 04: what one Undo reverts after a cut, a paste and a single replace; Replace All was measured). Save keeps the edit, and a run of typing goes on across it (`ab`, Ctrl+S, `cd`, Ctrl+Z removes `abcd`). Example: typing `abc` then Ctrl+Z empties the text; Ctrl+Z again shows `abc`. |
| R-033 | accepted | Cut, Copy, Paste, Delete and Select All act on the selection and the Windows clipboard as Notepad's do: Paste inserts the clipboard's text with its line ends made the text's (R-029); Delete with nothing selected deletes the character after the caret. Example: in `alpha beta`, selecting `beta` and Ctrl+X leaves `alpha ` and puts `beta` on the clipboard. |
| R-034 | accepted | Search with Bing (Ctrl+E) opens the default browser on a Bing search for the selected text, at the address Notepad uses, `https://go.microsoft.com/fwlink/?linkid=873217&q=<text>&form=NPCTXT`, the selected text in it (to measure in stage 07: how spaces and symbols are escaped); with nothing selected it is grey and Ctrl+E does nothing. Example: with `alpha` selected, Ctrl+E opens the default browser on `https://go.microsoft.com/fwlink/?linkid=873217&q=alpha&form=NPCTXT`. |
| R-035 | accepted | Find (Ctrl+F) opens the Find dialog of `docs/notepad-reference.md`, which stays above the main window and lets it be edited meanwhile: `Find what` (the selection's first 127 characters, line ends included, when text is selected, otherwise the last search), `Match case`, `Wrap around` and the direction `Up` or `Down`. Find Next selects the next match from the caret in that direction; with none, a message box shows string 6. The search text and options are saved (R-050). Example: in `alpha beta` / `gamma` / `delta alpha`, caret at the start, finding `alpha` down selects line 1, columns 1 to 5; Find Next selects it on line 3; again, without Wrap around, shows `Cannot find "alpha"`, with Wrap around selects line 1 again. |
| R-036 | accepted | Find Next (F3) and Find Previous (Shift+F3) repeat the last search down or up without the dialog; with no search yet they search the saved search text (R-050), as Notepad, and with none saved either they open Find (to measure in stage 13, by the owner: whether Notepad opens Find or does nothing). Text matches as Notepad matches it, by Windows' comparison of the user's locale (`docs/notepad-reference.md`, "Find, Replace and Go To"): without Match case, letter case does not count (`é` finds `É`, but `i` does not find `İ`); with Match case or without, `ß` finds `ss`, `é` finds `e` followed by U+0301 and back, and a soft hyphen in the text is skipped; accents and width count. Example: after finding `Alpha` without Match case, F3 selects the next `alpha`. |
| R-037 | accepted | Replace (Ctrl+H) opens the Replace dialog of `docs/notepad-reference.md`: Find Next as in R-035; Replace replaces the selection when it matches, then selects the next match, and otherwise only selects the next match; Replace All replaces every match from the start of the text to its end, whatever the caret, the selection and Wrap around, then puts the caret at the start of the text, as one edit that one Undo reverts, selecting the whole text. Example: Replace All of `alpha` with `omega`, the caret on line 2, turns `alpha beta` / `gamma` / `delta alpha` into `omega beta` / `gamma` / `delta omega` with the caret at `Ln 1, Col 1`; Ctrl+Z restores both and selects the whole text. |
| R-038 | accepted | Go To (Ctrl+G), with Word Wrap off, opens `Go To Line`: `Line number` holds the caret's line and takes digits only; Go To puts the caret at the start of that line, scrolling only as far as needed to show it. A number past the last line, 0 and an empty box show a message box captioned `Notepad Dark for Windows 10 - Goto Line` with string 31, no icon and `OK`, then the dialog again. Example: in a 3-line text, 2 puts the caret at `Ln 2, Col 1`; 5 shows `The line number is beyond the total number of lines`. |
| R-039 | accepted | Time/Date (F5) types the time and date at the caret, in place of the selection, in Notepad's format: the user's short time, a space and the short date. Example: on 18 December 2026 at 14:05 with the en-GB region, F5 types `14:05 18/12/2026`. |
| R-040 | accepted | The caret and the selection move as in Notepad: the keys of `docs/notepad-reference.md`; a click places the caret, a drag selects and scrolls past the edges, a double click selects a word with the spaces after it, Shift+click extends the selection; Insert does not switch to overwrite. A combining sequence, a surrogate pair and CR LF are one caret stop each; Delete deletes a whole combining sequence, Backspace its last code point, and both delete a whole surrogate pair or CR LF; Ctrl+Left, Ctrl+Right, Ctrl+Delete and Ctrl+Backspace go by words parted by spaces only, punctuation belonging to the word; with Word Wrap off, Home goes to column 1 whatever the indent (with it on, R-043). Example: in `alpha beta`, caret at the start, Ctrl+Shift+Right selects `alpha `. |
| R-041 | accepted | Tab inserts a tab character, shown up to the next multiple of 8 average character widths from the text's left edge, the average as Windows counts a dialog base unit: (the width of `a` to `z` and `A` to `Z` + 26) / 52, rounded down. Example: `a`, tab, `b` in Consolas shows `b` in the 9th character cell; in Arial 11 it shows `b` 64 px from the text's left edge. |
| R-042 | accepted | Every Windows keyboard layout types its characters, dead keys, AltGr and Alt+numpad codes included. An input method (Chinese, Japanese, Korean) types too, its composition shown in Windows' own floating window rather than in the line (ADR 0042). Example: with the Romanian (Standard) layout, the key right of L types `ș` (U+0219). |

## Format

| ID | Status | Requirement |
| --- | --- | --- |
| R-043 | accepted | Format > Word Wrap turns wrapping on or off: lines wrap at the text area's width, after spaces only, and inside a word longer than the width; a row holds one space past the width, and further spaces start the next row; the horizontal scroll bar hides; Go To turns grey; Home goes to the start of the row the caret is drawn on and End to its end, after its last character; End pressed again at the end of a row that is not its line's last goes on to the end of the next row, and on a line's last row it stays, as Notepad (`docs/notepad-reference.md`, "Word Wrap"); `Ln` and `Col` count lines and columns of the file, not rows; the setting is saved. Above the size of R-057 it shows string 15 instead. Example: with Word Wrap on, a line of `word ` written 40 times (200 characters) in a text area 80 characters wide takes 3 rows. |
| R-044 | accepted | Format > Font... opens the Font dialog of `docs/notepad-reference.md` (no Effects, Apply or Help): every installed TrueType and OpenType font family (raster and Type 1 fonts, which WPF cannot draw, are left out, ADR 0042), the family's styles, the sizes Notepad lists (8, 9, 10, 11, 12, 14, 16 to 28 in steps of 2, 36, 48, 72) and a typed whole number from 1 to 5000, each giving that size, as Notepad (to measure in stage 16: the largest size Notepad draws as typed, and what it draws when the zoom brings a size under 1 px, as 1 pt at 10 %), a typed size that is not a whole number showing a message box captioned `Font`: `Size must be a number.` (Notepad takes 0, a negative number and a larger one as well: in Consolas, 0 gives a 19 px line, -3 a 4 px line, 99999 a 16 px line; what Notepad Dark does with a size outside 1 to 5000 the owner decides in stage 16, after its measurement), the sample `AaBbYyZz` in the chosen font, the Script list, whose choice is saved and changes nothing on screen, and the link `Show more fonts` (no access key: its text holds no `&`), which opens Windows' Settings at Fonts. OK applies the font to the whole text and saves it; Cancel changes nothing. The default is Consolas, Regular, 11. Example: choosing Lucida Console, Bold, 14 shows the whole text so, and the next start keeps it. |

## View

| ID | Status | Requirement |
| --- | --- | --- |
| R-045 | accepted | Zoom In (Ctrl+Plus), Zoom Out (Ctrl+Minus), Restore Default Zoom (Ctrl+0) and Ctrl with the mouse wheel change the text's size in Notepad's steps and limits: 10 percentage points a step, a notch of the wheel a step, from 10 % to 500 %; the status bar shows the zoom; the zoom is not saved and does not change the font setting. Example: Ctrl+Plus at `100%` shows `110%`, and at `500%` changes nothing; Ctrl+0 at any zoom shows `100%`, and a new window starts at `100%`. |
| R-046 | accepted | View > Status Bar shows or hides the status bar, shown for a user with no settings, and saves the choice. Its parts are Notepad's, right-aligned with Notepad's widths (`docs/notepad-reference.md`, "Status bar"): an empty part taking the rest, where strings 55 and 54 show after a Find Next or Find Previous that wrapped around; `Ln <line>, Col <column>`, 140 px; the zoom, 50 px; the line end, 120 px; the encoding, up to the right edge; in a window too narrow for them, the parts on the left are cut off. Example: the caret after `gam` on line 2 of a UTF-8 CRLF file shows `Ln 2, Col 4`, `100%`, `Windows (CRLF)`, `UTF-8`. |

## Help

| ID | Status | Requirement |
| --- | --- | --- |
| R-047 | accepted | Help > About Notepad Dark for Windows 10 opens a window of that title laid out as Windows' About of `docs/notepad-reference.md`, in its template's positions (DLU): a banner as large as Windows' (72 px high at 100 %, across the whole window, the template's controls below it) with `Notepad Dark for Windows 10` in Segoe UI Light where Windows draws its logo (x 81 to 393, y 12 to 69 px of the client area), on the window's background colour; the line at 10,7; the program's icon at 7,17; `Notepad Dark for Windows 10` at 35,17; `Version <X.Y.Z>` at 35,27; `Copyright (C) <year> Tudor Carean` at 35,37; at 35,57,240,40 `This program comes with ABSOLUTELY NO WARRANTY. This is free software, and you are welcome to redistribute it under the terms of the GNU General Public License, version 3 or (at your option) any later version.`; at 35,117 `See the GNU General Public License.`, the licence's name a link that opens `LICENSE.txt` (R-070); `OK` at 250,176. It shows no Microsoft name, logo or trademark text. The version and the copyright come from the build (`Directory.Build.props`). Example: built as 0.1.0, it shows `Version 0.1.0` and `Copyright (C) 2026 Tudor Carean`. |

## Printing

| ID | Status | Requirement |
| --- | --- | --- |
| R-048 | accepted | File > Page Setup... opens the Page Setup dialog of `docs/notepad-reference.md`: the default printer's paper sizes and sources, the orientation, the margins in the unit of the Windows region (millimetres for en-GB), the header and footer with Notepad's codes (to measure), the preview drawing, `Input Values`, which opens in the browser Microsoft's page on the header and footer codes (its address: to measure), and no `&Printer...` button: Notepad hides it and puts `OK` and `Cancel` where the template has `Cancel` and `&Printer...`. OK saves the margins, header and footer (R-050); the defaults are Notepad's: margins 20, 20, 25 and 25 mm (left, right, top, bottom), header and footer empty. With no printer installed, it shows string 25. Example: setting Left to 30 and OK, then reopening Page Setup, shows 30 in Left. |
| R-049 | accepted | File > Print... (Ctrl+P) opens Windows' Print dialog; Print prints the text in its font (the zoom does not count) within the margins, wrapped at the page's width whatever Word Wrap says, with the header and footer, while the Printing window (`Now Printing`, the file name, `Cancel`) shows. Errors show strings 11, 12, 25 or 28 in the cases Notepad shows them (to measure). Example: with the header `&f` and the footer `Page &p`, printing `list.txt` on 2 pages prints `list.txt` at the top of each and `Page 1`, `Page 2` at the bottom. |

## Settings

| ID | Status | Requirement |
| --- | --- | --- |
| R-050 | accepted | Settings are kept per Windows user in `%APPDATA%\NotepadDark10\settings.json`: the font, Word Wrap, Status Bar, the window's place, the Find and Replace texts and options, the page setup and the theme. A window reads them when it starts and writes them whole when it closes, so the last window closed wins, except for the theme (R-019). A missing file, or one that is not valid JSON, means every default; a value of the wrong type or out of range falls back alone to its default; neither shows a message. Example: a `settings.json` holding only `{` starts with Consolas 11, Word Wrap off, the status bar shown and the theme Graphite; one whose theme is `Purple` starts in Graphite and keeps its other values. |
| R-051 | accepted | A window opens at the place and size of the last window closed; with no settings, where Windows places a new window; a saved place on no current screen opens where Windows places it, with the saved size. Example: closed at 100,100, 800 x 600 on the left screen, the next window opens there; with that screen unplugged, it opens at Windows' place, 800 x 600. |

## Large files

| ID | Status | Requirement |
| --- | --- | --- |
| R-052 | accepted | Files of up to 4 GiB (4,294,967,296 bytes in the file) open, in every encoding of R-028; a larger one shows string 8 and opens nothing. An edit or a paste that would make the text larger than 4 GiB in its encoding shows string 7 and changes nothing. Example: a 5 GiB `C:\big.log` shows `The C:\big.log file is too large for Notepad Dark for Windows 10.` and `Use another editor to edit the file.`. |
| R-053 | accepted | `big-1g.txt` shows its first page, ready for typing, within 1.0 s of being chosen; Ctrl+End reaches its last line within 1.0 s; the line count is complete within 10 s; private memory stays under 400 MB. Until the count reaches the caret's line, the status bar shows `Ln ?, Col <column>`. Example: opened at 0.0 s, the file shows line 1 by 1.0 s; Ctrl+End at 1.0 s shows `Ln ?, Col 65`, and by 10 s `Ln 13421773, Col 65`. |
| R-054 | accepted | In `big-1g.txt`, typing a character, Backspace, Enter, Page Down, a click and one Undo each show their result within 50 ms, at the start, in the middle and at the end. Copy or Cut of more than 536,870,912 characters (512 Mi UTF-16 code units), a figure confirmed or changed by measurement in the plan, shows string 7 and changes neither the clipboard nor the text. Example: at line 6,710,886 a typed `x` shows within 50 ms; Select All then Ctrl+C shows string 7. |
| R-055 | accepted | In `big-1g.txt`, Find Next of `zzz` ends within 5 s, and Replace All of `needle` (1,000,000 matches) within 20 s; meanwhile the window keeps repainting and Windows never marks it `Not Responding`. Example: Find `zzz` shows `Cannot find "zzz"` within 5 s. |
| R-056 | accepted | Saving `big-1g.txt` after one edit ends within 15 s, the window repainting meanwhile. Example: one `x` typed at line 1, Ctrl+S, and the title loses its `*` within 15 s. |
| R-057 | accepted | Word Wrap works for a text of up to 67,108,864 characters (64 Mi UTF-16 code units), a figure confirmed or changed by measurement in the plan. Above it, turning Word Wrap on shows string 15; a file opened while the setting is on opens unwrapped, the menu unchecked and the setting left on; an edit that takes a wrapped text above it turns Word Wrap off and shows string 15. Example: a 100 MiB file opened with Word Wrap saved on shows unwrapped; Format > Word Wrap shows `Cannot carry out the Word Wrap command because there is too much text in the file.`. |
| R-058 | accepted | `one-line-100m.txt` opens within 2.0 s; End reaches its end within 0.2 s and shows `Col 104857601`; the horizontal scroll bar reaches its end too. Example: Ctrl+End on it shows `Ln 1, Col 104857601`. |
| R-059 | accepted | A file of up to 256 MiB (268,435,456 bytes) is read whole and released, as Notepad does: other programs may write, rename or delete it while it shows. A larger file stays open while it shows, until the window opens another, starts a new text or closes: other programs may read it and write to it, as a log is appended to, but not delete or rename it; the window shows the file as it was when opened, and what is added later shows when it is opened again (ADR 0042). The 256 MiB is confirmed or changed by measurement in the plan. Example: with a 2 GiB `big.log` open, deleting it in Explorer shows Windows' `File In Use`, while the program appending to it goes on; after File > New the delete succeeds. |

## Display and access

| ID | Status | Requirement |
| --- | --- | --- |
| R-060 | accepted | At 100, 125, 150, 175 and 200 % display scaling, text and controls are drawn for that scaling, not stretched; moved to a screen with another scaling, the window redraws for it. Example: the Go To Line dialog at 150 % is 1.5 times its size at 100 %, within 2 px. |
| R-061 | accepted | Every command is reachable from the keyboard, with access keys underlined as Windows shows them (while Alt is held, by default); Narrator reads the menus, the dialogs' controls and the line at the caret. Example: with Narrator on, in the text `alpha beta` / `gamma` / `delta alpha`, moving the caret to line 2 reads `gamma`. |

## Installer

| ID | Status | Requirement |
| --- | --- | --- |
| R-062 | accepted | The release (`scripts/release.ps1 -Version X.Y.Z`) builds, besides what it builds now, one installer file `artifacts/X.Y.Z/NotepadDark10-X.Y.Z-setup.<ext>`, which holds the program, the licence and everything else it needs (R-002); the extension depends on the installer technology, chosen in the plan. The installer is not signed: Windows' UAC prompt shows `Unknown publisher`, and SmartScreen may warn when it is first run (ADR 0042). Example: `-Version 1.0.0` writes `artifacts/1.0.0/NotepadDark10-1.0.0-setup.exe` (or `.msi`). |
| R-063 | accepted | The installer asks for administrator rights once (UAC), installs for every user of the machine into `%ProgramFiles%\Notepad Dark for Windows 10\`, and adds the Start menu shortcut `Notepad Dark for Windows 10`, the entry in Settings > Apps (name, version, publisher `Tudor Carean`, icon), the context menu item (R-068) and Open with (R-069). It asks no one to accept a licence. Example: after installing 1.0.0, Settings > Apps lists `Notepad Dark for Windows 10`, `1.0.0`, `Tudor Carean`. |
| R-064 | accepted | Installing version V installs it when no version is installed; reinstalls it over itself when V is installed (files and registry entries restored); replaces an older installed version, keeping the user settings; and when a newer version N is installed, shows `A newer version of Notepad Dark for Windows 10 (N) is already installed.` and changes nothing. Example: with 1.1.0 installed, setup 1.0.0 shows `... (1.1.0) is already installed.`, and setup 1.2.0 leaves one entry, `1.2.0`, in Settings > Apps. |
| R-065 | accepted | When Notepad Dark windows are open during an install, a reinstall, an upgrade or an uninstall, the installer asks for them to be closed and waits; a window with changes shows its save prompt and is never closed without it. Example: upgrading with an `Untitled` window holding text asks to close it, and closing it shows `Do you want to save changes to Untitled?`. |
| R-066 | accepted | Uninstalling, from Settings > Apps or Programs and Features, removes the program's folder, the Start menu shortcut, the context menu item, the Open with entries and the Apps entry, leaves the users' `%APPDATA%\NotepadDark10\` folders, and leaves Notepad's own entries as they were. Example: after uninstalling, `C:\Program Files\Notepad Dark for Windows 10\` does not exist, right-clicking a `.txt` file shows no Notepad Dark item, and double-clicking it still opens it in Notepad. |
| R-067 | accepted | Install and uninstall also run without any window, from a command line with the installer technology's quiet switch, and return exit code 0 on success. In that mode a newer version installed, a Windows that R-002 refuses, no administrator rights, or a Notepad Dark window open each make the installer change nothing and return a non-zero exit code, one code per case, as its technology defines them; it closes no window. R-002 and R-063 to R-069 are tested this way, outside the gate, in a VirtualBox virtual machine with Windows 10 22H2 x64 and no .NET runtime. Example: a quiet install of 1.0.0 in that machine returns 0, and `C:\Program Files\Notepad Dark for Windows 10\NotepadDark10.exe` exists; a quiet install of 1.0.0 over 1.1.0 returns non-zero and leaves 1.1.0. |
| R-068 | accepted | Right-clicking a file of a type Notepad appears for (`docs/notepad-reference.md`, "Where Notepad appears in Explorer": every extension whose `PerceivedType` is `text`, and `.txt`, `.log`, `.ini`, `.inf`, `.bat`, `.cmd`, `.reg`, `.ps1`, `.psm1`, `.psd1`, `.vbs`, `.vbe`, `.js`, `.jse`, `.wsf`, `.xaml`, `.sct`, `.wsc`) shows one item `Edit with Notepad Dark`, which opens the file in Notepad Dark, whatever program opens the type on a double click. Installing does not change that program. Example: right-clicking `C:\Notes\list.txt` shows `Edit with Notepad Dark` once and it opens `list.txt - Notepad Dark for Windows 10`; double-clicking the file still opens Notepad; with another editor made the default for `.txt`, the item still shows once. |
| R-069 | accepted | For the same types, `Notepad Dark for Windows 10` is listed under Open with and in `Choose another app`, so that the user can make it the default; the installer does not make it the default. Example: right-clicking `C:\Logs\app.log` > Open with lists `Notepad Dark for Windows 10`. |

## Licence and privacy

| ID | Status | Requirement |
| --- | --- | --- |
| R-070 | accepted | The program is licensed under the GPL, version 3 or later, as FlatCheck is (ADR 0043): the installer puts the licence's full text in the program's folder as `LICENSE.txt`; the About window (R-047) shows the copyright, that the program comes with no warranty, and that it may be redistributed under the GPL, with a link that opens `LICENSE.txt`. Example: the About window shows `This program comes with ABSOLUTELY NO WARRANTY.` and its link opens `C:\Program Files\Notepad Dark for Windows 10\LICENSE.txt`. |
| R-071 | accepted | The program sends nothing over the network: no telemetry, no update check. The only addresses it opens are Search with Bing's and that of Page Setup's `Input Values`, in the browser, when the user asks. Example: a session of opening, editing, finding, printing and saving `list.txt` makes 0 network connections from `NotepadDark10.exe`. |

## Theme colours

The dark themes of R-014. Each has six colours of its own; every other colour derives from them.

| Theme | Group | Text area | Text | Menus, status bar, dialogs | Their text | Selection | Selected text |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Carbon | neutral | `#121212` | `#E0E0E0` | `#1B1B1B` | `#E8E8E8` | `#3A5F94` | `#FFFFFF` |
| Graphite | neutral | `#1E1E1E` | `#D4D4D4` | `#2B2B2B` | `#E3E3E3` | `#2F5F93` | `#FFFFFF` |
| Ash | neutral | `#2D2D2D` | `#DCDCDC` | `#3A3A3A` | `#E8E8E8` | `#43699C` | `#FFFFFF` |
| Midnight | blue | `#0E1621` | `#D6DEE8` | `#16202C` | `#DCE4EE` | `#2F5A8F` | `#FFFFFF` |
| Slate | blue | `#1B2430` | `#D3DCE6` | `#242F3D` | `#DDE5EE` | `#3A6596` | `#FFFFFF` |
| Steel | blue | `#2A313A` | `#DADFE5` | `#353D48` | `#E3E7EC` | `#4A6E9A` | `#FFFFFF` |
| Forest | green | `#101A14` | `#D3E0D6` | `#17241C` | `#DAE6DD` | `#2E6A48` | `#FFFFFF` |
| Sage | green | `#232B26` | `#D6DED8` | `#2E3731` | `#DFE6E1` | `#41704F` | `#FFFFFF` |

`blend(a, b, t)` mixes two colours channel by channel: `a + (b - a) * t`, rounded half away from
zero. With M the menus' colour, MT their text, T the text area, TT its text and S the selection:

| Colour | Value |
| --- | --- |
| Menu item under the mouse; button under the mouse or pressed | `blend(M, MT, 0.12)` |
| Button | `blend(M, MT, 0.10)` |
| Borders: separators, edit boxes, lists, buttons, group boxes, the status bar's dividers and size grip | `blend(M, MT, 0.45)` |
| Grey (disabled) text, and disabled marks and arrows | `blend(M, MT, 0.50)` |
| Check marks, radio marks, submenu and scroll bar arrows | MT |
| Scroll bar track | M |
| Scroll thumb; under the mouse or dragged | `blend(T, TT, 0.50)`; `blend(T, TT, 0.65)` |
| Caret | TT |
| Selection while the text area has no focus, with TT on it | `blend(T, S, 0.55)` |
| Accent: links, the focus rectangle, the default button's border | `blend(S, MT, 0.50)` |
| Edit boxes and lists in dialogs | T, with TT |

Derived, for reference, measured on 2026-12-18. The ratios are those of R-016, in its order:
text area, menus, selection (focused), menu under the mouse, grey text, scroll thumb, borders,
links, selection (unfocused).

| Theme | Under the mouse | Button | Borders | Grey text | Thumb | Thumb, active | Accent | Unfocused selection | Ratios |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Carbon | `#343434` | `#303030` | `#777777` | `#828282` | `#797979` | `#989898` | `#91A4BE` | `#283C5A` | 14.19, 14.06, 6.47, 10.16, 4.48, 3.96, 3.85, 6.77, 8.44 |
| Graphite | `#414141` | `#3D3D3D` | `#7E7E7E` | `#878787` | `#797979` | `#949494` | `#89A1BB` | `#27425E` | 11.25, 11.03, 6.61, 7.95, 3.94, 3.25, 3.49, 5.31, 6.99 |
| Ash | `#4F4F4F` | `#4B4B4B` | `#888888` | `#919191` | `#858585` | `#9F9F9F` | `#96A9C2` | `#394E6A` | 10.04, 9.28, 5.62, 6.69, 3.61, 3.08, 3.21, 4.74, 6.20 |
| Midnight | `#2E3843` | `#2A343F` | `#6F7883` | `#79828D` | `#727A85` | `#9098A2` | `#869FBF` | `#203B5E` | 13.39, 12.82, 7.05, 9.29, 4.22, 3.79, 3.67, 6.05, 8.37 |
| Slate | `#3A4552` | `#37414F` | `#77818D` | `#818A96` | `#77808B` | `#939CA6` | `#8CA5C2` | `#2C4868` | 11.29, 10.66, 6.03, 7.67, 3.88, 3.39, 3.43, 5.34, 6.78 |
| Steel | `#4A515C` | `#464E58` | `#838A92` | `#8C929A` | `#828890` | `#9CA2A9` | `#97ABC3` | `#3C536F` | 9.80, 8.84, 5.27, 6.45, 3.50, 3.07, 3.15, 4.67, 5.89 |
| Forest | `#2E3B33` | `#2B372F` | `#6F7B73` | `#79857D` | `#727D75` | `#8F9B92` | `#84A893` | `#214631` | 13.05, 12.52, 6.42, 9.13, 4.19, 3.76, 3.64, 6.13, 7.76 |
| Sage | `#434C46` | `#404943` | `#7E8680` | `#878F89` | `#7D857F` | `#979F9A` | `#90AB98` | `#34513D` | 10.59, 9.69, 5.75, 7.01, 3.70, 3.24, 3.29, 4.96, 6.40 |

## Dropped

| ID | Status | Requirement |
| --- | --- | --- |
| R-001 | dropped | NotepadDark10 did nothing yet: the console program `notepaddark10`, run with or without arguments, wrote nothing to standard output or standard error and exited with code `0`. Example: run with the arguments `one --two 3`, it printed `0` characters and exited `0`. Dropped on 2026-12-19, in stage 02 of the plan: the program became a WPF application on .NET 10 (ADR 0041), whose window took the place of the console entry point. |
| R-007 | dropped | Behaviour this file does not specify is Notepad's: measured, recorded in `docs/notepad-reference.md`, then built. Dropped on 2026-12-18 at the review: it is a rule of the work, not a behaviour a test can carry; this file's introduction and ADR 0042 hold it. |
