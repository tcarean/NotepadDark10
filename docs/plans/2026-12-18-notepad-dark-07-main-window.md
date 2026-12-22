# 2026-12-18 Notepad Dark, stage 07: the main window

Branch: `feature/Build-the-main-window`. Needs: 06. Closes: R-009, R-012, R-032, R-033, R-034,
R-039, R-045, R-075 (a draft the owner decides first); builds toward R-003, R-006, R-008,
R-010, R-011, R-046 and R-071.
Read first: those rows; in `docs/notepad-reference.md`: "Menus", "Accelerators", "Enabled and
checked", "Strings", "The text area's context menu", and stage 01's facts on the status bar,
zoom, Time/Date, the context menu, Search with Bing and the colours of Light;
`docs/design/editing.md`, `docs/design/text-area.md`.

## Goal

The window has Notepad's menu bar, context menu, accelerators and status bar, and everything
on the Edit and View menus that needs no dialog works. What the window does is decided in Core
by `WindowModel`, which tests drive without a window.

## Measure first

Nothing new in Notepad: stage 01 holds the facts. Check before building that the fixture
`notepad-main-window.json` has the rectangle of every menu bar item, of every item of each open
menu and of every status bar part; measure again what is missing.

## Design

Core, `NotepadDark10.Core.Shell`:

- `Strings`: every text of the reference's Strings table and menus, the program's name in
  place of "Notepad" (R-003), each member's comment naming its string ID.
- `CommandId`: one value per menu item and accelerator of the reference, and `About`.
- `MenuDefinition.MenuBar`: File, Edit, Format, View and Help as data: text with its access
  key, shortcut text, command, separators, the Zoom submenu. Help holds `About` alone (R-009).
  The Options menu joins in stage 11. `MenuDefinition.TextAreaContextMenu`: the six items of
  R-012, with `Search with Bing...` if stage 01 found it there.
- `Accelerators`: (virtual key, Ctrl, Shift, Alt) to command, from the reference's table, F1
  left out. Virtual keys, so the keyboard layout does not matter (R-010).
