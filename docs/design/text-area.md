# The text area

**Covers:** `src/NotepadDark10.Core/Layout/`, `src/NotepadDark10.App/Controls/TextArea.cs`,
`src/NotepadDark10.App/Controls/TextAreaHost.xaml`, `src/NotepadDark10.App/Controls/TextAreaHost.xaml.cs`,
`src/NotepadDark10.App/Controls/PlainLineFormatter.cs`, `src/NotepadDark10.App/Controls/WpfTextMeasurer.cs`,
`src/NotepadDark10.App/Interop/Gdi32.cs`, `src/NotepadDark10.App/Services/WpfClipboard.cs`,
`src/NotepadDark10.App/Themes/Palettes/` and `src/NotepadDark10.App/Themes/ThemeKeys.cs`.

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
| `TextAreaHost` (App) | the two scroll bars, which show and move the view's two `ScrollRange`s, and what UI Automation sees of the text area: a document named `Text Editor`, as Notepad's |

In the main window the view is the window model's (`window-model.md`): `TextArea.Attach` takes it
and lays it out in the text area's own font from then on, and the window sets the zoom
(`SetZoom`). The window takes the accelerators before the text area sees a key, so its own Ctrl+A,
C, V, X and Z serve a text area hosted alone, as the tests host it.

A key ends in a scroll to the caret: the view's own moves do it themselves, and `TextArea.Press`
calls `EditorView.EnsureCaretVisible` after an editor's; Select All, Copy and the keys that only
scroll do not.
Whoever loads another text into the editor calls it too: the view keeps its top line until then.

Three things the text area leaves to the window (`window-model.md`, "The files"): it says that an edit
or a copy was refused as over a limit (`EditRefused`), and that the text could not be read from its file
(`ReadFailed`), and it takes no key, character or press of the mouse while `TakesInput` is false, as
a large file is saved; the wheel and the scroll bars go on. A layout pass that cannot read the file
keeps what was drawn before, and `ReadFailed` comes after the pass, once until a pass can read again.

## Pixels

Core counts in whole device pixels, as GDI does; `TextArea` divides by `PixelsPerDip` when it
draws and multiplies when it takes a point. A font's size is rounded to whole pixels first
(`PixelSizeOf`, R-006). An x inside a row's layout is an `int`, since a layout holds a line of at
most 8,192 positions or a stretch of a long line a few pages wide; the x of a layout's origin
along its line (`ViewRow.LayoutX`) and the horizontal offset are `long`s. `TextArea` places a row
at the difference of the two, found in whole pixels before it becomes one of WPF's units, so that
a row 800,000,000 px along its line is drawn as sharply as at its start.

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

By the time the view hears of an edit the editor has the new text, so `OnEditorChanged` goes on with it
whatever of a held file cannot be read then (R-078): it lets go of the old text before its first read,
forgets the long lines when it cannot tell what became of them, and, when it can find the top neither by
its line's number nor by its place, stays where it is if the edit came after that line's start, else goes
to the text's start. It tells nobody: the next layout pass or key that needs the missing part does.

`RowOfCaret` gives the caret's row from the top, with -1 and `RowsPerPage` for the rows just
outside, and one further for any line beyond them. Up, Down, Page Up, Page Down, a click and a
drag all limit themselves to -1 to `RowsPerPage`: that one rule gives every case measured in
Notepad with the caret out of the view. No column is remembered between two presses of Down.

The last top (`LastTop`) is found by walking back from the text's end, which needs no scan. The
vertical range is in lines once the scan knows their number, and by place in the text until then
(R-053); `TextArea` follows the scan (`FileText.Progress`) and refreshes the bars.

The horizontal range needs the longest line:

- In a text of up to 1 Mi positions every line is measured whole again after each edit
  (`LineWidths`), a complex character counting as an average one until its row is shown, and an
  ideograph or a Hangul syllable as the first of them: WPF takes about 0.5 ms to measure a
  character for the first time, and a text can hold thousands of these.
