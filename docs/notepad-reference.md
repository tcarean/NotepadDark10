# Windows 10 Notepad, as measured

What "as Windows 10 Notepad" means in `docs/requirements.md`: the facts below were read from the
Notepad of the owner's machine, not recalled. A requirement that says "as Notepad" points here;
a fact Notepad Dark needs and this file does not hold yet is measured and added here before it is
built (ADR 0042).

## The reference

| What | Value |
| --- | --- |
| Program | `C:\Windows\System32\notepad.exe`, file and product version 10.0.19041.4522 |
| Strings | `C:\Windows\System32\en-GB\notepad.exe.mui` (UI language en-GB; a `ro-RO` MUI is installed too) |
| Windows | Windows 10 Home 22H2, build 19045.7943, ANSI code page 1252 |
| Region | en-GB: short date `dd/MM/yyyy`, short time `HH:mm`, wheel 3 lines and 3 characters a notch |
| Look | the Aero visual style with Windows' default system colours, ClearType on; Windows' app mode Dark, which Windows' own file dialogs follow; an input method installed (the text area's context menu shows `Open IME`) |
| Machine | Intel Core i7-4790K at 4.00 GHz, 31.9 GB RAM, Samsung SSD 870 EVO 2 TB on SATA |
| Displays | three 1920 x 1080 monitors at 96 DPI (100 % scaling) |
| Measured | 2026-12-18 |

How each part was measured:

- Menus, dialog templates, string tables and accelerator tables: read from the resources of
  `notepad.exe`, its MUI, `comdlg32.dll.mui` (Find, Replace, Font), `shell32.dll.mui` (About) and
  `user32.dll.mui` (the text area's context menu), with a resource dumper in the session's
  scratch folder.
- Which menu items Notepad greys and checks: Notepad started on a scratch file, put in a state,
  sent `WM_INITMENU` and `WM_INITMENUPOPUP` as when a menu opens, its menu states read back, and
  the process killed at the end so that it wrote none of its settings.
- The default font: read from Notepad's own Font dialog on a user whose Notepad key stores no
  font.
- Where Notepad appears in Explorer's context menu: a read-only scan of `HKEY_CLASSES_ROOT`.
- The status bar shown by default: not measurable here without resetting the owner's Notepad
  settings; taken from the Windows 10 1809 release notes (build 17713, July 2018), which turned
  it on by default.
- Everything else (stage 01, 2026-12-18), with a measuring program kept in the session's scratch
  folder:
  - **Which Notepad.** The owner runs Windhawk with a mod, `notepad-dark-mode`, that it loads
    into every process named `notepad.exe` and that redraws Notepad dark. Windows, dialogs and
    colours were therefore measured on a byte-identical copy of `notepad.exe` (same SHA-256),
    run from the scratch folder under another name with its `en-GB` MUI beside it, where the mod
    does not load. The copy behaved as `notepad.exe` in every case checked on both (encodings,
    caret stops, word moves, undo, the Save As name), except one: Search with Bing started no
    browser in the copy, so its address was read from `System32\notepad.exe`.
  - **Input.** The workstation was locked for the whole run, so nothing was typed or clicked
    with `SendInput`: keys were posted to Notepad's windows as `WM_KEYDOWN` and `WM_CHAR`, with
    the state of Ctrl, Shift and Alt set on Notepad's thread (`AttachThreadInput` and
    `SetKeyboardState`); clicks as mouse messages; menu commands as `WM_COMMAND` with the item's
    ID; menus opened with `WM_SYSCOMMAND` `SC_KEYMENU`, so their first item is highlighted;
    buttons with `BM_CLICK`.
  - **Reading.** UI Automation; `WM_GETTEXT`; `EM_GETSEL`, `EM_POSFROMCHAR`, `EM_LINEINDEX`,
    `EM_GETLINECOUNT`, `EM_GETMARGINS`; `GetScrollInfo`; `GetGUIThreadInfo` (the caret);
    `GetMenuItemRect` and `GetMenuState` (for an item that opens a submenu only its low byte
    counts: the high byte is the submenu's item count, so File's 10 items read as the separator
    flag `0x800` until the menu bar was read again); `CB_GETLBTEXT`. No other process's memory
    was read and no message that needs a buffer Windows does not marshal was sent.
  - **Screenshots.** `PrintWindow` with `PW_RENDERFULLCONTENT` on Notepad's own windows, saved
    as PNG (the list: "Reference screenshots" below). The status bar's texts were read from
    them with Windows' OCR (`Windows.Media.Ocr`, en-GB), and the zoom values below 100 % by eye
    from enlarged crops.
  - **Fonts.** The text of a screenshot compared pixel by pixel with the same text drawn by GDI
    in each candidate face (ClearType), the face with the smallest mean difference taken.
  - **Colours.** Sampled from the screenshots. The states posted messages cannot produce (under
    the mouse, pressed, dragged) were drawn with `DrawThemeBackground` from the same Aero visual
    style in the measuring program and sampled there; where a state could be seen in both, they
    agreed.
  - **Settings.** Notepad was killed after each run, never closed, so it wrote nothing; its
    registry key read back unchanged at the end.
- What one Undo reverts, where words stop and what a double click selects by position (stage 04,
  2026-12-20): on the same renamed copy of `notepad.exe`, Word Wrap switched off in it, a new
  process for each case, by a scratch program that sent the text area `WM_CHAR`, `WM_KEYDOWN`,
  `EM_SETSEL` and mouse messages, and the main window Edit's commands as `WM_COMMAND`, and read
  the text and the selection back (`WM_GETTEXT`, `EM_GETSEL`) after each step.
- Saving a file that can be written but not replaced (stage 04, 2026-12-20): on the same renamed
  copy, minimised, a letter put in with `EM_REPLACESEL` and Save sent as `WM_COMMAND`, then the
  file and the process's windows read; an ordinary file beside it was saved.
- Moving and scrolling the view, and the control characters (stage 05, 2026-12-20): on the same
  renamed copy, Word Wrap switched off in it, the status bar hidden as the owner's settings have
  it, by a scratch program that stayed attached to Notepad's thread (`AttachThreadInput`), so that
  the Ctrl and Shift it set held while each `WM_KEYDOWN` was handled, and read `GetScrollInfo`,
  `EM_GETFIRSTVISIBLELINE`, `EM_GETSEL` and `GetGUIThreadInfo` after each. A drag held outside the
  window was also made with the real mouse (`SendInput`). Notepad was killed after each run and
  its registry key read back unchanged.
- How Windows sizes and places its message boxes and the save prompt, and what Notepad shows when a
  file fails (stage 08, 2026-12-22): by a scratch program on a desktop of its own (`CreateDesktop`),
  so that nothing showed on the owner's. It called `MessageBoxW` and `TaskDialogIndirect` with some
  60 texts and read each window; the boxes it got for the texts of the fixtures were the fixtures'
  to the pixel. The wrapping rules were compared with `DrawTextEx` on thousands of random texts. The
  failures and the prompt's place are the renamed copy's, driven as in stage 04, its Save As and
  Open dialogs by their name box and buttons, and killed after each case.
- The command line, dropped files, the Open and Save As dialogs and saving in ANSI (stage 09,
  2026-12-23): what `notepad.exe` calls, and in which order, from its disassembly (`dumpbin`), then
  each case on the renamed copy, on a desktop of its own as in stage 08. A drop was sent as Explorer's
  reaches Notepad, a `WM_DROPFILES` with the list of paths, not made with the mouse. The copy was
  killed after each case and its registry key read back unchanged.

## Menus

`&` marks the access key; the text after a tab is the shortcut shown. A line of dashes is a
separator. An item marked *grey at start* is created disabled and enabled by Notepad as its
condition holds (see "Enabled and checked").

| Menu | Items, in order |
| --- | --- |
| `&File` | `&New` Ctrl+N · `New &Window` Ctrl+Shift+N · `&Open...` Ctrl+O · `&Save` Ctrl+S · `Save &As...` Ctrl+Shift+S · ----- · `Page Set&up...` · `&Print...` Ctrl+P · ----- · `E&xit` |
| `&Edit` | `&Undo` Ctrl+Z · ----- · `Cu&t` Ctrl+X · `&Copy` Ctrl+C · `&Paste` Ctrl+V · `De&lete` Del · ----- · `&Search with Bing...` Ctrl+E · `&Find...` Ctrl+F · `Find &Next` F3 · `Find Pre&vious` Shift+F3 · `&Replace...` Ctrl+H · `&Go To...` Ctrl+G · ----- · `Select &All` Ctrl+A · `Time/&Date` F5 |
| `F&ormat` | `&Word Wrap` · `&Font...` |
| `&View` | `&Zoom` ▸ (`Zoom &In` Ctrl+Plus · `Zoom &Out` Ctrl+Minus · `&Restore Default Zoom` Ctrl+0) · `&Status Bar` |
| `&Help` | `View &Help` · `Send &Feedback` · ----- · `&About Notepad` |

The command IDs, in the order above: File 1, 8, 2, 3, 4, 5, 6, 7; Edit 16, 768 to 771, 28, 21,
22, 29, 23, 24, 25, 26; Format 32, 33; View 34, 35, 36, 27; Help 64, 66, 65.

## Accelerators

From the `GLOBALACC` and `MAINACC` tables; "Numpad" is the numeric keypad's key.

| Keys | Command |
| --- | --- |
| Ctrl+N | New |
| Ctrl+Shift+N | New Window |
| Ctrl+O | Open |
| Ctrl+S | Save |
| Ctrl+Shift+S | Save As |
| Ctrl+P | Print |
| Ctrl+W | Exit (closes the window) |
| F1 | View Help |
| F3, Shift+F3 | Find Next, Find Previous |
| Ctrl+F, Ctrl+H, Ctrl+G, Ctrl+E | Find, Replace, Go To, Search with Bing |
| Ctrl+= (the `+` key of the main keyboard), Ctrl+Numpad + | Zoom In |
| Ctrl+- , Ctrl+Numpad - | Zoom Out |
| Ctrl+0, Ctrl+Numpad 0 | Restore Default Zoom |
| Ctrl+Z, Alt+Backspace | Undo |
| Ctrl+X | Cut |
| Ctrl+C, Ctrl+Insert | Copy |
| Ctrl+V | Paste |
| Ctrl+A | Select All |
| F5 | Time/Date |

The text area adds the keys of a Windows edit control: Shift+Delete cuts, Shift+Insert pastes,
Ctrl+Backspace deletes the word before the caret, and the arrows, Home, End, Page Up and Page
Down move the caret (with Ctrl by words and to the ends of the text, with Shift extending the
selection). What each does to the view, and the odder combinations, are in "Moving and scrolling
the view".

## Enabled and checked

