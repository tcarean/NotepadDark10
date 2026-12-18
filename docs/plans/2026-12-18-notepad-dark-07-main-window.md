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

(filled at wrap-up)