- `WindowServices`: the interfaces the model reaches the outside through. This stage declares
  and uses `IClipboard` (stage 04's), `IShell` (`OpenUrl`, `StartNewWindow`) and `IClock`; the
  others come with their stages.
- `WindowModel` (UI thread): owns the `Editor` and the `EditorView`.
  - `CanExecute(command)` and `IsChecked(command)`: the table "Enabled and checked" (R-011),
    with the context menu's own rules from stage 01. Paste asks the clipboard when asked.
  - `Execute(command)`: built here: Undo, Cut, Copy, Paste, Delete, Select All, Time/Date,
    Search with Bing, Zoom In, Zoom Out, Restore Default Zoom, Status Bar, Exit (closes; the
    save prompt comes in stage 08). A command whose stage has not come does nothing.
  - `Title` (`TitleFormatter`); `StatusBar`: the four texts of strings 37, 56, 51 to 53 and
    the encoding's name; `Ln ?` while the line is not known (R-053); `Col` is the count of
    UTF-16 code units from the line's start, plus one.
  - Zoom: the steps and the ends stage 01 measured; it changes the measurer's size and the
    status bar, never the font setting (R-045).
  - Time/Date: `TimeDateFormatter.Format(now, culture)` in the format stage 01 measured,
    typed in place of the selection (R-039).
  - Search with Bing: the address stage 01 read, the selection escaped with
    `Uri.EscapeDataString`; it and the address of stage 18 are the only ones in the sources.
  - `Changed`, raised once per action, for the view to read the title, the status bar and the
    states again.

App:

- `MainWindow`: builds its `Menu` and the text area's `ContextMenu` from the definitions; asks
  `CanExecute` and `IsChecked` when a menu opens; `PreviewKeyDown` looks the key up in
  `Accelerators` before the text area sees it. Shift+F10 and the Menu key open the context menu
  at the caret. F1 is swallowed.
- `StatusStrip`: the parts in the widths stage 01 measured, their dividers and the size grip.
- Control templates, in `Themes/Controls/`, by theme keys only: `Menu`, `MenuItem` (top level,
  popup item with its mark column, shortcut column and submenu arrow), `Separator`,
  `ContextMenu`, `ScrollBar` (track, thumb, arrows; idle, under the mouse, dragged, disabled)
  and `ResizeGrip`. Their sizes come from the fixture, their Light colours from stage 01's
  fact 7, added to `Themes/Palettes/Light.xaml` under new keys.
- `ShellService` implements `IShell` (`Process.Start` with `UseShellExecute` for an address;
  the program's own path for a new window); `SystemClock` implements `IClock`.

## Steps

1. Core tests first, red, on `WindowModel` with fake services:
   `R008_` each menu of the reference, item by item (R-008's example: Edit holds 13 items in 4
   groups, the 7th `&Find...` with `Ctrl+F`); `R009_` Help holds one item, F1 maps to nothing;
   `R010_` every row of the accelerator table reaches its command; `R011_` the whole "Enabled
   and checked" table, with R-011's three examples; `R012_` the context menu and its states
   (`R075_` its input method items left out, if the owner accepts R-075);
   `R032_`, `R033_` through commands; `R034_` the address for `weather Cluj`, and nothing
   opened without a selection; `R039_` 18 December 2026, 14:05, en-GB; `R045_` every zoom step
   up and down, Ctrl+0, a new model at 100 %; `R046_` the four parts for R-046's example and
   for an LF and a UTF-16 document; `R071_` the Core and App assemblies reference no assembly
   of `System.Net` beyond what `Uri` needs, and the sources hold no `http` literal but the
   allowed addresses and the licence notice.
2. In-process UI tests, red: the menu built from the definition shows each text, access key
   and shortcut; a key event for each accelerator reaches the model; the templates use no
   colour outside the palette (stage 05's scan covers them).
3. The code.
4. `Category=Desktop`: `R006_TheMainWindowMatchesNotepad`: the program at the fixture's window
   size, each menu bar item, each item of each open menu, each status bar part and the text
   area within 2 px of `notepad-main-window.json`. A second test types, cuts and pastes
   through the Edit menu with access keys (Alt+E, T).
5. `docs/design/window-model.md` with its row: commands, states, who raises `Changed`, how the
   view stays thin. `docs/design/text-area.md` if the host changed.
6. `README.md`: what the program can do so far. `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted.
- `Category=Desktop` green, pasted; the differences `R006_` found and how each was settled.
- By hand, beside Notepad at the same size, Light: the menu bar, each open menu, the context
  menu and the status bar look the same; list what does not.
- The eight requirements set to `implemented` (seven if the owner drops R-075).

## What deviated

- **Measure first** (2026-12-22). The fixtures held every rectangle the stage needs. The one fact
  to measure, the escaping of the Search with Bing address (R-034), was measured on
  `System32\notepad.exe` run in a job object by a scratch program, which suspended the browser
  process Notepad started, read its command line and ended it, so that no page opened: Notepad
  cuts the selection to 127 UTF-16 code units, then takes spaces, tabs, CR and LF off both ends,
  then escapes every UTF-8 byte but those of letters, digits and `-._~` (`weather%20Cluj`). That
  is more than the plan's `Uri.EscapeDataString` of the selection: R-034's row now says it, the
  reference holds the cases, and `BingSearch` writes the escapes itself, as a pair cut at 127
  gives `%EF%BF%BD` in Notepad. The menus' geometry was derived from the fixtures and the texts'
  widths in GDI (a menu is 84 px wider than its longest text and shortcut together), and three
  Light colours the screenshots show differently from stage 01's table were added to the
  reference: the menus' gutter `#F0F0F0`, the highlight `#90C8F6` over it, and the check mark's
  22 px square `#90C8F6`.
- **Red runs.** Core's tests ran red against stubs first: 117 of 122 failed, the other five
  asserting what an empty menu definition holds not. The App was built before its in-process
  tests, to bring its pixels to Notepad's in turns; those tests were then checked to fail with the
  window's handlers for keys and the model's changes unhooked: 4 of 9 failed, the others checking
  the menus' structure and the assemblies' references.
- **Beside Notepad, by hand and by pixel.** The window at 800 x 600 px at 100,100, read from the
  screen, differs from `main-empty.png` in no pixel of the menu bar, the text area, the scroll
  bars or the status bar; the menus File, Format and Zoom in no pixel, View in one of the check
  mark, Edit in its states (an empty text, text on the clipboard) and in which item a menu opened
  from the keyboard highlights. What still differs is in `docs/design/window-model.md`, "Where it
  differs from Notepad": that highlight and Notepad's arrow keys stopping on grey items (stage
  20), and the menus' drop shadow.
- **`Category=Desktop`, 7 green** (2026-12-22): `R006_TheMainWindowMatchesNotepad` (every menu
  bar item, every item of every open menu, Help's first item without its width, every status bar
  part and the text area within 2 px; the context menu's items from the click),
  `R033_TheEditMenu_CutsAndPastes_ByItsAccessKeys` (Alt+E, T and Alt+E, P),
  `R012_ShiftF10AndTheMenuKey_OpenTheContextMenu`, `R045_CtrlWithTheWheel_Zooms`, and stage 05's
  three. What the runs found: the menu bar put the text area 20 px lower, so `DesktopInput` reads
  the text's corner through UI Automation, or stage 05's drag would have pressed on the menu bar;
  WPF reads the keys held when it takes a turn of the wheel, so `DesktopInput.Wheel` sends them
  before it; another program's window stands over part of the owner's screen, where a turn of the
  wheel went, so `DesktopInput` refuses a mouse action where the program's window is not on top,
  and the window is placed where the fixtures put Notepad's.
- **Additions to the design.** WPF turns its menu placements right-aligned when Windows drops
  menus to the left of the hand, as on the reference machine, where Notepad's menu bar menus do
  not: `MenuPlacement` places them by hand. The window takes the accelerators before the text area
  sees a key, and the text area keeps its own Ctrl+A, C, V, X and Z of stage 05, never reached in
  the window, so that its tests and a text area hosted alone keep them. A template's part the
  mouse must hit is filled with the palette key `HitArea`, transparent, since the colour scan
  counts `Transparent` as a colour. New Window starts the program again already (`IShell`), with
  an `R021_` test; R-021 closes in stage 09. The text area and the status bar are named for UI
  Automation as Notepad's are (`Text Editor`, `Status Bar`, `StatusBar.Pane0` to `4`).
- **R-075.** The owner's answer came after the first commit (2026-12-22): leave the input method
  items out, as recommended. R-075 is `implemented`, and ADR 0054 lists the departure; WPF's menus
  get no such items from Windows, and `R075_` checks the definition.
- **First review** (2026-12-22). The context menu after Shift+F10 or the Menu key did not stand at
  the caret, as the plan said: WPF sets the menu's own placement after the event. Measured then,
  Notepad's opens with its top-right corner on the edit control's centre, wherever the caret is
  (the reference, "Where a menu opens"), and above it near the work area's bottom; the window
  places it so through the owner's `ContextMenuService` values, at a point (`RelativePoint`,
  which WPF turns above the point as Windows does), and the desktop `R012_` checks both places.
  A right-click while that menu is open reopens it before WPF lets go of its owner, so the window
  coerces the menu's placement again itself; `R012_` checks the reopening at the click. `R012_`
  failed first with each of these left out: with `Relative`, the low window's menu stood over
  the centre (888 to 1040 against 950); without the coercion, the reopened menu stood 392 by
  259 px off the click. `Category=Desktop` then ran 7 green, the typing tests once the clipboard
  held text copied in Notepad.
  Search with Bing read 126 code units where a pair crosses the 127th, and `ShellService` let a
  failure to start the browser or the program end the program: both fixed, each after a test
  that failed. Left open: Time/Date takes the region's formats and the time zone as .NET read
  them first, so a change of either while the program runs is not followed, as Notepad follows
  it; and a failure to start the browser or the program now says nothing, where what Notepad
  shows was not measured.
- **Second review** (2026-12-22). Ctrl+Tab and Ctrl+Shift+Tab, which the text area leaves, moved
  the keyboard to the menu bar, whose letters then ran its commands; no keyboard layout here
  makes them a character, so that they should do nothing in Notepad, and the window now takes
  them. Ctrl+Alt with Up or Down (AltGr on many layouts) moved it there too, and the text
  area's host now keeps WPF's arrow navigation inside it. Stage 05's row gave this stage the
  tilted wheel, which it had not built: the window now scrolls the text across on
  `WM_MOUSEHWHEEL`, by Windows' characters a notch. A region pattern of one letter (Short time
  `H`) threw in Time/Date, which .NET read as a standard format; it is now that letter's field,
  as Windows reads it. Each was fixed after an in-process test that failed, the tilt's in
  `TextArea.Tilt`; the window's part of it is the desktop `R010_TiltingTheWheel_ScrollsAcross`,
  green alone once the owner clicked the program's window to the front, as Windows' foreground
  lock kept the session's there after the owner typed; it was not run red. The menus' drop
  shadow goes to stage 19, beside a menu that has no room below or right of its item and slides
  over it, where Windows' turns above or left. Left open, in the reference's "To measure" for
  the owner: Ctrl+Tab and Ctrl+Alt with the arrows in Notepad; the tilt under another setting;
  and whether Time/Date takes the short time or the long time without seconds, the same in
  en-GB.
- **Not closed here.** R-011's Go To greyed by Word Wrap waits for stage 14, which can turn it
  on. The context menu greys Select All in an empty text too, by Windows' edit control's rule,
  not measured in Notepad.
