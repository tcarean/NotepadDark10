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
selection).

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
| 18, 19 | `&f`, `Page &p` (the default page header and footer) |
| 20, 21 | `Text Documents (*.txt)`, `All Files ` (the file type filters) |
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
| 54, 55 | ` Found next from the bottom`, ` Found next from the top` (where Notepad shows them: to measure) |
| 56 | ` %d%%` (the zoom in the status bar, as ` 100%`) |
| 469, 470 | `Text Document`, `New Text Document` |
| 3001-3003 | `Do you want to save changes to %1?`, `&Save`, `Do&n't Save` (the save prompt; the third button is Cancel) |

## Dialogs

Sizes are in dialog units (DLU), as the templates give them: `x,y,w,h`. At 96 DPI a DLU is a
quarter of the font's average character width across and an eighth of its height down: for
MS Shell Dlg 8 pt, 1 DLU = 1.5 px across and 1.625 px down; for Segoe UI 9 pt, 1.75 px and
1.875 px. Check: the Font dialog, 243 x 234 DLU in Segoe UI 9 pt, measured 441 x 478 px with its
frame and caption.

The templates in MS Shell Dlg do not ask for the shell font (`DS_FIXEDSYS`), so Windows draws
them in the face `FontSubstitutes` gives for `MS Shell Dlg`: Microsoft Sans Serif on the
reference machine (`MS Shell Dlg 2` is Tahoma there). A screenshot confirms it (To measure).

### Go To Line (notepad.exe, 166 x 60, MS Shell Dlg 8 pt)

| Control | Text | Rect |
| --- | --- | --- |
| label | `&Line number:` | 7,7,115,8 |
| edit, digits only | (the current line) | 7,18,151,14 |
| button, default | `Go To` | 55,39,50,14 |
| button | `Cancel` | 109,39,50,14 |

### Find (comdlg32 1540, 236 x 74, MS Shell Dlg 8 pt)

Notepad hides `Match &whole word only` and `&Help`; whether the rows below move up when it does
is to measure, from a screenshot.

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
| label | (a line about the font, as `This is an OpenType font...`) | 7,178,227,20 |
| label | `Sc&ript:` | 114,145,118,9 |
| combo box | (scripts of the font, as `Western`) | 114,155,120,30 |
| link button | `Show &more fonts` | 7,199,74,14 |
| button, hidden | `&Help` | 43,215,45,14 |
| button, hidden | `&Apply` | 92,215,45,14 |
| button, default | `OK` | 141,215,45,14 |
| button | `Cancel` | 190,215,45,14 |

### Page Setup (notepad.exe 12, 356 x 196, MS Shell Dlg 8 pt)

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
| button, default | `OK` | 190,174,50,14 |
| button | `Cancel` | 244,174,50,14 |
| button | `&Printer...` | 298,174,50,14 |
| group box | `Preview` (a drawing of the page, with its shadow) | 240,8,108,158 |

### Printing (notepad.exe 11, 200 x 64, MS Shell Dlg 8 pt), caption `Notepad`

| Control | Text | Rect |
| --- | --- | --- |
| label, centred | `Now Printing` | 0,8,200,8 |
| label, centred | (the file name) | 0,18,200,8 |
| label, centred | (the page) | 0,28,200,8 |
| button, default | `Cancel` | 84,44,32,14 |

### Encoding box of the Open and Save As dialogs (notepad.exe 15)

A label `&Encoding:` and a drop-down list, added to Windows' file dialogs. Open lists
`Auto-Detect`, `ANSI`, `UTF-16 LE`, `UTF-16 BE`, `UTF-8`, `UTF-8 with BOM`; Save As lists the
same without `Auto-Detect` (to confirm by screenshot).

### About (shell32 14352, 305 x 196, MS Shell Dlg 8 pt), caption `About %s`

Windows draws a banner with the Windows 10 logo above the template. Below it:

| Control | Text in Notepad | Rect |
| --- | --- | --- |
| line | | 10,7,285,1 |
| icon | the program's icon | 7,17,21,20 |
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
(`%1` the full path, or `Untitled`), buttons `Save`, `Don't Save`, `Cancel`.

### The text area's context menu (user32 menu 1)

`&Undo` · ----- · `Cu&t` · `&Copy` · `&Paste` · `&Delete` · ----- · `Select &All` · ----- ·
`&Right to left Reading order` · `&Show Unicode control characters` ·
`&Insert Unicode control character` ▸ (17 marks: LRM, RLM, ZWJ, ZWNJ, LRE, RLE, LRO, RLO, PDF,
NADS, NODS, ASS, ISS, AAFS, IAFS, RS, US). Windows adds `Open IME` and `Reconversion` when an
input method is installed; whether Notepad adds `Search with Bing...` here is to measure.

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

Facts Notepad Dark needs and this file does not hold yet; the plan measures each before the
stage that builds it, and adds it above.

- The zoom range and step (Ctrl+Plus and Ctrl+Minus from 100 %), and whether Ctrl+mouse wheel
  zooms by the same step. A script reading Notepad's status bar from another process was
  blocked by Windows Defender on 2026-12-18; a screenshot of the status bar is the other way.
- The status bar: its parts' widths and what the first part shows (strings 54 and 55).
- How Find and Replace look with `Match whole word only` hidden; what Replace All does with the
  caret and with Wrap around; whether Find prefills the selection, and its limit.
- How Notepad detects encodings without a byte order mark, and line ends in a file that mixes
  them; what Enter inserts there.
- The command line: a name without an extension, a quoted and an unquoted path with spaces,
  `/p` and `/pt`.
- The time and date format of Time/Date (the example of R-039 assumes the short time, a space,
  the short date).
- Where Search with Bing sends the text (the address and its parameters).
- What Notepad saves when the window is closed maximised or minimised, and where a new window
  opens with New Window.
- Screenshots of the main window and of each dialog at 100 % scaling, the reference for R-006,
  and the face the dialogs are drawn in (Microsoft Sans Serif expected, see "Dialogs").
- With Word Wrap on, whether `Ln` and `Col` count rows on screen or lines of the file (R-043).
- The text area's context menu: which items Notepad greys and when (Select All with the whole
  text selected), and whether it holds `Search with Bing...` (R-012).
- Tab stops in a proportional font (R-041).
- The Font dialog: the sizes it lists, and the smallest and largest it accepts typed (R-044).
- Page Setup: the header and footer codes and what each prints, the default margins in
  millimetres, and the address `Input Values` opens (R-048, R-071).
- What each answer to string 2 does: Yes, No and Cancel, from the command line (R-023).
- Which printing error shows which of strings 11, 12, 25 and 28 (R-049).
- The Encoding list of Save As, `Auto-Detect` expected absent (R-025).
- Go To Line with 0 and with an empty box (R-038).
- For every message box Notepad shows: its icon, its buttons and its default button (R-006,
  R-015).
- The About window's banner: its size, and the size and colour of the text in it (R-047).
