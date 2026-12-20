# The text area

**Covers:** `src/NotepadDark10.Core/Layout/`, `src/NotepadDark10.App/Controls/`,
`src/NotepadDark10.App/Interop/Gdi32.cs`, `src/NotepadDark10.App/Services/WpfClipboard.cs` and
`src/NotepadDark10.App/Themes/`.

What shows a text and takes the keys and the mouse. Stage 05 of the plan built it, with Word Wrap
off, on the editing model (`editing.md`) and the text model (`text-model.md`). What Notepad does,
which it copies, is in `docs/notepad-reference.md`, "Moving and scrolling the view" and "Keys and
editing".

## Who owns what

| Part | Owns |
| --- | --- |
| `Editor` (Core) | the text, the caret, the selection, the undo step; every move that does not depend on the screen |
| `EditorView` (Core) | what is on the screen: the top line, the horizontal offset, the rows and where everything is, in device pixels; Up, Down, Page Up, Page Down, hit testing, scrolling |
| `RowLayout` (Core) | where the characters of one row stand |
| `ITextMeasurer` (Core), `WpfTextMeasurer` (App) | the widths and the line height of one font at one size, zoom and scaling |
| `TextArea` (App) | the drawing, the caret's blinking, and which key or gesture is which move or edit |
| `TextAreaHost` (App) | the two scroll bars, which show and move the view's two `ScrollRange`s |

A key ends in `EditorView.EnsureCaretVisible`, which the view's own moves call themselves and
`TextArea.Press` calls after an editor's; Select All, Copy and the keys that only scroll do not.
Whoever loads another text into the editor calls it too: the view keeps its top line until then.

## Pixels

Core counts in whole device pixels, as GDI does; `TextArea` divides by `PixelsPerDip` when it
draws and multiplies when it takes a point. A font's size is rounded to whole pixels first
(`PixelSizeOf`, R-006). An x inside a row is an `int`, since a row holds at most 4,096
characters; the horizontal offset is a `long`.

The line height and the baseline are GDI's (`GetTextMetrics`), not WPF's: the two differ in some
fonts, as below. Each stretch of text is drawn so that its baseline falls on GDI's, also when
WPF took its characters from another font.

## Simple and complex characters

A row is cut into segments (`RowSegment`): a run of simple characters, a complex run, or a tab.

