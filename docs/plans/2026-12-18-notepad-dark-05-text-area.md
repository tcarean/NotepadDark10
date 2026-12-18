# 2026-12-18 Notepad Dark, stage 05: the text area

Branch: `feature/Build-the-text-area`. Needs: 04. Closes: R-040, R-041; builds toward R-006,
R-010, R-042 and R-054.
Read first: R-006, R-040, R-041, R-042; `docs/design/text-model.md`, `docs/design/editing.md`,
`docs/design/ui-tests.md`; in `docs/notepad-reference.md`, "Accelerators" (the text area's keys)
and what stage 01 wrote on the text area (facts 3, 4, 8 and 10).

## Goal

The window shows a text area that draws a document, with a caret and a selection, scrolls it,
and edits it with the keyboard and the mouse, as Notepad's does with Word Wrap off. Lines of
any length open, but a line over 4,096 characters is only drawn from its start until stage 06.

## Measure first

Three feasibility tests, in a scratch WPF program, each kept afterwards as a test (step 2):

1. **Notepad's metrics.** `TextFormatter` in display mode, with the font size rounded to whole
   device pixels as GDI rounds it (`round(points * dpi / 72)`), gives for Consolas 11 at 96 DPI
   an advance of 8 px and the line height stage 01 measured. Try also Lucida Console 10 and
   Courier New 10 against GDI's `GetTextMetrics` and `GetCharWidth32`. A font whose advance or
   line height differs from GDI's by a pixel is reported, with the size where it happens.
2. **Advances add up.** With kerning, ligatures and contextual forms turned off in the run's
   typography properties, the width `TextFormatter` gives a run of "simple" characters equals
   the sum of the advances it gives each character alone. Test 1,000 seeded random strings in
   Consolas, Courier New, Arial, Segoe UI, Times New Roman and Calibri, over Basic Latin,
   Latin-1, Greek and Cyrillic. Stage 06 and stage 14 rest on this. A font for which it fails
   is treated as having no simple characters (everything measured by `TextFormatter`); if it
   fails for Consolas, stop and report: the layout below needs another way.
3. **Speed.** Formatting and drawing 60 rows of 200 characters takes under 5 ms, and a typed
   character reaches the screen in one layout pass.

Also, in Notepad: by how many pixels the view jumps when the caret passes the right edge, and
back at the left; how far Page Down moves; where the view ends after Ctrl+End. Add them to the
reference.

## Design

Core, `NotepadDark10.Core.Layout`:

- `ITextMeasurer`, implemented by the App for one font, size, zoom and DPI: `LineHeight`,
  `AverageCharWidth`, `TabStopWidth` (8 average widths, or what stage 01 measured), all in
  device pixels; `TryGetSimpleAdvance(char, out int)`; `MeasureComplex(run, leadingEdges, out
  width)`, which gives the x of the caret stop before each code unit of a run that is not
  simple.
- `CharClass.IsSimple(char)`: true for the ranges where one code unit is one glyph that
  neither combines nor reorders: printable Basic Latin and Latin-1, Latin Extended-A and B,
  Greek, Cyrillic, common punctuation and symbols, box drawing, kana, CJK ideographs and
  full-width forms. Everything else is complex, surrogates and combining marks included. Wrong
  in the cautious direction costs speed, never position.
- `RowLayout`: the layout of one row: its text, its segments (simple run, complex run, tab) and
  the x after every code unit. `XOf(index)`, `IndexAt(x)` (the nearer caret stop), `Width`.
  A tab ends at the next multiple of `TabStopWidth` from the row's origin (R-041).
- `EditorView` (UI thread): what is on screen. The viewport's size; the top row as a line start
  offset with its line number when known; the horizontal offset; a cache of `RowLayout`s for
  the visible rows, dropped by `Editor.Changed`. It gives the App the visible rows, the caret's
  rectangle and the selection's rectangles, and takes: `HitTest(x, y)`, `MoveUp`, `MoveDown`,
  `PageUp`, `PageDown` (each with `extend`, keeping the x the column started from),
  `ScrollLines`, `ScrollPages`, `ScrollTo`, `EnsureCaretVisible` (with the jumps measured
  above). The two scroll bars' value, page and maximum: vertical in lines once the scan knows
  the count, by position in the file until then; horizontal as stage 01 measured Notepad's.

App:

- `WpfTextMeasurer`: builds the advance of a simple character by formatting it once and
  caching it per font; complex runs go through `TextFormatter` each time, cached per row.
- `TextArea : FrameworkElement`: draws the background, the selection's rectangles and each
  visible row with `TextLine.Draw` at the x and y Core gives, selected text in the selection's
  text colour; the caret is a separate visual that blinks at Windows' rate and hides without
  the focus; the selection takes the unfocused colour without it. It converts device pixels to
  WPF units with the DPI of its source, and rebuilds the measurer when the font, the zoom or
  the DPI changes.
- Keys (`OnKeyDown`), by virtual key so that the layout does not matter: the arrows, Home, End,
  Page Up, Page Down, alone, with Ctrl, with Shift; Backspace, Delete, Ctrl+Backspace, Enter,
  Tab; Shift+Delete, Ctrl+Insert, Shift+Insert. Text (`OnTextInput`) goes to
  `Editor.TypeText`, control characters dropped: dead keys, AltGr and Alt+numpad arrive there
  already composed (R-042).
- Mouse: a click places the caret, Shift+click extends, a drag selects and scrolls past the
  edges on a timer, a double click selects a word (R-040); the wheel scrolls by Windows' line
  count; the I-beam cursor.
- `TextAreaHost`: the text area with its two scroll bars and the corner, bound to `EditorView`.
- `WpfClipboard` implements `IClipboard`.
- `Themes/ThemeKeys` and `Themes/Palettes/Light.xaml`: the first keys (text area background
  and text, selection, unfocused selection, selected text, caret), from Windows' system
  colours. Every colour the control draws is named by `DynamicResource`. A test in
  `NotepadDark10.Tests` reads the App's `.xaml` and `.cs` files and fails on a colour literal,
  `Colors.`, `Brushes.` or `SystemColors.` outside `Themes/Palettes/`.
- `MainWindow` hosts a `TextAreaHost` on an empty `Untitled` document.

## Steps

1. Core tests first, red, with a fake measurer of fixed widths: `RowLayout` (R-041's example:
   `b` after `a` and a tab starts at 8 cells; tabs after 7, 8 and 9 characters), `IndexAt` at
   half a cell; `EditorView`: Up and Down across lines of different lengths keep the column's
   x, Page Up and Page Down, `EnsureCaretVisible` in both directions, `HitTest` past the end
   of a line and below the last line, the scroll values before and after the scan completes;
   R-040's example as `R040_` on `Editor` with `EditorView`.
2. In-process UI tests, red: the three feasibility tests; `TextArea` rendered to a bitmap:
   background, selection and caret where Core says, in the palette's colours; each key and
   mouse action above raised as a WPF event and checked on the `Editor`; text input with a
   dead-key composition and with a control character.
3. The code: Core's layout, then the App's control, clipboard, palette and keys.
4. A `Category=Desktop` test: start the program, type `alpha beta`, Enter, `gamma` with
   `SendInput`, select `beta` with Shift+Ctrl+Left, cut, paste at the end; read the text back
   through the clipboard after Ctrl+A, Ctrl+C.
5. `docs/design/text-area.md` with its row: who owns what between `Editor`, `EditorView` and
   `TextArea`; simple and complex runs; the pixel rule; the feasibility figures with their date.

## Verification

- The gate green, the in-process UI tests under 20 s in all; the red runs pasted.
- `Category=Desktop` green, pasted.
- By hand, in `dotnet run --project src/NotepadDark10.App`: beside Notepad with the same text
  in Consolas 11, the characters stand at the same x and the rows at the same y; say what
  differs. Type with the Romanian (Standard) layout if it is installed: `ș` (R-042's example).
- R-040 and R-041 set to `implemented`.

## What deviated

(filled at wrap-up)