- In a longer text it is the widest of: the short rows shown so far, which it does not forget
  while the text is the same one; every long line as it was last mapped; and the file's longest
  line, which the scan counts in characters (`FileText.LongestLine`, read each time, as the scan
  goes on), times the average width. That last is the file's, not the text's: an edit that cuts
  the file's longest line leaves the range as long until the text is read anew, by opening the
  file again or by a save of a text over 256 MiB or opened from such a file. A long line shown and not mapped yet counts its characters
  times the average width, or its positions until the scan has counted it.
- It never ends before the place the view is at, so deleting at the end of the longest line does
  not move the text.

## Long lines

A line of more than 8,192 positions (`EditorView.LongLinePositions`) is long: it is laid out only
around what is shown, and found along by walking it. A shorter line is laid out whole.

`LineMeasurer` walks a line in chunks of 64 KiB of positions and adds up where its characters
stand, as a layout would place them, in spans. Plain ASCII (`PlainAscii`: from the space to the
tilde but the grave accent) in a font that gives all of it one width: a chunk that holds nothing
else, in a file in UTF-8 or an ANSI code page or in typed text, is counted from its raw bytes or
code units without being decoded (`DocumentReader.CountLeading`), its count times the width;
elsewhere such a run is counted the same in the decoded chunk, or added up from a table of their
widths in a font of several; another simple character by its width; a tab to its stop; and anything else in a run shaped
together that ends before the next simple character, tab or white space, or once it holds 1,024
code units, but never inside a text element (`RowLayout.EndOfCappedComplex`). A long line's
stretch is laid out by `RowLayout` with the same runs (`cappedRuns`) and with its origin's x for
the tab stops, so the walk and the layout place every character alike; `LineMeasurerTests`
holds the walk to the layout of the whole line. Whether a character is simple can depend on the
ones after it, so no span starts in the last 32 code units of a chunk, and a run that may go on
past the chunk is read again with the next one. A chunk also ends before 1,024 code units of runs
shaped together, so that the places of such text are close: WPF takes 20 ms and more for 1,000
of them.