- A **simple** character is one glyph that neither combines nor reorders, so a run is as wide as
  the sum of its characters, each measured once and kept. `CharClass.IsSimple` lists the ranges.
  Two kinds that look simple are not: the spacing accents `` ` ``, `¨` and `´`, which fonts
  compose with Greek letters and with each other (12 px off for `¨´Ψ` in Consolas at 150 %), and
  Latin Extended-B but for the Romanian `Ș ș Ț ț`, which Courier New lacks and WPF's substitutes
  draw narrower side by side.
- A **complex** run is shaped and measured whole. It takes in a simple character that shares a
  text element with a complex one (`Attaches`, `JoinsNext`), so no caret stop falls inside an
  element. The words of a run are one run with the spaces, signs and numbers between them, up to
  the next simple letter or tab: the order of words written from right to left depends on it, and
  a row of words costs one measurement instead of one a word. A number after such a word belongs
  to the run too, as it stands left of the word. An emoji or another character that is not written
  so ends the run, unless such a word or a number follows it, or it is a letter with a
  right-to-left mark after it: it stands right of the word, where WPF would draw it left of it in
  one run.
- Every character has two edges, the **leading** one, where the caret before it stands, and the
  **trailing** one, on its other side: among words written from right to left the trailing edge of
  one is not the leading edge of the next. The selection goes by both (`ExtentOf`); a click goes
  to the nearer edge of the character under it (`IndexAt`), or of the nearest one where WPF left a
  pixel between two, and the caret at the end of a row is
  at the trailing edge of its last character. Characters drawn as one sign share its edges.
- A **tab** ends at the next multiple of `TabStopWidth` from the row's origin (R-041).

Each segment is measured and drawn on its own, so the characters drawn are always where Core has
them, whatever stands beside a segment. `WpfTextMeasurer` tests a new font with a probe text, and
a font in which the widths do not add up has no simple characters at all: slower, never wrong.
WPF was once seen to give another width the first time it measured a character (`…` in Comic
Sans MS at 150 %, 15 px and then 13 px, in one run of many), so a width counts only when two
measurements in a row agree.

`WpfTextMeasurer.MeasureComplex` reads the edges from the line's glyph runs; the characters of one
sign share its edges, where WPF's `GetDistanceFromCharacterHit` gives each a share of it. It asks
WPF where each glyph run starts, as adding up the widths of the runs before drifts a pixel now and
then at 175, 225 and 350 %, and where a run of an even level ends among right-to-left words, since
a run of another font reports an even level whichever way it goes. Asking for each character
instead would cost 200 to 480 ms for 4,000 characters, as every question walks the line; asking
for each run costs 40 to 75 ms there (ADR 0051), since each question still walks the line, and more where
the runs are short: 200 ms for a row of emoji, 370 to 440 for single letters and spaces, and 750
to 820 for right-to-left letters each followed by a digit, whose runs of an even level cost two
questions each.

`PlainLineFormatter` turns kerning, ligatures and contextual forms off, and replaces what would
end WPF's line or show nothing: a NUL is drawn as a space (R-074), another control character as
the box U+25A1, which Consolas has, a soft hyphen as a hyphen, and those Notepad gives no width as
a zero-width space.

## The view

`TopOffset` is the start of a line. After an edit the view keeps the number of its top line, or,
while the scan has not counted that far, the line at the same place in the text. Rows are read
when they are asked for and dropped when the text or the top changes; their layouts are kept by
their text (up to 256 Ki characters), so an edit lays out only the row it changed, and `TextArea`
keeps the visual of each layout, so it draws only that row.

`RowOfCaret` gives the caret's row from the top, with -1 and `RowsPerPage` for the rows just
outside, and one further for any line beyond them. Up, Down, Page Up, Page Down, a click and a
drag all limit themselves to -1 to `RowsPerPage`: that one rule gives every case measured in
Notepad with the caret out of the view. No column is remembered between two presses of Down.

The last top (`LastTop`) is found by walking back from the text's end, which needs no scan. The
vertical range is in lines once the scan knows their number, and by place in the text until then
(R-053); `TextArea` follows the scan (`FileText.Progress`) and refreshes the bars.

The horizontal range needs the longest line:

- In a text of up to 1 Mi positions every line is measured again after each edit
  (`LineWidths`), a complex character counting as an average one until its row is shown, and an
  ideograph or a Hangul syllable as the first of them: WPF takes about 0.5 ms to measure a
  character for the first time, and a text can hold thousands of these.
- In a longer text it is the widest row shown so far, so the range grows as the user scrolls,
  which Notepad's does not.
- It never ends before the place the view is at, so deleting at the end of the longest line does
  not move the text.

A line of more than 4,096 characters is laid out from its start alone, and the caret past them
is drawn at their end, until stage 06.

## Drawing

`TextArea.ArrangeOverride` brings everything up to date in the layout pass a change asks for:
the rows (one visual each, cut at the margins), over them the selection with its text drawn again
in the selection's colour and cut to its rectangles, and over both the caret, whose opacity
blinks. Every colour comes in through a `DynamicResource` key of `ThemeKeys`;
`AppColoursTests` finds a colour written anywhere but in `Themes/Palettes/`. The palette
`Light.xaml` takes Windows' system colours. Its brushes follow them, so they cannot be frozen, and
WPF draws text three to five times as slowly with such a brush: `DrawText` takes a frozen copy,
and a brush that changes in place has the rows drawn again (`Forget`).

A double click's word is kept for the drag that follows it, and forgotten when the text changes:
its place in the new text may be another word, or past the end.

Text comes as `TextInput`, already made by the keyboard layout (R-042); keys are taken by virtual
key, and never with Alt, since AltGr is Ctrl and Alt. WPF repeats a mouse move when the layout
changes under a still mouse, so a drag ignores a move to the same pixel: else it would scroll by
itself.

## Where it differs from Notepad

Known on 2026-12-20, for stage 19 to settle:

- Control characters show as boxes 8 px wide in Consolas 11, not 4 px, and U+0002, U+000C and
  U+2028 as the same box.
- Characters the font lacks can come from another font than Notepad takes: the row `中文 かな`
  differed, at the same x to within a pixel.
- The caret has the text's colour; Notepad's inverts what is under it, which shows where it
  stands on the end of a selection.

A departure, not for stage 19 (ADR 0052): in right-to-left text WPF's order is not always that
of Windows, as a closing parenthesis between a right-to-left word and a Latin one, a digit right
before such a word, or two emoji side by side between two of them.

## What was measured (2026-12-20, reference machine)

- WPF against GDI, 346 Latin, Greek and Cyrillic characters in Consolas, Courier New, Arial,
  Segoe UI, Times New Roman, Calibri and Lucida Console, 8 to 36 pt at 100 to 200 %: no advance
  differs. WPF's line is higher than GDI's in two of them: by up to 3 px in Arial (at 100 %, from
  12 pt) and up to 4 px in Times New Roman (from 9 pt). In the other five it is the same at every
  size.
- Widths that add up: 6,000 random texts over all the simple ranges in each of 12 fonts at 100
  and 150 %: none failed but for the `…` above.
- Beside Notepad, seven rows in Consolas 11 with Latin, Greek, Cyrillic, tabs, quotation marks
  and box drawing: six identical to the pixel, ClearType included; the seventh is the one above.
- Page Down in a control laid out and never shown, the median for lines of 80 and of 200
  characters: English 3 and 7 ms, Chinese 19 and 69, Thai 29 and 48, Korean 35 and 90, Hebrew 76
  and 213, Arabic 112 and 181, Hindi 116 and 223. Nearly all of it is WPF's: a line whose
  characters come from another font is a glyph run a word, formatted once to measure it (not for
  simple characters) and once to draw it.
- A key typed at the end of a line of 1,000 and of 4,000 characters, drawn: English 0.6 and 2.4
  ms, Thai 6 and 18, Hebrew 19 and 123, Arabic 20 and 90, Hindi 23 and 101. The line is formatted
  twice, to measure and to draw it.
- Order on the screen against Windows' Uniscribe, 10,000 random rows a kind of Hebrew or Arabic
  with digits, signs and Latin letters: the rows that differ, about a fifth, are those WPF itself
  orders otherwise. With emoji 242 differ, against 1,719 for WPF's order of the whole row.
- 60 rows of 200 characters formatted and drawn: median 4.6 ms in Consolas 11, 10.2 ms in
  Arial 11; one row 0.07 ms; 60 rows formatted before, 1.1 ms.
- A key with all the view gives after it (rows, caret, selection, both ranges), in a view of 55
  rows, the drawing not counted: in 1 MiB, median up to 6.2 ms and at worst 10.9 ms, most of it
  the longest line; in 50 MiB up to 0.7 ms and 1.2 ms; in 300 MiB, read from the disk, up to
  2.9 ms and 6.5 ms.