Measured on a file `alpha beta` / `gamma` / `delta alpha` with CRLF line ends, the clipboard
holding text, Word Wrap first on (the owner's setting), then off.

| Item | Enabled when | Measured |
| --- | --- | --- |
| Undo | there is an edit to undo | grey after opening a file and after the whole text was replaced |
| Cut, Copy, Delete, Search with Bing | text is selected | grey with the caret alone, enabled with `alpha` selected |
| Paste | the clipboard holds text | enabled throughout (the clipboard held text) |
| Find, Find Next, Find Previous | the text is not empty | grey once the text was emptied, enabled with text |
| Replace | always | enabled with an empty text too |
| Go To | Word Wrap is off | grey with Word Wrap on, enabled with it off |
| Word Wrap | always; checked when on | checked with the setting on |
| Status Bar | always, Word Wrap on or off; checked when shown | enabled in both states |
| every other item | always | |

### The text area's context menu

Its items, in order (user32 menu 1, the fixtures `notepad-context-menu-*.json`): `&Undo` ·
----- · `Cu&t` · `&Copy` · `&Paste` · `&Delete` · ----- · `Select &All` · ----- ·
`&Right to left Reading order` · `&Show Unicode control characters` ·
`&Insert Unicode control character` ▸ (17 marks: LRM, RLM, ZWJ, ZWNJ, LRE, RLE, LRO, RLO, PDF,
NADS, NODS, ASS, ISS, AAFS, IAFS, RS, US) · ----- · `&Open IME` · `&Reconversion` (these two
Windows adds when an input method is installed; R-075).

Its states (right-click in the text area, 2026-12-18; the clipboard held no text, so Paste was
grey throughout):

| Item | Nothing selected | `alpha` selected | Everything selected | After typing |
| --- | --- | --- | --- | --- |
| `&Undo` | grey | grey | grey | enabled |
| `Cu&t`, `&Copy`, `&Delete` | grey | enabled | enabled | grey |
| `Select &All` | enabled | enabled | **grey** | enabled |

Unlike the Edit menu, the context menu greys Select All when the whole text is selected. It has
no `Search with Bing...`. Its other items are Windows': the reading order and Unicode control
character items, and `Open IME` and a grey `Reconversion` (an input method is installed).

## Strings

The texts Notepad shows, from its string table; `%%` and `%1` are the file name or path, `\n` a
line break. In Notepad Dark, every "Notepad" that names the program becomes "Notepad Dark for
Windows 10" (R-003).

| ID | Text |
| --- | --- |
| 1 | `Cannot open the %% file.\n\nMake sure that there is a disk in the drive you specified.` |
| 2 | `Cannot find the %% file.\n\nDo you want to create a new file?` |
| 4 | `Untitled` |
| 5 | `%1%2 - Notepad` (the title: `%1` is `*` when there are unsaved changes, `%2` the file name) |
| 6 | `Cannot find "%%"` |
| 7 | `Not enough memory available to complete this operation. Quit one or more applications to increase available memory, then try again.` |
| 8 | `The %% file is too large for Notepad.\n\nUse another editor to edit the file.` |
| 9 | `Notepad` (the caption of its message boxes) |
| 11 | `Failed to initialise print dialogues. Make sure that your printer is connected properly and use Control Panel to verify that the printer is configured properly.` |
| 12 | `Cannot print the %% file. Be sure that your printer is connected properly and use Control Panel to verify that the printer is configured properly.` |
| 13 | `Not a valid file name.` |
| 14 | `Cannot create the %% file.\n\nMake sure that the path and file name are correct.` |
| 15 | `Cannot carry out the Word Wrap command because there is too much text in the file.` |
| 18, 19 | `&f`, `Page &p` (header and footer texts in the string table; the Page Setup dialog shows both empty for a user with no settings, see "Page Setup") |
| 20, 21 | `Text Documents (*.txt)`, `All Files ` (the file type filters; the second shows as `All Files  (*.*)`, two spaces: the dialog adds the pattern) |
| 22, 23 | `Open`, `Save As` (the file dialogs' titles) |
| 25 | `Cannot access your printer.\nMake sure that your printer is connected properly and use Control Panel to verify that the printer is configured properly.` |
| 26 | `%%\nYou do not have permission to open this file. See the owner of the file or an administrator to obtain permission.` |
| 27 | `%%\n This file contains characters in Unicode format which will be lost if you save this file as an ANSI encoded text file. To keep the Unicode information, click Cancel below and then select one of the Unicode options from the Encoding drop down list. Do you want to continue?` |
| 28 | `Page too small to print one line.\nTry printing using smaller font.` |
| 30 | `Notepad - Goto Line` (the caption of the message below) |
| 31 | `The line number is beyond the total number of lines` |
| 32-35, 57, 58 | `ANSI`, `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `Auto-Detect`, `UTF-8 with BOM` (encoding names) |
| 36 | `Page %d` |
| 37 | ` Ln %d, Col %d` (status bar) |
| 46 | `&Encoding:` (the label added to the Open and Save As dialogs) |
| 51-53 | ` Windows (CRLF)`, ` Unix (LF)`, ` Macintosh (CR)` (status bar) |
| 54, 55 | ` Found next from the bottom`, ` Found next from the top` (in the status bar's first part, see "Status bar") |
| 56 | ` %d%%` (the zoom in the status bar, as ` 100%`) |
| 60 | ` %s` (the encoding in the status bar, as ` UTF-8`) |
| 469, 470 | `Text Document`, `New Text Document` |
| 3001-3003 | `Do you want to save changes to %1?`, `&Save`, `Do&n't Save` (the save prompt; the third button is Cancel) |

Texts Notepad shows that are not in its string table: Windows' own text for an error code,
in a message box captioned `Notepad` with the warning icon and `OK`.

| When | Text |
| --- | --- |
| Opening a file another process holds without sharing (where string 1 might be expected) | `The process cannot access the file because it is being used by another process.` (no path) |
| Opening a file that is gone by the time Notepad opens it | `The system cannot find the file specified.` |
| Save As into a folder that is gone by the time Notepad writes (where string 14 might be expected) | `The system cannot find the path specified.` |
| Save As over a file whose bytes another process has locked, so that the write fails | `The operation completed successfully.` |
| A name with a character Windows forbids, on the command line (`a\|b.txt`, `a<b.txt`; where string 13 might be expected) | `The filename, directory name, or volume label syntax is incorrect.` |
| After Cancel in string 27 | `The operation completed successfully.` |

Strings 1, 13, 14 and 15 did not show in any case tried on 2026-12-18, nor 1 and 14 in those of
2026-12-22: a file error is string 26 when Windows denies access, on opening and on saving, and else
Windows' own text. String 7 shows when the edit control reports that it has no memory
(`EN_ERRSPACE`) or is full (`EN_MAXTEXT`), captioned `Notepad`, with the warning icon and `OK`.

## Main window and text area

Measured at 100 % with the window placed at 100,100 and sized 800 x 600 (the fixtures
`notepad-main-empty.json` and `notepad-main-text.json`).

| What | Value |
| --- | --- |
| Window, client | 800 x 600 window, 784 x 541 client area, the client at 8,51 in the window (7 px invisible resize borders; the visible frame 786 x 593) |
| Menu bar | 19 px high, directly above the client area; items `File` 0-32, `Edit` 32-66, `Format` 66-118, `View` 118-157, `Help` 157-196 (x in the client); Segoe UI 9 pt |
| Text area | the whole client area above the status bar: 784 x 518 with the status bar, a vertical scroll bar always and a horizontal one with Word Wrap off |
| Status bar | 23 px high at the bottom of the client area (y 518) |
| Text, Consolas 11 | 8 px a character, 18 px a line |
| Margins | 4 px before the first character, 0 above the first line, 3 px at the right (`EM_GETMARGINS`) |
| Caret | 1 px wide, the line's height (18 px), drawn at the left edge of the character after it |
| Selection | `#0078D7` behind `#FFFFFF` text, ClearType; the same when the Find dialog has the focus; a line end in the selection adds nothing to its width; the highlight reaches 1 px past the last selected character's cell |

### Menus as drawn

Read from the fixtures and screenshots of stage 01, with the texts' widths as GDI measures them
in the menu font, Segoe UI 9 pt (2026-12-22); positions in px of the menu bar's or the open menu's
client area.

| What | Measured |
| --- | --- |
| Menu bar | 20 px: the items, 19 px high and as wide as their text and 14 px (`File`, 18 px of text, is 32), the text 7 px in and 2 px down; under the last row of the items, which is the line `#F2F2F2`, a row `#F0F0F0` above the client area. Under an open item its last row is `#91C9F7` |
| Open menu | a frame of a 1 px border and 2 px of the menu's colour (the window 6 px wider and higher than its client area); items 22 px high, separators 7 px with their line 3 px down from x 28 to the right edge |
| Width | 84 px more than the longest text and the longest shortcut together: File 71 + 68 + 84 = 223, Edit 97 + 44 + 84 = 225, Format 60 + 84 = 144, View 52 + 84 = 136, Zoom 115 + 60 + 84 = 259, Help 82 + 84 = 166, the context menu 174 + 84 = 258 |
| An item | the text at x 32 and 3 px down; the shortcut right-aligned, ending 18 px from the right edge; a submenu's arrow, Windows' glyph, in those 18 px; x 0 to 27 the gutter, `#F0F0F0`, under the separators too |
| Highlight | translucent: `#91C9F7` over the menu's colour, `#90C8F6` over the gutter |
| Check mark | Windows' glyph, `#333333` at most, on a square of 22 x 22 px at x 0, `#90C8F6` |
| Where a menu opens | a menu bar menu: the frame's top-left on the item's bottom-left (y -1 of the client area); a submenu: the frame 3 px into its item's right edge and 3 px above its top; the context menu: the frame's top-right at the click, its top at the click, as Windows drops menus to the left of the hand on the reference machine (`SPI_GETMENUDROPALIGNMENT` true), which the menu bar's menus do not follow; the context menu after Shift+F10 or the Menu key (`WM_CONTEXTMENU` at -1, -1): the frame's top-right on the centre of the edit control's window, its vertical scroll bar included, in whole pixels (left + width / 2, top + height / 2), wherever the caret is: in an edit window of (108,151)-(892,692), the menu (236,421)-(500,726) with the caret at 0, 500 and 900; where the work area's bottom (1040) leaves no room below, above the centre, its bottom-right on it: in an edit window of (108,670)-(892,1211), the menu (236,635)-(500,940) (2026-12-22: `System32\notepad.exe` in a job object, the message posted to its `Edit`, the job ended after) |
| From the keyboard | a menu opened with Alt and its letter highlights its first item, a grey one too (`#E6E6E6`) |
| Status bar text | 2 px into its part (the part's rectangle as UI Automation gives it) and 7 px below the bar's top line |

### Scroll bars

| Case | Measured |
| --- | --- |
| Word Wrap off | both bars shown always; a bar whose text fits is shown disabled (grey arrows, no thumb) |
| Word Wrap on | no horizontal bar; the vertical bar shown, disabled while the text fits |
| Wheel | 3 lines a notch, Windows' setting (`WheelScrollLines` 3) |
| Horizontal range | in pixels: from 0 to the longest line's width (200 characters: 1,600 px), page the text width without margins (760 px in a 767 px area), so End on that line scrolls to 841 |

### Status bar

Its parts, left to right, in Segoe UI 9 pt on `#F0F0F0`, separated by 1 px lines `#D7D7D7`,
with a 1 px line `#D7D7D7` along its top:

| Part | Width | Shows |
| --- | --- | --- |
| 1 | the rest | nothing; string 55 or 54 after a Find Next or Find Previous that wrapped around |
| 2 | 140 px | a space, then string 37: `  Ln 3, Col 12`, two spaces before `Ln` (the part's text through UI Automation is `  Ln 1, Col 1`; parts 3 and 4 show their strings as they are) |
| 3 | 50 px | string 56, ` 100%` |
| 4 | 120 px | strings 51-53, ` Windows (CRLF)` |
| 5 | to the right edge, 121 px with the size grip | string 60, ` %s`, with the encoding's name (strings 32-35, 57, 58, which hold no space): ` UTF-8` |

The parts keep their widths and stay right-aligned: in a client area W px wide, part 2 starts at
W - 431, part 3 at W - 291, part 4 at W - 241, part 5 at W - 121. In a narrow window the left
parts lose their left side and then vanish: at W = 384 part 2 shows from 0 to 93 with its text
from its left edge, part 1 is gone; at W = 284 part 2 is gone and part 3 starts at 0.

Strings 54 and 55 appear in part 1 when a Find Next or Find Previous wraps around (from the
dialog, F3 or Shift+F3); the next search that does not wrap clears it, typing does not. `Ln`
and `Col` are the line and column of the caret; after a find they show the end of the
selection (`alpha` found on line 1: `Ln 1, Col 6`).

### Zoom

| What | Value |
| --- | --- |
| Steps | 10 percentage points: Ctrl+Plus from 100 % gives 110, 120 ... 500; Ctrl+Minus gives 90, 80 ... 10 |
| Limits | 10 % and 500 %; further presses change nothing |
| Ctrl+wheel | one step a notch, up to zoom in |
| Numpad | Ctrl+Numpad +, Ctrl+Numpad - and Ctrl+Numpad 0 as the main keys |

## Light colours

Notepad with Windows' default colours and the Aero visual style. *Screenshot* marks a colour
sampled from Notepad's windows, *theme* one drawn with `DrawThemeBackground` (see "How each part
was measured").

| Element | Colour |
| --- | --- |
| Text area | `#FFFFFF`, text `#000000`, selection `#0078D7` with `#FFFFFF` text (screenshot) |
| Menu bar | `#FFFFFF`, text `#000000` (screenshot); a 1 px line `#F2F2F2` along its bottom (theme) |
| Menu bar item under the mouse | `#E5F3FF` with a `#CCE8FF` border (theme) |
| Menu bar item open | `#CCE8FF` with a `#99D1FF` border (screenshot and theme) |
| Popup menu | `#F2F2F2`, border `#CCCCCC` 1 px, separator `#D7D7D7` 1 px (screenshot and theme) |
| Popup item under the mouse or the keyboard | `#91C9F7` (screenshot and theme); `#90C8F6` over the gutter, x 0 to 27 (screenshot) |
| Popup gutter | `#F0F0F0`, x 0 to 27 of each item and separator (screenshot) |
| Grey item | text `#6D6D6D`; under the mouse `#E6E6E6` (screenshot) |
| Check mark | `#333333` on a `#91C9F7` square; grey `#A3A3A3`; radio bullet the same colours (theme). In Notepad's View menu the square is 22 x 22 px and `#90C8F6` (screenshot) |
| Status bar | `#F0F0F0`, text `#000000`, dividers and top line `#D7D7D7`, size grip dots `#BFBFBF` (screenshot) |
| Scroll bar track | `#F0F0F0` (screenshot and theme) |
| Scroll thumb | `#CDCDCD`; under the mouse `#A6A6A6`; dragged `#606060` (theme; idle also screenshot) |
| Scroll arrows | glyph `#606060` on the track; under the mouse `#000000` on `#DADADA`; pressed `#FFFFFF` on `#606060`; disabled `#BFBFBF` (theme) |
| Dialog background | `#F0F0F0`, text `#000000` (screenshot) |
| Button | `#E1E1E1`, border `#ADADAD`; under the mouse `#E5F1FB`, border `#0078D7`; pressed `#CCE4F7`, border `#005499`; default: a second `#0078D7` border inside; disabled `#CCCCCC`, border `#BFBFBF`, text `#838383` (screenshot and theme) |
| Edit box | `#FFFFFF`, border `#7A7A7A`; under the mouse `#171717`; focused `#0078D7`; disabled `#CCCCCC` (theme; focused and idle also screenshot) |
| Check box | `#FFFFFF` box, border `#333333`, mark `#333333`; under the mouse border `#0078D7`; pressed `#CCE4F7` with `#005499`; disabled border `#CCCCCC` (theme) |
| Radio button | as the check box, the dot `#333333` (theme) |
| Group box | 1 px `#DCDCDC` line (theme) |
| Link | `#0066CC` (screenshot: `Input Values`, `Show more fonts`) |

## Keys and editing

Measured in Consolas 11 on scratch files (2026-12-18; "Words" to "Moves with a selection" and
the rows of Undo but the last two on 2026-12-20).

| Case | Measured |
| --- | --- |
| Caret stops | Right and Left step over `e` + U+0301 in one stop, over a surrogate pair (😀) in one and over CR LF in one |
| Delete, Backspace | Delete before `e` + U+0301 deletes both; Backspace after it deletes U+0301 alone; Backspace after a surrogate pair deletes both halves; Delete or Backspace at CR LF deletes both |
| Ctrl+Right, Ctrl+Left | stop at the start of each word, words parted by spaces only: in `alpha.beta, gamma  delta` the stops are 0, 12 (`gamma`), 19 (`delta`), 24 (the end) |
| Words | a word takes the spaces after it. A tab, U+000B, U+000C, U+0085, U+00AD, U+1680, U+2000 to U+200B, U+2028, U+2029, U+202F, U+205F and U+3000 part words too, a run of them and spaces going to the word before, but such a character right after a space starts a word: the stops of `a`, tab, `b` are 2, 3; of `a`, space, tab, `b` 2, 3, 4; of `a`, tab, space, `b` 3, 4. U+00A0 and U+FEFF part nothing |
| Words and line breaks | a line break (CR LF, LF or CR) is a word of its own and takes the spaces and tabs that start the next line: in `five` CR LF CR LF two spaces `six` the stops are 4, 6, 10, 13 |
| Words without spaces | each ideograph, kana and emoji is a word (`中文字 a`: 1, 2, 4, 5; `ab中文`: 2, 3, 4; `あいア`: 1, 2, 3), a closing mark staying with the one before (`中。文`: 2, 3); Hangul goes by spaces; Thai by Windows' dictionary (`สวัสดีครับ a`: 6, 11, 12) |
| Double click | selects the word and the spaces after it: `alpha.beta, `, `gamma  `, `delta`. A click whose nearest position is a word's start selects the word before it, unless the word starts a line |
| Moves with a selection | Left goes to its start and Right to its end, whichever end the caret is at; Ctrl+Left, Ctrl+Right, Home and End go from the caret; Ctrl+Delete and Ctrl+Backspace delete the selection alone |
| Ctrl+Delete, Ctrl+Backspace | delete to the next word start, from the previous one: Ctrl+Delete at 0 leaves `gamma  delta`, at 6 leaves `alpha.gamma  delta`; Ctrl+Backspace at the end leaves `alpha.beta, gamma  ` |
| Home | column 1, whatever the indent (spaces or a tab); a second Home stays there (with Word Wrap off, and on with lines of one row; on a wrapped line's later row, see "Word Wrap") |
| Undo | one level; a second Ctrl+Z puts the edit back. A step is one place, what was put in there and what was taken out. Text typed, pasted or put in by Time/Date where the step's text ends joins it, spaces and Enter included; moving the caret away and back does not end it. A deletion (Backspace, Delete, Cut, by words too) joins a step that only took text out when it touches its place, on either side. Anything else starts a new step: Backspace over text just typed (`xyz`, Backspace, Undo: `xyz`), a deletion that reaches over both sides of the last one, a Replace (of two Replaces, Undo reverts the second), a Replace All |
| Undo, what joins | from `alpha beta`: Cut of `beta`, then `xy` typed, is one step; so are `xy` typed then a paste, a paste then `xy`, two pastes, and a deletion then a paste |
| Undo of an Undo | the step turned round, and it goes on as such: `xy` typed, Undo, then `k` typed is one step, whose Undo shows `xy` |
| Undo, the selection | what comes back is selected, the caret at its end; when nothing comes back, the caret is where the text was taken out |
| Undo and Save | Save keeps the undo step, and a run of typing goes on across a save: `ab`, Ctrl+S, `cd`, Ctrl+Z removes `abcd` |
| Undo and the title | the `*` stays after an Undo that brings back the saved text |
| Tab, Consolas 11 | stops every 64 px from the left margin: `b` after `a`, tab at x = 68 (the 9th character cell) |
| Tab, Arial 11 | stops every 64 px from the left margin too: after `a` (8 px) at 68, after 10 `W` at 196, two tabs at 132 |
| Tab width | 8 average character widths, the average as Windows' dialog base unit: (width of `a`-`z` `A`-`Z` + 26) / 52, rounded down; Arial 11: (432 + 26) / 52 = 8, so 64 px |
| Time/Date (F5) | the short time, a space, the short date: `14:25 18/12/2026` at 14:25:09 on 18 December 2026, in place of the selection, the caret after it |
| Search with Bing | the default browser on `https://go.microsoft.com/fwlink/?linkid=873217&q=alpha&form=NPCTXT` for `alpha` selected (read from the command line of the browser process `System32\notepad.exe` started); the copy of `notepad.exe` started nothing |
| Search with Bing, the text in the address | the selection's first 127 UTF-16 code units (`   ` and 130 `x` give 124 `x`; 126 `x` and 😀 give 126 `x` and `%EF%BF%BD`, the half of the pair cut off), then spaces, tabs, CR and LF taken off both ends (a tab, a space, `tab and space`, a space and a tab give `tab%20and%20space`; CR LF and `end` give `end`; U+00A0 and U+3000 stay), then every UTF-8 byte but `A`-`Z`, `a`-`z`, `0`-`9`, `-`, `.`, `_`, `~` as `%XX` in capitals: `weather Cluj` gives `weather%20Cluj`, ``a+b&c=d#e%f/g?h:i@j!k$l'm(n)o*p,q;r~s"t<u>v[w]x\y^z`{\|}_.-`` gives `a%2Bb%26c%3Dd%23e%25f%2Fg%3Fh%3Ai%40j%21k%24l%27m%28n%29o%2Ap%2Cq%3Br~s%22t%3Cu%3Ev%5Bw%5Dx%5Cy%5Ez%60%7B%7C%7D_.-`, `é中😀` gives `%C3%A9%E4%B8%AD%F0%9F%98%80`, `a`, tab, `b`, CR LF, two spaces, `two` gives `a%09b%0D%0A%20%20two`. Spaces alone, or a lone CR LF, give `q=&form=NPCTXT`. A NUL shows in Notepad's text as a space and is taken off as one. With nothing selected the item is grey; the command sent all the same opens `https://go.microsoft.com/fwlink/?linkid=873217` alone (2026-12-22: `System32\notepad.exe` in a job object of a scratch program, which suspended the browser process it started, read its command line and ended it, so no page opened) |

### Moving and scrolling the view

Measured with Word Wrap off in Consolas 11, in a text area of 767 x 524 px (760 px of text, 29
rows of 18 px), on 200 lines (2026-12-20). "Top" is the first line shown.

| Case | Measured |
| --- | --- |
| Up, Down | to the character nearest the x the caret is drawn at now; the column it started from is not remembered: from column 41 down over a line of 10 characters, then one of 50, it is at column 11; after an empty line, at column 1. On the first or the last line nothing moves |
| Page Down, Page Up | the view moves by a row less than it shows (28), or as far as there is text, and the caret by as many lines, staying on its row of the view: from line 172 with top 169, Page Down gives line 175 with top 172, the last top, and a second one changes nothing; the caret does not go to the last line. In a text that fits, neither moves anything |
| Ctrl+Home, Ctrl+End | Ctrl+End shows the last line as the last row (top 172) |
| A caret scrolled out of the view | Up and Down go to the row just outside the view on the caret's side, and the view moves by one: with top 100, from line 98 either goes to line 99, from line 130 either goes to line 129 (top 101). Page Down and Page Up move the view first and then count from that row: from line 100 with top 20, Page Down gives line 77 with top 49. Any other key, and typing, scrolls the caret's own line to the nearest edge of the view |
| Scrolling across to the caret | when the caret is outside the 760 px, the view moves by what it is outside and a third of the text's width, rounded down to whole average characters, up to the end of the range: along a long line, at character 96 (x 768) from 0 to 256, at 128 to 512; back, at character 63 from 512 to 256. The same rule gives every jump measured at text widths of 660, 463, 369 and 260 px. In the proportional MS Shell Dlg the jumps are whole average characters too, up to 3 characters off the rule (not pursued) |
| End, Home | End on a line of 300 characters scrolls to 1,888, on the longest line to the end of the range, the caret on the last pixel of the text's width; Home to 0 |
| The horizontal range | from 0 to the longest line's width less the text's width, and a pixel; it does not shrink at once when that line does, so that deleting at its end moves nothing |
| Ctrl+Up, Ctrl+Down | nothing |
| Ctrl+Page Down | scrolls a page less an average character to the right (752 px); the caret stays |
| Ctrl+Page Up | scrolls to the right end, whatever the place; the caret stays |
| Shift+Delete with nothing selected | deletes the character after the caret, as Delete |
| Ctrl+Shift+Delete, Ctrl+Shift+Backspace, Shift+Backspace, Shift+Enter, Ctrl+Enter, Shift+Tab | as without Shift, and Ctrl+Enter as Enter; Ctrl+Shift+Delete with text selected deletes it and cuts nothing |
| Control characters typed | Ctrl+I a tab, Ctrl+J and Ctrl+M a line break; U+001E and U+001F (Ctrl+Shift+6 and Ctrl+Shift+- on a US keyboard) go in as they are; the others type nothing |
| Click | the nearest character edge, the later one at exactly half a character; in the left margin, the line's start; below the last line, the nearest character of that line. On the rest of a row at the bottom that does not fit whole, the row it belongs to, which is then scrolled into view |
| Drag outside the text area | each move of the mouse goes to the row just outside, at the mouse's x, and scrolls by one row, and across by the rule above. A mouse held still there scrolls nothing (1 scroll in 1.5 s, with posted messages and with the real mouse alike) |
| Drag after a double click | selects whole words: nothing changes while the mouse is on the word, then the selection goes to the far end of the word under it |
| Scroll bars | an arrow scrolls a line, or across an average character (8 px); beside the thumb, a page of 28 lines, or 759 px. The caret stays in the text and is not drawn outside the view. The last top shows the last line as the last row |
| Wheel | a whole notch at a time: half a notch does nothing until the other half comes. Tilting it scrolls 3 average characters (24 px) a notch |
| Select All | does not scroll |
| A row that does not fit whole at the bottom | left blank |
| Text scrolled across | cut at the margins: the 4 px at the left stay blank |

What control characters and some others look like, between `a` and `b` in Consolas 11:

| Characters | Shown |
| --- | --- |
| U+0000 | a space |
| U+0001 to U+001B without the tab and line breaks, U+007F | a box 4 px wide; U+0002 a blank of 6 px, U+000C an arrow up of 10 px |
| U+001C to U+001F, U+0080, U+0085 and U+009F (the others between them not tried), U+200B to U+200F, U+2029, U+202E, U+2060, U+FEFF | nothing, no width |
| U+2028 | a dashed box with `L SEP`, 15 px |
| U+00AD | a hyphen, 8 px |

## Find, Replace and Go To

| Case | Measured |
| --- | --- |
| Hidden controls | Find and Replace hide `Match &whole word only` and `&Help`; nothing moves up: `Match case` stays at 4,42 DLU in Find and 4,62 in Replace, leaving the hidden row empty |
| Prefill | with text selected, Find and Replace put in `Find what` the selection's first 127 characters, line ends included (`three four` CR LF `f`); with nothing selected, the last search |
| F3 with no search yet | searches the saved search text of the settings (the owner's `searchString`) without opening the dialog |
| Matching | Windows' comparison of the user's locale. With Match case on and off: `ß` and `ss` find each other, `é` finds `e` + U+0301 and back, `ae` finds `æ`, a soft hyphen (U+00AD) in the text is skipped (`ab` finds `a`, U+00AD, `b`), `K` (U+212A, Kelvin) finds `K`. Without Match case, case does not count besides: `é` finds `É`, `ǆ` finds `ǅ` and `Ǆ`, `a` finds `A`, `а` finds `А`, `SS` and `ß` find each other, U+212A and `k` find each other; but `i` does not find `İ`, nor `İ` `i`, nor `I` `ı`, nor `ı` `I`. With Match case on, case counts: `SS` and `ß` do not find each other, nor `ǆ` and `ǅ`, nor U+212A and `k`. Not equal either way: `e` and `é`, `Ａ` and `A` (width), `ア` and `あ` (kana), `a-b` and `ab` |
| Replace All | replaces every match from the start of the text to its end, whatever the caret, the selection and Wrap around; afterwards the caret is at the start, nothing selected, the view at the top; one Undo restores the text and selects all of it |
| Replace | with a selection that does not match `Find what`, selects the next match after it and replaces nothing; with one that matches, replaces it and selects the next match, or with none left shows string 6 and leaves the new text selected (2026-12-20) |
| Go To Line | the box holds the caret's line and takes digits only (`ES_NUMBER`), with the edit control's default limit of 30,000 characters; the caret goes to the start of the line (column 1), and the view scrolls only as far as needed to show it (line 150 of 200 from the top: the line becomes the last one shown) |
| Go To 0, empty, too large | 0, an empty box, 5 in a 3-line text and `9999999999` all show string 31, captioned `Notepad - Goto Line`, no icon, `OK`; after it the Go To Line dialog is open again |

## Word Wrap

With Word Wrap on, in Consolas 11 at 95 characters a row (760 px):

| Case | Measured |
| --- | --- |
| `Ln`, `Col` | lines and columns of the file, not rows: on the second row of a 200-character line, `Ln 1, Col 191` |
| Where a row breaks | after a space only: `.`, `-`, `,` and `/` do not break; a word longer than the row breaks at the row's width |
| Spaces at the break | a row holds one space past its width; further spaces start the next row: 90 characters, 10 spaces and `z` make a row of 96 characters and a row of 4 spaces and `z`; a longer run of spaces fills rows of 96 |
| Home, End | on a 200-character line without spaces (rows `Col` 1-95, 96-190, 191-200): from `Col 151`, Home goes to `Col 96`, the row's start; End goes to the row's end, the caret drawn after its last character (`Col 191` on row 2; from `Col 21`, `Col 96` on row 1); End pressed again there goes on to the end of the next row (`Col 96` to `Col 191`, `Col 191` to `Col 201`); Home right after End at a row's end goes to the start of the row the caret is drawn on (`Col 191` on row 2, then Home: `Col 96`). On a line's last row (from `Col 196`) and on a line of one row (`ab`), End goes to the line's end and End again stays there |
| Go To | grey |

## Files

### Encodings without a byte order mark (`Auto-Detect`)

| Bytes | Opens as | Shows |
| --- | --- | --- |
| none (empty file) | `UTF-8` | |
| `hello world` (ASCII) | `UTF-8` | |
| `61 C3 A9 62` (valid UTF-8) | `UTF-8` | `aéb` |
| `61 E9 62` (invalid UTF-8) | `ANSI` | `aéb` |
| `hello world` in UTF-16 LE (`68 00 65 00 ...`) | `UTF-16 LE` | `hello world` |
| `hello world` in UTF-16 BE (`00 68 00 65 ...`) | `UTF-8` | each `00` as a space: ` h e l l o   w o r l d` |
| `hello`, `00`, `world` | `UTF-8` | `hello world`: the NUL shows as a space, and Save writes it as `20` |

Invalid UTF-8 after a byte order mark (`UTF-8 with BOM`) shows `�` (U+FFFD): one for a lone
continuation byte (`80`), one for a sequence cut short after 1, 2 or 3 bytes (`C3`; `E2 82`;
`F0 9F 98`, each followed by `b`), two for `C3 C3`, two for an encoded surrogate (`ED A0 80`).

How many `�` an invalid sequence gives (stage 03, 2026-12-19). Notepad decodes UTF-8 and ANSI
with Windows' `MultiByteToWideChar` (its code calls it with `CP_UTF8` and
`MB_ERR_INVALID_CHARS` to test UTF-8, read from the disassembly of `notepad.exe`). Windows'
UTF-8 decoder differs from .NET's (`Encoding.UTF8`) in one case: after a lead byte `E0`, `ED`,
`F0` or `F4`, a second byte in `80`-`BF` but outside the lead's own range (`A0`-`BF` after `E0`,
`80`-`9F` after `ED`, `90`-`BF` after `F0`, `80`-`8F` after `F4`) makes the two bytes one `�`,
where .NET gives one for each. Every other byte gives one `�` when it cannot start a character
(`80`-`C1`, `F5`-`FF`) or when the continuation bytes after it stop short, all the bytes read
so far making that one `�`. In Notepad: `ED A0 80 b` shows `� � b` (.NET: three `�`),
`E0 80 80 b` `� � b`, `F4 90 80 80 b` `� � � b`, `C0 80 b` `� � b`, `F5 80 b` `� � b`. A decoder
written to that rule gave what `MultiByteToWideChar(CP_UTF8, 0, ...)` gives for every sequence
of 1 to 4 bytes over 26 telling byte values (509,704 sequences) and for 200,000 random
sequences of 1 to 23 bytes: `0 of 509704 sequences differ`, `random: 0 of 200000 differ`.

Code page 1252 (`ANSI` on the reference machine): `MultiByteToWideChar(1252, 0, ...)` and .NET's
`Encoding.GetEncoding(1252)` (`CodePagesEncodingProvider`) agree on all 256 bytes
(`1252: 0 of 256 bytes differ`); the five bytes 1252 leaves undefined show as the control
characters of the same number (`81 8D 8F 90 9D` shows U+0081 U+008D U+008F U+0090 U+009D).

The double-byte code pages (932, 936, 949, 950), measured on `MultiByteToWideChar` alone, since
the reference machine's `ANSI` is 1252 (stage 03 review, 2026-12-19): a lead byte takes the byte
after it whatever that byte is, a CR or an LF included, and the two make one character. In 932,
`41 82 0A 62` gives U+0041 U+30FB U+0062 (no LF), `41 82 0D 0A 62` U+0041 U+30FB U+000A U+0062,
`41 E9 0A 62`, `41 82 20 62` and `41 82 3F 62` U+0041 U+30FB U+0062; in 936, 949 and 950,
`41 B0 0A 62` and `41 B0 0D 62` give U+0041 U+003F U+0062. A CR or LF after a lead byte is
therefore no line break.

UTF-16 after a byte order mark: an odd last byte shows nothing (`FF FE 61 00 62` shows `a`;
`FE FF 00 61 00` shows `a`); a lone surrogate is kept (`FF FE 61 00 3D D8 62 00` shows U+0061
U+D83D U+0062).

With a byte order mark: `EF BB BF` `UTF-8 with BOM`, `FF FE` `UTF-16 LE`, `FE FF` `UTF-16 BE`.

The command-line switches `/a` and `/A` open the file as `ANSI`, `/w` and `/W` as `UTF-16 LE`,
whatever its bytes (a UTF-8 `aé` shows `aÃ©` with `/a`; `61 C3 A9 62` shows U+C361 U+62A9 with
`/w` and with `/W`).

Which file without a byte order mark Notepad takes for UTF-16 LE (stage 03, 2026-12-19): one
for which Windows' `IsTextUnicode`, asked for every test (`-1`), answers true, unless the tests
it reports passed are `IS_TEXT_UNICODE_STATISTICS` (`0x0002`) alone and the file is under 100
bytes. This check comes before the UTF-8 one. Read from the disassembly of `notepad.exe`
(10.0.19041.4522): both calls of `IsTextUnicode` are preceded by `or dword ptr [rsp+40h],
0FFFFFFFFh` and followed by `cmp dword ptr [rsp+40h],2` / `cmp ebx,64h` / `cmovl eax,esi`; and
measured on the copy, the encoding read from the status bar and the text through `WM_GETTEXT`,
beside `IsTextUnicode`'s answer and flags:

| Bytes | Size | `IsTextUnicode`, flags | Opens as |
| --- | --- | --- | --- |
| `hello world` in UTF-16 LE | 22 | true, `0x1006` | `UTF-16 LE` |
| `привет мир` in UTF-16 LE (`3F 04 40 04 ...`) | 20 | true, `0x1006` | `UTF-16 LE` |
| `привет` in UTF-16 LE, no space | 12 | true, `0x0002` | `UTF-8`, `3F 04 ...` as `?`, U+0004, ... |
| `приветa` in UTF-16 LE | 14 | true, `0x0002` | `UTF-8` |
| `п` 49 times in UTF-16 LE | 98 | true, `0x0002` | `UTF-8` |
| `п` 50 times in UTF-16 LE | 100 | true, `0x0002` | `UTF-16 LE` |
| `Bush hid the facts` (ASCII) | 18 | true, `0x0002` | `UTF-8` |
| `Bush hid the facts ` 6 times (ASCII) | 114 | false, `0x0000` | `UTF-8` |
| `中文测试文本` in UTF-16 LE | 12 | false, `0x0000` | `ANSI` |
| `abcdefgh中` in UTF-16 LE | 18 | true, `0x1000` | `UTF-16 LE` |
| `hello привет`, and `line one` CRLF `строка два` CRLF, in UTF-16 LE | 24, 44 | true, `0x1006` | `UTF-16 LE` |
| `ab` in UTF-16 LE (`61 00 62 00`) | 4 | true, `0x0003` | `UTF-16 LE` |
| `h` in UTF-16 LE (`68 00`) | 2 | false, `0x0005` | `UTF-8`, `h` and a space |
| `п` in UTF-16 LE (`3F 04`) | 2 | true, `0x0002` | `UTF-8` |
| `hello world` in UTF-16 LE and `!` (an odd size) | 23 | false, `0x1206` | `UTF-8` |
| `hello`, `00 00`, `world` in UTF-16 LE (U+0000) | 22 | false, `0x1102` | `UTF-8` |
| `x` in UTF-16 LE, U+0000 at byte 254, 256 or 300 | 356 to 402 | false, `0x1102` | `UTF-8` |
| `x` in UTF-16 LE, U+0000 at byte 5,000, 70,000 or 2 MiB | 5,102 to 2,097,254 | true, `0x1003` | `UTF-16 LE` |
| `x` in UTF-16 LE, 2 MiB, and `!` (an odd size) | 2,097,153 | false, `0x1203` | `UTF-8` |
| `hello world` in UTF-16 BE; `привет мир` in UTF-16 BE | 22, 20 | false | `UTF-8` |

`IsTextUnicode` reads the first 512 bytes and the size alone: U+0000 at byte 510 was seen and
at byte 512 was not, and replacing every byte after the 512th with random bytes changed none of
1,000 answers on random texts of 600 to 40,000 bytes (`tail after 512 bytes replaced: 0 of 1000
answers changed`); an odd size answers false at any size (3; 1,001; 1 MiB + 1; 64 MiB + 1).

All of the above is a file of the command line, which Notepad examines whole. Through Open with
`Auto-Detect` it runs the same tests on the first 1,024 bytes, takes a file of one byte for `UTF-8`,
and opens the file in that encoding whatever follows (stage 09, 2026-12-23):

| File | Command line | Open, `Auto-Detect` |
| --- | --- | --- |
| `a` 2,000 times, `E9`, `aaa` | `é` | `�` |
| `a` 1,023 times, `C3 A9`, `aaa` | `é` | `Ã©` |
| `a` 500 times, `E9`, `a` 1,500 times | `é` | Chinese characters: taken for `UTF-16 LE` |
| `E9` | `é` | `�` |
| `a` 2,000 times, `C3 A9`; `ab`, `E9` | `é` | `é` |

An encoding chosen in Open's list is the file's whatever its bytes, and a mark is left out only when it
is that encoding's: a file with `EF BB BF` opened as `UTF-8` shows U+FEFF at its start, which a save
keeps, and opened as `ANSI` `ï»¿`.

Of the two orders of UTF-16 the choice decides only how the file is saved, with that encoding's mark. It is
read in the order its mark says and, without a mark, as little-endian (from the disassembly, and tried on
2026-12-23 with the text `ab`):

| File | Opened as | Shows |
| --- | --- | --- |
| marked `FF FE` | `UTF-16 BE` | `ab` and a space |
| marked `FE FF` | `UTF-16 LE`, or with `/w` | `ab` and a space |
| big-endian without a mark (`00 61 00 62`) | `UTF-16 BE`, `UTF-16 LE`, or with `/w` | `愀戀` (U+6100, U+6200) |
| little-endian without a mark (`61 00 62 00`) | `UTF-16 BE` | `ab` |

### A file that starts with `.LOG`

A file whose first four characters are `.LOG`, in capitals, gets the time and date at its end as it opens,
from the command line, the Open dialog or a drop alike (2026-12-23, at 13:53, en-GB):

| File | Shows |
| --- | --- |
| `.LOG` | `.LOG` CRLF `13:53 23/12/2026` CRLF, the caret at the end |
| `.LOG` CRLF `old`; the same in `ANSI`, in `UTF-16 LE` | the same after `old` |
| `.LOG` LF `old` LF; `.LOG` CR `old` | the same after them, with CRLF: not the file's line end |
| `.LOGS old` | the same: only four characters are looked at |
| `.log` CRLF `old`; a space, then `.LOG` | the file as it is |
| `.LOG` and 200 lines | the same at the end, scrolled into view |

The text has changes then: the title has its `*`, and New or a drop asks to save. It is one edit, put in as
Time/Date (F5) puts its text: Undo takes it out, and what is typed right after it goes with it.

A text saved in ANSI with characters lost, which Notepad reads again ("Saving in ANSI"), gets them once more:
`.LOG` CRLF `é`, opened, `ă` typed and saved, then shows `a` where `ă` was, CRLF, the time and date and CRLF
after it, the caret where it was and `*` in the title; the file does not hold the second ones, and Undo takes
them out. From the disassembly, not tried: `/p` and `/pt` read the file in the same way, so a `.LOG` file is
printed with the time and date.

### Line ends

| File | Status bar | Lines | Enter inserts | Save |
| --- | --- | --- | --- | --- |
| `a` CRLF `b` LF `c` CR `d` | `Windows (CRLF)` | 4 | CR LF | writes the old line ends as they were |
| `a` LF `b` CRLF `c` CR `d` | `Unix (LF)` | 4 | LF | as they were |
| `a` CR `b` CRLF `c` LF `d` | `Macintosh (CR)` | 4 | CR | as they were |
| `a` LF CR `b` | `Unix (LF)` | 3 (LF, then CR: two line ends) | LF | as they were |
| `a` CR CR LF `b` | `Macintosh (CR)` | 3 (CR, then CR LF) | CR | as they were |

Every CR LF, LF and CR ends a line; the first one decides the status bar and what Enter inserts.

### Command line

| Command line | Opens |
| --- | --- |
| `notepad.exe C:\...\sp dir\a b.txt`, without quotes | `a b.txt`: the rest of the line is one path |
| the same, quoted | `a b.txt` |
| `notepad.exe C:\...\sp dir\a`, `a` absent | string 2 for `C:\...\sp dir\a.txt` |
| `notepad.exe plain`, both `plain` and `plain.txt` present | `plain` |
| `notepad.exe onlytxt`, only `onlytxt.txt` present | `onlytxt.txt` |
| `notepad.exe nothing`, neither present | string 2 for `nothing.txt` |
| `notepad.exe y.log`, absent | string 2 for `y.log` (a name with an extension gets no `.txt`) |
| `notepad.exe nf.txt`, from the folder, absent | string 2 for `nf.txt`, the name as typed |
| `C:\...\A.TXT`, the file being `a.txt`; `"C:\...\ALONGN~1.BAK"` | the title shows the name the disk has, `a.txt` and `a long name.bak` |
| `"C:\...\a b.txt" junk`; `'C:\...\a b.txt'`; `"C:\...\a b.txt` | `a b.txt`: the path ends at the closing quote, `"` or `'`, or at the line's end |
| `C:\...\a "b.txt"` | Windows' text for a forbidden name: the quote is part of the path |
| `/aC:\...\u8.txt`; `/a "C:\...\u8.txt"` | `u8.txt` as `ANSI`: a switch needs no space after it |
| `/a`; `/w`, nothing after it | an empty window |
| `/a /w C:\...\u8.txt`; `C:\...\u8.txt /a` | only the first switch is one: the rest is the path, which Windows refuses |
| `/p`, nothing after it | string 2 for `/p.txt` |
| `notes.v1 draft`, absent | string 2 for `notes.v1 draft.txt`: Windows (`PathFindExtension`) sees no extension with a space in it |
| `zz.`, absent | string 2 for `zz.` |
| `sub\new4.txt`, absent | string 2 for `C:\...\sub\new4.txt`: a path that names a folder is made whole |
| `"sub\new4.txt"`, absent | string 2 for `sub\new4.txt`: in quotes it stays as typed |
| `C:\...\nofolder\x.txt`, the folder absent | `The system cannot find the path specified.`, then an empty window |
| a folder | string 26, then an empty window |
| a file another process holds; `*.txt` | Windows' text for the error, then an empty window |

Notepad's window, empty and titled `Untitled`, shows before it reads the file, so string 2 and every
error stand over it. The answers to string 2: **Yes** creates the file, empty, and opens it (title
`nofile.txt - Notepad`), or leaves the empty window without a word when the file cannot be created;
**No** leaves the empty window and creates nothing; **Cancel** ends Notepad.

From the disassembly, not tried: `/pt` needs its printer in double quotes and reads neither the driver
nor the port, and without a printer the whole line is a path; `/p` and `/pt` count for nothing in a
process marked `STARTF_UNTRUSTEDSOURCE`; `/.SETUP`, for Windows' own setup, opens a file in a window
of its own kind; `RestartByRestartManager:` and an identifier bring back the text Notepad kept when
Windows restarted it (R-080).

### Dropped files

| Dropped | Measured |
| --- | --- |
| one file | opens, its encoding found from the whole file |
| two files | the first of the list opens in the same window; the other is left alone |
| a file, over a text with changes | the save prompt first |
| a folder | string 26; the text before stays |
| a file that is gone | `The system cannot find the file specified.`; the text before stays |

Every file Notepad opens, whichever way, it adds to Windows' recent files (`SHAddToRecentDocs`; from the
disassembly: the reference machine keeps no such list).

### Open and Save As

Both are Windows' file dialogs (in the app mode's colours: dark on the reference machine), 960 x
540 with a 944 x 501 client area, with Notepad's `&Encoding:` label at 519,468 and its list at
577,464, 150 x 23, left of the dialog's own `&Open` or `&Save` (739,463) and `Cancel`
(839,463), all in px of the client area.

| What | Open | Save As |
| --- | --- | --- |
| Encoding list | `Auto-Detect` (selected), `ANSI`, `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `UTF-8 with BOM` | `ANSI`, `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `UTF-8 with BOM`, set to the text's encoding |
| Filters | `Text Documents (*.txt)` (selected), `All Files  (*.*)` | the same |
| Name offered | | `*.txt` for `Untitled`; the file's name for a named text, as the disk has it (`test.txt`, `notes.bak`, `hosts`, `.gitignore`), with either filter; for a file named on the command line without `\` and `:`, the path as typed, to which the dialog adds `.txt` when Windows does not know its extension (`hosts.txt` for `hosts`, `notes.bak.txt` for `notes.bak`; `sub/a.txt` stays); empty when Notepad was started on a path in quotes that Windows would write otherwise (`"C:/.../a.txt"`, `"sub\..\a.txt"`; without quotes, `a.txt`), and when the file is gone by then |
| Folder | Documents, every time, on the reference machine, where the list of recent files is off | the same, whatever the folder of the text |

Both are set up by the same calls (from the disassembly): first the group of the Encoding list
(`StartVisualGroup`, `AddComboBox`, `AddControlItem`) and its selected item, last the title, the default
extension `txt`, the two file types and the option `FOS_FORCEFILESYSTEM` beside Windows' own; nothing
listens to the dialogs' events. In between, Save As is given the file itself (`SetSaveAsItem`), or, for a
path without `\` and `:` (`PathIsFileSpec`), its text (`SetFileName`), to which the dialog adds the
extension as if it had been typed. Before all of these, Save As asks for the property
`System.Security.EncryptionOwners` (`SetCollectedProperties`), of which nothing shows on the reference
machine. On a Windows whose ANSI code page is 936 the list has one more item, `GB18030`.

With the filter `Text Documents (*.txt)`, the name typed in Save As became:

| Typed | Saved as |
| --- | --- |
| `n1` | `n1.txt` |
| `n2.log`, `n5.TXT` | unchanged |
| `n7.txt.bak` | `n7.txt.bak.txt` |
| `n6.` | `n6..txt` |
| `n8 ` (a space at the end) | `n8.txt` |

A name keeps its extension when Windows knows it as a file type (`.log`, `.TXT`) and gets `.txt`
when it does not (`.bak` on the reference machine).

With the filter `All Files  (*.*)` (stage 09, 2026-12-23):

| Typed | Saved as |
| --- | --- |
| `n1`, `n6 ` (a space at the end) | `n1.txt`, `n6.txt` |
| `n2.log`, `n3.txt`, `n4.bak`, `n7.txt.bak`, `.n8` | unchanged |
| `n5.` | `n5` |

A name typed in quotes is saved as it is with either filter (`"n9"` as `n9`).

A path of more than 260 characters comes back from the dialogs with short names where the disk has them,
the folders' and the file's own (`FOLDER~1\ADOCUM~1.TXT`), and otherwise whole, `\\?\` before it. Notepad's
title shows the file's whole name all the same.

### Saving in ANSI

A text with a character ANSI cannot hold asks string 27 (warning icon, `OK` default, `Cancel`), one
with a look-alike too (`ă` alone); while it shows, the new file already exists, empty. Cancel deletes
it, saves nothing, and then shows `The operation completed successfully.`.

OK writes what Windows' `WideCharToMultiByte` gives without flags, a look-alike where there is one
(stage 09, 2026-12-23): `ăĂșȘțşţ−→中Ａ😀` and `e` with U+0301 are saved as `aA???st-??A??e´`, the emoji
as two `?`. Then Notepad reads the file again: the window shows what was saved, the selection where it was
and the view at the start of the text, even with the caret on line 132 (`first line shown 84` before, `0`
after), and Undo does nothing, but for a text that starts with `.LOG` ("A file that starts with `.LOG`"). After Save As
of an `Untitled` text the title stays `Untitled - Notepad`, without `*`, and the next Ctrl+S opens Save As with
no name.

.NET's code pages give the same as `WideCharToMultiByte` in the 14 ANSI code pages of Windows (874, 932,
936, 949, 950, 1250 to 1258) for all but 30 characters, among them U+2007 to U+200A, U+2012, U+2015 and
U+201B, for which they give `?` (`1252: 11 of 65536 bytes differ`, `936: 0 of 65536 bytes differ`).

### Saving and opening errors

| Case | Measured |
| --- | --- |
| Ctrl+S on a read-only file | Save As opens, offering the file's name, in the dialog's last folder (Documents for the copy); no message |
| Ctrl+S on a file another process holds without sharing | Save As opens; no message |
| Ctrl+S on a file another process has open for reading, sharing reads and writes but not deletes | saved, no message |
| Ctrl+S on a file another process has open for writing, sharing reads and writes | Save As opens; no message |
| Ctrl+S on a file the user may write but not delete | saved, no message |
| Ctrl+S on a file the user may write, in a folder where they may not add files | saved, no message |
| Ctrl+S on a file whose folder is gone | Save As opens; no message |
| Ctrl+S on a file that is gone, its folder there | saved: the file is made again, no message |
| Ctrl+S on a file whose bytes another process has locked, so that the write fails | Save As opens; no message |
| Save As over a file the user may not write (its permissions deny it) | the dialog asks to replace it; after Yes, string 26 |
| Save As into a folder deleted once the dialog had taken the name | Windows' text (see "Strings"); the text keeps its `*` |
| Save As over a file whose bytes are locked | after Yes, Windows' text for no error at all (see "Strings"); the file keeps its bytes, the text its `*` |
| Opening a file deleted once the dialog had taken its name | Windows' text (see "Strings"); the text before stays |
| Save As into a folder the user may not write | Windows' file dialog answers itself (`You don't have permission to save in this location ... Would you like to save in the Pictures folder instead?`, Yes, No) |
| Opening a file the user may not read | string 26 |
| Opening a file another process holds without sharing, from the command line | Windows' text for it (see "Strings") |
| The same, or a file that is not there, in the Open dialog | the dialog itself says so in a box of its own, and stays |
| Save in the save prompt, then a Save As that fails | the message, then Save As again with the name of the file that failed, until it is saved or cancelled |
| Opening a file of 1 GiB (1,073,741,824 bytes) or more | string 8, at once; 1,073,741,823 bytes start loading (sparse files of zeros) |

From the disassembly, not tried (the reference machine's Windows 10 Home has no file encryption): Save As of
a text whose file Windows keeps encrypted (`FILE_ATTRIBUTE_ENCRYPTED`) first gives the new file the same
encryption (`DuplicateEncryptionInfoFile`).

### The window

| Case | Measured |
| --- | --- |
| New Window | a new process whose window opens at the place and size of the settings (`iWindowPosX` ...: 2035,58, 1760 x 957 on the reference machine), with the settings' Word Wrap and status bar, whatever the first window shows; the first window is unchanged |
| Message boxes, the save prompt | near the centre of the monitor that shows the main window, not of the window: a message box 8 px right of the exact centre and 11 below it, the save prompt 8 px left of it and 51 above (1920 x 1080 monitors, whatever the box's size, the taskbar not counted) |

### Changes to save

| Case | Title | New |
| --- | --- | --- |
| `Untitled`, a letter typed | `*Untitled - Notepad` | asks |
| `Untitled`, emptied again, by Undo or by Delete | `Untitled - Notepad` | asks nothing |
| `a.txt`, a letter typed, then Undo | `*a.txt - Notepad` | asks |
| `a.txt`, emptied | `*a.txt - Notepad` | asks |

## Dialogs

Sizes are in dialog units (DLU), as the templates give them: `x,y,w,h`. At 96 DPI a DLU is a
quarter of the font's average character width across and an eighth of its height down: for
MS Shell Dlg 8 pt, 1 DLU = 1.5 px across and 1.625 px down; for Segoe UI 9 pt, 1.75 px and
1.875 px. Check: the Font dialog, 243 x 234 DLU in Segoe UI 9 pt, measured 441 x 478 px with its
frame and caption. Each dialog's measured window, client area and every control's rectangle in
px are in its fixture, `tests/testdata/fixtures/notepad-<window>.json`.

The templates in MS Shell Dlg do not ask for the shell font (`DS_FIXEDSYS`), so Windows draws
them in the face `FontSubstitutes` gives for `MS Shell Dlg`: Microsoft Sans Serif on the
reference machine (`MS Shell Dlg 2` is Tahoma there). Measured: Find's `Fi&nd what:` matches
Microsoft Sans Serif 8 pt (11 px) with a mean difference of 0.12 per channel (Tahoma 12.8,
Segoe UI 35.8). The status bar is Segoe UI 9 pt (12 px; 0.07), the menu bar Segoe UI 9 pt
(3.98; Segoe UI 11 px 13.3).

| Window | Window, client (px) |
| --- | --- |
| Find | 370 x 159, 354 x 120 |
| Replace | 361 x 192, 345 x 153 |
| Go To Line | 265 x 137, 249 x 98 |
| Font | 441 x 478, 425 x 439 |
| Page Setup | 550 x 358, 534 x 319 |
| About Notepad | 474 x 430, 458 x 391 |
| Save prompt | 366 x 162, 350 x 123 with a long path (two lines); 366 x 141, 350 x 102 for `Untitled` |

### Go To Line (notepad.exe, 166 x 60, MS Shell Dlg 8 pt)

| Control | Text | Rect |
| --- | --- | --- |
| label | `&Line number:` | 7,7,115,8 |
| edit, digits only | (the current line) | 7,18,151,14 |
| button, default | `Go To` | 55,39,50,14 |
| button | `Cancel` | 109,39,50,14 |

### Find (comdlg32 1540, 236 x 74, MS Shell Dlg 8 pt)

Notepad hides `Match &whole word only` and `&Help`; the rows below them do not move up.

| Control | Text | Rect |
| --- | --- | --- |
| label | `Fi&nd what:` | 4,8,42,8 |
| edit | | 47,7,128,12 |
| check box, hidden | `Match &whole word only` | 4,26,100,12 |
| check box | `Match &case` | 4,42,64,12 |
| check box | `W&rap around` | 4,58,64,12 |
| group box | `Direction` | 107,26,68,28 |
| radio | `&Up` | 111,38,25,12 |
| radio | `&Down` | 138,38,35,12 |
| button, default | `&Find Next` | 182,5,50,14 |
| button | `Cancel` | 182,23,50,14 |
| button, hidden | `&Help` | 182,45,50,14 |

### Replace (comdlg32 1541, 230 x 94, MS Shell Dlg 8 pt)

| Control | Text | Rect |
| --- | --- | --- |
| label | `Fi&nd what:` | 4,9,48,8 |
| edit | | 54,7,114,12 |
| label | `Re&place with:` | 4,26,48,8 |
| edit | | 54,24,114,12 |
| check box, hidden | `Match &whole word only` | 4,46,104,12 |
| check box | `Match &case` | 4,62,59,12 |
| check box | `Wrap ar&ound` | 4,78,64,12 |
| button, default | `&Find Next` | 174,4,50,14 |
| button | `&Replace` | 174,21,50,14 |
| button | `Replace &All` | 174,38,50,14 |
| button | `Cancel` | 174,55,50,14 |
| button, hidden | `&Help` | 174,75,50,14 |

### Font (comdlg32 1567, 243 x 234, Segoe UI 9 pt)

Measured in Notepad's dialog: `Effects` is hidden, and so are `&Apply` and `&Help`; the font
shown by default is Consolas, Regular, 11.

| Control | Text | Rect |
| --- | --- | --- |
| label | `&Font:` | 7,7,98,9 |
| combo box with list | (font families) | 7,16,98,76 |
| label | `Font st&yle:` | 114,7,74,9 |
| combo box with list | (styles of the family) | 114,16,74,76 |
| label | `&Size:` | 198,7,36,9 |
| combo box with list | (sizes) | 198,16,36,76 |
| group box, hidden | `Effects` (Strikeout, Underline, Colour) | 7,97,98,76 |
| group box | `Sample` | 114,97,120,43 |
| sample text | `AaBbYyZz` | 116,106,117,33 |
| label | (a line about the font, as `This is an OpenType font...`; empty for Consolas) | 7,178,227,20 |
| label | `Sc&ript:` | 114,145,118,9 |
| combo box | (scripts of the font, as `Western`) | 114,155,120,30 |
| link button | `Show &more fonts` in the template; shown as the SysLink `<A>Show more fonts</A>`, no `&`, at 12,373, 397 x 17 px (`notepad-font.json`) | 7,199,74,14 |
| button, hidden | `&Help` | 43,215,45,14 |
| button, hidden | `&Apply` | 92,215,45,14 |
| button, default | `OK` | 141,215,45,14 |
| button | `Cancel` | 190,215,45,14 |

Its lists on the reference machine (the whole Font list: `notepad-font-families.json`):

| List | Measured |
| --- | --- |
| Font | 226 families, raster and Type 1 included, in the dialog's order |
| Size, for a TrueType or OpenType font | 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72 (a raster font lists its own sizes: Courier 4) |
| Font style, Consolas | Regular, Italic, Bold, Bold Italic |
| Font style, Arial | Narrow, Narrow Italic, Italic, Regular, Narrow Bold, Narrow Bold Italic, Bold, Bold Italic, Black, Black Oblique |
| Font style, Segoe UI | Light, Light Italic, Semilight, Semilight Italic, Regular, Italic, Semibold, Semibold Italic, Bold, Bold Italic, Black, Black Italic |
| Script, Consolas | Western, Greek, Turkish, Baltic, Central European, Cyrillic, Vietnamese |
| Script, Arial and Segoe UI | Western, Hebrew, Arabic, Greek, Turkish, Baltic, Central European, Cyrillic, Vietnamese |

A typed size: a whole number is taken, any whole number (0, -3, 1, 1638, 5000, 99999 tried): 1
to 5000 give that size (5000: 7,806 px a line); in Consolas, 0 gives a 19 px line, -3 a 4 px
line and 99999 a 16 px line. `7.5`, `10.5` and `abc` show a message box captioned `Font`,
`Size must be a number.`, information icon, `OK`, and the dialog stays open.

### Page Setup (notepad.exe 12, 356 x 196, MS Shell Dlg 8 pt)

Measured with the default printer's A4 paper: Notepad hides `&Printer...` and moves `OK` and
`Cancel` right, `OK` to where `Cancel` is in the template and `Cancel` to where `&Printer...` is
(`OK` at 366,283 px, `Cancel` at 447,283 px). For a user with no Page Setup settings it shows
the margins Left 20, Right 20, Top 25, Bottom 25 (millimetres) and the header and footer empty.

| Control | Text | Rect |
| --- | --- | --- |
| group box | `Paper` | 8,8,224,56 |
| label, combo box | `Si&ze:` (the printer's paper sizes) | 16,24,36,8 and 64,23,160,160 |
| label, combo box | `&Source:` (the printer's paper sources) | 16,45,36,8 and 64,42,160,160 |
| group box | `Orientation` | 8,69,64,56 |
| radio, radio | `P&ortrait`, `L&andscape` | 16,82,52,12 and 16,103,52,12 |
| group box | `Margins` (in millimetres or inches, as the Windows region says) | 80,69,152,56 |
| label, edit | `&Left:` | 88,85,32,8 and 120,82,28,12 |
| label, edit | `&Right:` | 164,85,32,8 and 196,82,28,12 |
| label, edit | `&Top:` | 88,104,32,8 and 120,103,28,12 |
| label, edit | `&Bottom:` | 164,104,32,8 and 196,103,28,12 |
| label, edit | `&Header:` | 8,135,29,8 and 56,134,174,12 |
| label, edit | `&Footer:` | 8,154,29,8 and 56,153,174,12 |
| link | `Input Values` (opens Microsoft's page on the header and footer codes) | 56,170,121,8 |
| button, default | `OK` (moved: see above) | 190,174,50,14 |
| button | `Cancel` (moved: see above) | 244,174,50,14 |
| button, hidden | `&Printer...` | 298,174,50,14 |
| group box | `Preview` (a drawing of the page, with its shadow) | 240,8,108,158 |

### Printing (notepad.exe 11, 200 x 64, MS Shell Dlg 8 pt), caption `Notepad`

| Control | Text | Rect |
| --- | --- | --- |
| label, centred | `Now Printing` | 0,8,200,8 |
| label, centred | (the file name) | 0,18,200,8 |
| label, centred | (the page) | 0,28,200,8 |
| button, default | `Cancel` | 84,44,32,14 |

### Encoding box of the Open and Save As dialogs (notepad.exe 15)

A label `&Encoding:` and a drop-down list, added to Windows' file dialogs: see "Open and Save
As".

### About (shell32 14352, 305 x 196, MS Shell Dlg 8 pt), caption `About %s`

Windows draws a banner above the template: it adds 72 px to the window's height and moves every
control of the template down by 72 px (the line at 10,7 DLU is at 15,83 px). The banner is the
dialog's own background, `#F0F0F0`; on it, Windows' logo in `#0077C8`: the flag at x 81 to 138,
y 12 to 69 (58 x 58 px), the wordmark `Windows 10` at x 156 to 393, y 22 to 59, in px of the
458 x 391 client area. Below it:

| Control | Text in Notepad | Rect |
| --- | --- | --- |
| line | | 10,7,285,1 |
| icon | the program's icon (hidden on the reference machine) | 7,17,21,20 |
| label | `Microsoft Windows` | 35,17,230,10 |
| label | `Version 22H2 (OS Build 19045.7943)` | 35,27,265,10 |
| label | `© Microsoft Corporation. All rights reserved.` | 35,37,240,10 |
| label | (empty) | 35,47,240,10 |
| label | the trademark paragraph | 35,57,240,40 |
| label | (empty) | 35,97,210,20 |
| link | `This product is licensed under the Microsoft Software Licence Terms to:` | 35,117,210,20 |
| labels | the user name, the organisation | 45,137,210,10 and 45,147,210,10 |
| button, default | `OK` | 250,176,50,14 |

### The save prompt

A Windows task dialog, caption `Notepad`, main instruction `Do you want to save changes to %1?`
(`%1` the full path, or `Untitled`), buttons `Save` (default), `Don't Save`, `Cancel`, no icon.
The buttons sit at the bottom right: `&Save` 72 x 23, `Do&n't Save` 92 x 23, `Cancel` 72 x 23,
6 px apart; a long path wraps the instruction onto a second line and makes the window 21 px
taller.

The client area is 350 px wide whatever the path. The instruction is in Segoe UI 12 pt (16 px),
`#003399`, at 10,10, in lines of 21 px at most 330 px wide; the buttons' text in Segoe UI 9 pt. With
n lines the client area is 81 + 21n px high and the buttons are at 49 + 21n; under the instruction
comes a line of `#DFDFDF`, 41 px above the bottom, and under it the strip of the buttons, `#F0F0F0`.

The instruction breaks at spaces only, a space that does not fit being dropped, one alone. A word
wider than 330 px, which starts a line, is drawn shortened, while UI Automation reads it whole:

- Of a word with a `\`, what follows the last one is kept, and as much of the start as fits before
  `...` and it: `C:\Users\User\AppData\Local\Temp\claude\s\522601452940\scratchpad\files\test.txt?`
  is drawn `C:\Users\User\AppData\Local\Temp\c...\test.txt?`.
- That is done only when more than 3 characters go. Otherwise, and when the word is still too wide,
  its end is cut and `...` put there: `...\nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn...`.

So a path of 200 characters without a space takes one line, the window 366 x 162 px, and one with
spaces takes as many as it needs: 203 characters, 6 lines, 366 x 246 px.

### Message boxes

Windows' message boxes, the text and the buttons in Segoe UI 8 pt (11 px, `WM_GETFONT`; corrected
2026-12-22, it read 9 pt), in lines of 13 px. Sizes in px; the sound is the one Windows plays for
the icon (not heard: the workstation was locked).

| Box | Icon | Buttons (default first) | Window, client | Text area |
| --- | --- | --- | --- | --- |
| String 2, short name (`nf.txt`) | warning | `&Yes`, `&No`, `Cancel` | 300 x 166, 284 x 127 | 62,23,192,41 |
| String 2, long path | warning | `&Yes`, `&No`, `Cancel` | 424 x 192, 408 x 153 | 62,23,318,67 (the path wraps inside the line) |
| String 6 (`zzz`) | information | `OK` | 196 x 159, 180 x 120 | 62,33,90,15 |
| String 8 | warning | `OK` | 424 x 192, 408 x 153 | 62,23,318,67 |
| String 26 | warning | `OK` | 424 x 179, 408 x 140 | 62,23,318,54 |
| String 27 | warning | `OK`, `Cancel` | 424 x 218, 408 x 179 | 62,23,318,93 |
| String 31, captioned `Notepad - Goto Line` | none | `OK` | 327 x 140, 311 x 101 | 11,23,270,15 |
| Sharing violation (Windows' text) | warning | `OK` | 427 x 159, 411 x 120 | 62,26,321,28 |
| `Size must be a number.`, captioned `Font` | information | `OK` | 228 x 159, 212 x 120 | 62,33,120,15 |
| String 7 | warning | `OK` | 418 x 166, 402 x 127 | 62,23,312,41 |

The rule behind them (2026-12-22). Windows adds the box up in pixels, then turns each number into
whole dialog units, 1.5 px across and 1.625 px down, and those back into pixels, each time to the
nearest:

- The text wraps at 319 px with an icon and 369 without: at spaces, a space that does not fit being
  dropped, one alone; a word wider than that is cut where the line ends. A last line break adds no
  line. Its width t is its widest line's, its height h 13 px a line.
- With b buttons, the client area is 42 px wider than the larger of the buttons, 83b - 8 px, and the
  text, t px, or t + 50 with an icon. H being the larger of h and the icon's 32 px, it is H + 88 px
  high.
- The icon is at 21,23, 32 x 32 px. The text starts at x 62 with an icon, 11 without, and at y 23, or
  as much further down as centres it on an icon higher than it. Its rectangle is as wide as the
  client area less 42 px, or 92 with an icon, and h high, each a dialog unit larger.
- The buttons are 75 x 23 px, 83 px apart, the last one 90 px from the client area's right edge, all
  H + 55 px from its top. Their strip is the client area's last 42 px, `#F0F0F0`, with no line above
  it. A button's face is drawn 1 px inside its rectangle, as the save prompt's are.

## Settings

Notepad keeps its settings in `HKEY_CURRENT_USER\Software\Microsoft\Notepad`. The value names
in `notepad.exe`: `lfEscapement`, `lfOrientation`, `lfWeight`, `lfItalic`, `lfUnderline`,
`lfStrikeOut`, `lfCharSet`, `lfOutPrecision`, `lfClipPrecision`, `lfQuality`,
`lfPitchAndFamily`, `lfFaceName`, `iPointSize`, `fWrap`, `StatusBar`, `szHeader`, `szTrailer`,
`iMarginTop`, `iMarginBottom`, `iMarginLeft`, `iMarginRight`, `iWindowPosX`, `iWindowPosY`,
`iWindowPosDX`, `iWindowPosDY`, `fReverse`, `fWrapAround`, `fMatchCase`, `searchString`,
`replaceString`, `iDefaultEncoding`, `fSaveWindowPositions`, `fWindowsOnlyEOL`,
`fPasteOriginalEOL`. On the owner's machine the key held 13 of them, with no font: the font is
the default.

| Setting | Default |
| --- | --- |
| Font | Consolas, Regular, 11 pt (measured) |
| Word Wrap | off (`fWrap` 0) |
| Status Bar | shown (release notes of 1809) |
| Zoom | 100 %, not saved |
| Page setup | margins 20, 20, 25, 25 mm (left, right, top, bottom); header and footer empty (measured: the owner's key holds none of these) |

Changing Word Wrap or the status bar wrote nothing to the key while Notepad ran. What it writes
when it closes was not measured (Notepad was killed; see "To measure").

## Reference screenshots

`PrintWindow` captures at 100 %, kept out of git (they show Microsoft's program and, for the file
dialogs, the owner's folders) in `tests/testdata/large/notepad-reference/`, each listed in
`tests/testdata/manifest.json` with its hash: the main window empty and with the test text, with
each menu open (`main-menu-<menu>.png` with `menu-<menu>.png`), the context menu in three states,
each dialog and message box of the fixtures, the selection with and without the focus, the
status bar at 800 to 200 px wide, the scroll bars, Word Wrap, a tab in Arial 11, the zoom at
10 %, and strings 54 and 55 in the status bar.

## Where Notepad appears in Explorer

Read-only scan of `HKEY_CLASSES_ROOT` on the owner's machine.

| Where | Verb | Command |
| --- | --- | --- |
| `SystemFileAssociations\text` (every extension whose `PerceivedType` is `text`) | `edit`, `open` | `%SystemRoot%\system32\NOTEPAD.EXE %1` |
| `SystemFileAssociations\text\OpenWithList` | Open with | `Notepad.exe` (beside `WordPad.exe`) |
| `txtfile` (`.txt`) | `open` (the default), `print`, `printto` | `NOTEPAD.EXE %1`, `/p %1`, `/pt "%1" "%2" "%3" "%4"` |
| `inifile` (`.ini`), `inffile` (`.inf`) | `open`, `print` | `NOTEPAD.EXE %1`, `/p %1` |
| `batfile` (`.bat`), `cmdfile` (`.cmd`), `regfile` (`.reg`) | `edit`, `print` | `NOTEPAD.EXE %1`, `/p %1` |
| `VBSFile` (`.vbs`), `VBEFile` (`.vbe`), `JSFile` (`.js`), `JSEFile` (`.jse`), `WSFFile` (`.wsf`) | `Edit`, `Print` | `Notepad.exe %1`, `/p %1` |
| `Microsoft.PowerShellScript.1` (`.ps1`), `...Module.1` (`.psm1`), `...Data.1` (`.psd1`) | `Open` | `notepad.exe "%1"` |
| `Windows.XamlDocument` (`.xaml`), `scriptletfile` (`.sct`, `.wsc`) | `edit`, `Open` | `notepad.exe "%1"` |

Which file type each extension of R-068 belongs to, and whether its `PerceivedType` is `text`:

| Extensions | File type (ProgID) | `PerceivedType` |
| --- | --- | --- |
| `.txt` | `txtfile` | `text` |
| `.log` | `txtfile` (so Notepad opens it, though it is not `text`) | none |
| `.ini` | `inifile` | `text` |
| `.js` | `JSFile` | `text` |
| `.inf`, `.bat`, `.cmd`, `.reg` | `inffile`, `batfile`, `cmdfile`, `regfile` | none |
| `.ps1`, `.psm1`, `.psd1` | `Microsoft.PowerShellScript.1`, `...Module.1`, `...Data.1` | none |
| `.vbs`, `.vbe`, `.jse`, `.wsf` | `VBSFile`, `VBEFile`, `JSEFile`, `WSFFile` | none |
| `.xaml`, `.sct`, `.wsc` | `Windows.XamlDocument`, `scriptletfile`, `scriptletfile` | none |

A verb under a file type disappears from the menu when the user makes another program the
type's default; a verb under `SystemFileAssociations\<extension>` or
`SystemFileAssociations\text` stays. `.txt` and `.ini` are both `text` and listed by extension,
so one item registered in both places must carry the same verb name to show once. (How Windows
builds the menu, not measured here: the installer's stage confirms it in the test machine.)

Extensions with `PerceivedType` `text` on that machine include `.txt`, `.ini`, `.xml`, `.css`,
`.csv`, `.js`, `.cs`, `.c`, `.cpp`, `.h`, `.html`, `.sql`, `.gitignore` and about 90 more; `.log`,
`.bat`, `.cmd`, `.reg`, `.ps1` and `.inf` are not among them. Other programs change this list.

## To measure

Facts Notepad Dark needs and this file does not hold yet; the stage named measures each before
it builds it, and adds it above.

- Stage 18, printing (a printer): the header and footer codes and what each prints; the
  address `Input Values` opens (`notepad.exe` holds two links, `https://go.microsoft.com/fwlink/?LinkId=834783`
  and `https://go.microsoft.com/fwlink/p/?linkid=838060`, one of them View Help's); which
  printing error shows which of strings 11, 12, 25 and 28; what `/p` and `/pt` show and do.
- Stage 22, Explorer (the virtual machine): how Explorer builds the context menu from the verbs
  above.
- For the owner, at the screen (they need real input or closing Notepad):
  - What Notepad saves when it closes maximised or minimised, and its saved place (R-051),
    stage 10: this writes the owner's Notepad settings, so only the owner decides to do it.
    Note `iWindowPosX`, `iWindowPosY`, `iWindowPosDX`, `iWindowPosDY` under
    `HKCU\Software\Microsoft\Notepad`; open Notepad, maximise it, close it, read the four values;
    open it again (it opens maximised or not), restore it, minimise it from the taskbar, close it
    from the taskbar's window menu, and read them again.
  - F3 with no saved search text (R-036), stage 13: this empties `searchString` under the same
    key, which writes the owner's Notepad settings. Note whether F3 in a new window opens Find
    or does nothing.
  - Time/Date's time (R-039), built in stage 07 on en-GB, whose short time is its long time
    without seconds: this changes the owner's region settings. Set Short time to `HH:mm` and
    Long time to `h:mm:ss tt`, note what F5 types in Notepad, and set them back.
  - Keys stage 07 takes as doing nothing (R-010), which need real input: in a text with the
    caret mid-line, Ctrl+Tab, Ctrl+Shift+Tab and Ctrl+Alt with each arrow; note what moves or
    is typed. No layout loaded on 2026-12-22 (en-US, en-GB, Romanian) makes Ctrl+Tab a
    character.
  - The tilted wheel under another setting (R-010): this changes the owner's mouse settings.
    Set the characters a tilt scrolls to 1, tilt over Notepad's text once, note the scroll, and
    set it back to 3.
- Stage 13, Find and Replace: what Find Next, Find Previous, Replace and Replace All do with a
  search text the comparison ignores whole, as a lone soft hyphen (U+00AD).
- Stage 16, the Font dialog: the largest typed size Notepad draws as typed (5000 drew a 7,806 px
  line, 99999 a 16 px line), and what the text area draws when the zoom brings a size under
  1 px (1 pt at 10 %).
- Not provoked on 2026-12-18 nor on 2026-12-22, for the stage that builds the case: strings 1 and 14
  (no file error tried shows them), string 13, what a full disk shows (no small volume at hand; a
  write that fails for another reason: "Saving and opening errors") and string 15 (stage 14 or 15,
  with a file large enough).