Each chunk starts at a place (`LinePlace`: position, code units and x from the line's start) where
a walk can start again. `LongLineMap` keeps them, and the line's end, its length and width, with
positions from the line's start, so an edit before the line leaves it as it is.

`EditorView` keeps a `LongLine` for each long line met, by its start: its end, which the index gives
or one read along it finds, once; its map, or the places known of it; its width when last mapped.

- A row of a long line holds the stretch from a page left of the view to a page right of it
  (`LongRow`). The stretches of the rows shown are kept while they cover the view and no edit
  touches their line (`stretches`), so a key lays out its own row alone.
- A position or an x along it (`Find`) is found by a walk from the nearest place kept: without a
  whole map, two chunks at most, whose places are kept, and make the map when the walk comes to
  the line's end; further on the map is made. The caret's
  x, a click, Up and Down and the selection all go so, and the caret's column comes from a place
  and `CountChars`. The caret's x comes from the layout of the run it is in, never from where the
  walk says the run begins: before a word written from right to left the caret is at its right.
- The map of a line of up to 1 MiB is made on the UI thread, unless the walk has shaped 3,072 code
  units (`ShapeHereLimit`) and has more to shape: such a line (`IsSlow`) goes to the worker from
  there on, as WPF would hold the window for seconds. So does a line over 1 MiB. A simple
  character whose width was never measured (`ITextMeasurer.KnowsAdvance`) counts as 32 code units
  shaped (`LineMeasurer.FirstMeasureUnits`), as WPF takes as long to measure it: a line of thousands
  of ideographs or Hangul syllables not met yet goes to the worker too. Where a run shaped together
  ends is found without measuring the characters looked at (`RowLayout.IsSimpleHere`, which asks
  `ITextMeasurer.IsSimple`), so the walk's own step is the only one that measures, and counts.
  Those 3,072 reach from the last place an edit leaves to what the view shows. The rows of the view read together
  share as many again (`ShapeRowsLimit`), but for the caret's, which has its own: past it a line
  with more to shape waits for the worker's map, and plain text is walked on. A row left blank by
  a walk that had all it may shape is not walked again until its map comes or places are found
  further on (`BlankFrom`); one that had what the others left goes on from there when the rows are
  read again for a scroll, not at every key typed (`BlankAt`). The caret's row is read again as
  soon as a move has found the caret's place on it. The first map of a line scrolled
  past is given up, so that the workers come to those shown. They use half the processors at most
  (`Mappers`), so that the window and a file's scan have the others. The worker walks over the
  snapshot of the text, in a measurer of the font made there (`ITextMeasurer.ForOtherThreads`: WPF's
  formatter belongs to its thread, so `WpfTextMeasurer` gives one that takes the sizes and the
  widths measured so far and makes a formatter of its own only when it meets a character not
  measured yet), and posted back by `EditorView.Post`, which `TextArea` gives
  `Dispatcher.BeginInvoke`. The widths that measurer measured come back with the map, or alone
  when the map is given up, into the window's measurer of the same font
  (`ITextMeasurer.TakeWidths`), so the walks and rows there, and the workers started after they
  come, do not measure them again; the worker an edit starts as it gives a map up begins without
  them.
  Meanwhile the window stays live: the caret is not drawn, the scroll across to it waits and is
  done when the map comes, and so is a move by rows to a line that waits (`pendingRow`), but for
  its scroll down or up, which is done at once. The
  moves by rows pressed meanwhile are done after it, in turn (`movesAfter`), so they lead where
  they would without a worker, one to a posted callback, so that the window paints and takes input
  between them; a key held down presses no more of them while one waits (`IsMoveWaiting`). A
  scroll of the user's is done at once and stays: the caret still goes to the row that waits for
  it, and the moves not begun are given up, as they would scroll on. Any other move, an edit or
  `ForgetWaitingMoves` gives all that up, and the window calls that before a save. A row whose
  stretch needs the map is empty
  (`IsWaiting`) and is read when its own map comes, a click on it does nothing, and `TextArea`
  shows the wait cursor. It takes the maps in after the user's input (`DispatcherPriority.Background`). A map made for a line an edit has touched
  since, or in another font, is dropped; a line the worker could not read is not mapped again. A
  save that reads the text anew from the saved file forgets every map, as its positions are
  others (`TextEdit`, `docs/design/editing.md`), and a scroll that waited goes on in the new text.
- An edit before the line moves its start, one after it nothing. One inside it keeps the places
  more than 1,024 positions before the edit (`EditMargin`), as a place can depend on a text element
  that goes on after it, and the map is made again from the last of them at once, here or on the
  worker. What is on the screen never needs a place after the edit, so typing shows at once. An
  edit that takes or puts a line break, or takes the whole line, drops it.

## Drawing

`TextArea.ArrangeOverride` brings everything up to date in the layout pass a change asks for:
the rows (one visual each, cut at the margins), over them the selection with its text drawn again
in the selection's colour and cut to its rectangles, and over both the caret, whose opacity
blinks. Every colour comes in through a `DynamicResource` key of `ThemeKeys`;
`AppColoursTests` finds a colour written anywhere but in `Themes/Palettes/`. The palette
`Light.xaml` takes Windows' system colours, and where Windows' visual style draws the menus, the
status bar and the scroll bars in colours of its own, those (`window-model.md`). The brushes that
follow Windows' colours cannot be frozen, and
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

In a long line, runs shaped together end at white space and after 1,024 code units, so words
written from right to left are ordered word by word there, not as one run as in a shorter line,
and a number after such a word does not join it. A departure under ADR 0052, not for stage 19.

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

## What was measured for long lines (2026-12-21, reference machine)

The machine was shared with another session's builds and tests; the slower runs carry its load.

- A whole map of `one-line-100m.txt` (100 MiB of `a`, read into memory and indexed), five runs
  each: in Consolas 11 at 100 %, 0.026 to 0.033 s; in Arial 11, whose widths differ and are added
  up, 0.107 to 0.134 s; with a tab every 1,000 characters, 0.035 to 0.044 s and 0.100 to 0.170 s;
  with `é` every 100 characters, 0.108 to 0.156 s and 0.188 to 0.243 s (0.565 s the first time).
  Its places: 1,601 of 24 bytes, 38,424 bytes.
- The parts of End on that line, as first built: the editor's read to the line's end 24 to 28 ms;
  the map 25 to 50 ms once the process had run it a few times, but 100 to 250 ms the first times,
  which is what End meets. The framework's own scans (`SearchValues`, `Utf8.ToUtf16`) first run as
  precompiled or unoptimised code, and the JIT's optimised tier comes only after a quiet 100 ms:
  with the JIT's quick tier turned off for a run, the first map took 29 ms. Hence the plain chunks
  are counted from their raw units, by a scan written out with vectors and compiled optimised at
  once (`PlainAscii`, and the walk's own loop): the first map in a process then takes 20 to 40 ms
  and later ones 12 to 15 ms; and `DocumentReader.LineEnd` takes a long line's end from the index,
  0.2 to 0.9 ms.
- Text shaped together, in a view of 760 px, before the walk had a budget: End held the window 1.6 s
  in 200 KiB of JSON with Hebrew values and 5.5 s in 200 KiB of Arabic, and each key after it 1.0
  and 2.5 s. With it, in 160,000 characters of such JSON, 110,000 of Arabic and 33,500 of Arabic:
  End holds the window 43, 94 and 91 ms and the caret shows after 0.8, 2.4 and 1.1 s; a key takes
  14 to 64 ms at the line's end and 3 to 26 ms at its start. In 40 lines of 20,000 Arabic
  characters, 29 of them shown, on a machine other sessions loaded: End takes 63 to 110 ms and the
  caret shows after 0.5 to 0.8 s, no later step holds the window over 250 ms, and every row shows
  after 4.9 to 6.7 s; a key typed meanwhile, the workers on every core, takes 56 to 238 ms. Page
  Down held for 2 s there stops when it is let go.
- V-004, End until the caret is drawn and the column known: 0.028 to 0.066 s, the processor 35 to
  76 % busy. Making the test's bitmap after the first End of a process once took 140 ms, in the
  constructor of `RenderTargetBitmap`, which the program never uses: the bitmap is made after the
  clock.
- First measurements against shaping (2026-12-22), in Consolas 11 at 100 %, three runs each: 3,000
  ideographs never measured, 0.32 to 0.35 ms each; 3,000 Hangul syllables, 0.19 to 0.22 ms each;
  20 runs of 1,024 code units of Arabic letters with a space every sixth, 8.4 to 10.6 µs a code
  unit. An ideograph's first measurement costs as much as some 30 to 40 code units shaped, hence 32.
  Before it counted, End on a typed line of 100,000 ideographs of 3,000 kinds held the window 1.0
  to 4.5 s, and 0.33 to 2.2 s on one of Hangul syllables of 2,500, as a review measured. With it,
  in `TextAreaStage`, three runs each: End holds the window 46 to 64 ms and 13 to 68 ms, the caret
  shows after 1.0 to 1.9 s and 0.37 to 1.6 s, the draw after it takes 6 to 20 ms and a key at the
  line's end 4 to 35 ms. With an ideographic space after each of 50,000 ideographs, or 「 before
  each, the end of each one-character run once measured them uncounted: End held the window 1.7
  to 2.3 s, as the next review measured. Since the end of a run is found without measuring, End
  holds it 47 to 97 ms, and the caret shows after 2.7 to 5.4 s, the worker shaping 50,000 runs.
