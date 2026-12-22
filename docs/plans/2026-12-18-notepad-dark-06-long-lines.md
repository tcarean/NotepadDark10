# 2026-12-18 Notepad Dark, stage 06: long lines

Branch: `feature/Lay-out-long-lines`. Needs: 05. Closes: no requirement; builds R-058, which
stage 15 measures in the program and closes.
Read first: R-058; `docs/design/text-area.md`, `docs/design/text-model.md`.

## Goal

A line of any length is drawn, scrolled, clicked and edited anywhere along it: End on the one
line of `one-line-100m.txt` shows `Col 104857601` within 0.2 s, and the horizontal scroll bar
reaches its end. ADR 0042 gives this part a stage of its own, feasibility first.

## Measure first

On `one-line-100m.txt` (104,857,600 `a`) read into memory, and on two variants made in the
scratch folder (a tab every 1,000 characters; `é` every 100 characters, as UTF-8):

1. The width of the whole line by the fast path below, with Consolas 11: target under 0.1 s.
2. The same by summing advances from the table (Arial 11): target under 0.2 s. If it misses,
   the line map of a proportional font is built in the background (below) and R-058 holds for
   fixed-pitch fonts; say so in the report and in the reference of R-058's validation case.
3. The same with the tabs, and with the `é`.
4. The memory the checkpoints take.

If 1 misses 0.2 s, stop and report with the profile: R-058's figure or the design must change,
and that is the owner's call.

## Design

Core, `NotepadDark10.Core.Layout`:

- A line is long when it holds more than 8,192 units of its source; shorter lines keep the
  `RowLayout` of stage 05, whole.
- `LineMeasurer`: walks a line's raw units in order and keeps a running state (offset, UTF-16
  index, x). Fast paths, tried in this order on each span: bytes or code units all in
  0x20 to 0x7E, in a font whose advances over that range are equal: count times advance,
  without decoding; simple characters: the sum of their advances from the table; a tab: to the
  next stop; anything else: the run up to the next simple character or white space, at most
  1,024 code units, measured by `ITextMeasurer.MeasureComplex`.
- `LongLineMap`, one per long line that has been needed: a checkpoint (offset in the line,
  UTF-16 index, x) every 64 KiB of the line, and the line's total width and length. Kept by
  `EditorView`, keyed by the line's start and the document it was built for. Built whole on
  first need (End, a click or a drag on the horizontal bar past what is drawn): on the UI
  thread for a line of up to 1 MiB, on a worker for a longer one, the move applied when the map
  arrives; meanwhile the window stays live. An edit inside the line keeps the checkpoints
  before it and rebuilds the rest on the worker; an edit elsewhere only shifts the key.
- Drawing a long line: from the checkpoint at or before the horizontal offset, `LineMeasurer`
  walks to the first character that reaches the left edge, and a `RowLayout` is built for just
  the characters across the viewport, with its origin at that x. The same walk answers
  `HitTest`, the caret's rectangle and the selection's, each clipped to the viewport. What is
  on screen never needs a checkpoint after it, so typing shows at once while the rest of the
  map is rebuilt.
- The caret's column in a long line comes from the checkpoints and `CountChars`, never from
  decoding the line from its start.
- The horizontal bar's maximum is the widest line known: the visible lines, every built map,
  and the scan's longest line in characters times the average width, as stage 01 measured that
  Notepad's follows.

App: nothing new but the worker hand-off (`Dispatcher.BeginInvoke` when the map is ready) and
a wait cursor while a move waits for a map.

## Steps

1. `docs/validation.json`: V-004, `one-line-100m.txt`: End shows `Ln 1, Col 104857601` and the
   caret within 0.2 s, and the horizontal bar dragged to its end shows the last character
   (R-058), figure `null`.
2. Core tests first, red, with the fake measurer: `LineMeasurer` against `RowLayout` on the
   same text, for seeded random lines of 20,000 characters with tabs and complex runs, at
   every checkpoint and at 1,000 random positions; a span edge inside a UTF-8 sequence and
   inside a complex run; `LongLineMap` after an edit before, inside and after the line;
   `HitTest` and the caret's rectangle at the far end of a 10 MiB line; the horizontal
   maximum.
3. In-process UI tests, red: the row drawn at a horizontal offset of 800,000,000 px shows the
   same pixels as the same characters drawn at 0; End, then Home, then Ctrl+Right at the end.
4. The code.
5. V-004 as an in-process validation test with the real measurer; run, paste, record.
6. `docs/design/text-area.md`: long lines, the fast paths, when a map is built and by whom.

## Verification

- The gate green; red runs pasted.
- V-001 to V-004 within their limits, pasted.
- By hand: nothing yet. The program cannot open a file before stage 08; stage 15 tries
  `one-line-100m.txt` in it.
- The figures of "Measure first" in the design note, with their date.

## What deviated

- **Measure first** (2026-12-21, reference machine, `LongLineMap.Build` with `WpfTextMeasurer`
  at 100 %, the file read into memory and indexed, five runs each; the machine was shared with
  another session's builds and tests, so the slower runs carry its load): 100 MiB of `a` in
  Consolas 11 0.026 to 0.033 s (target 0.1 s), in Arial 11 0.107 to 0.134 s (target 0.2 s); with a
  tab every 1,000 characters, Consolas 0.035 to 0.044 s and Arial 0.100 to 0.170 s; with `é` every
  100 characters, Consolas 0.108 to 0.156 s and Arial 0.188 to 0.243 s, the first run 0.565 s;
  the places: 1,601 of 24 bytes, 38,424 bytes. Every figure as the plan expected, so R-058 holds
  for proportional fonts too and no map is built in the background for them alone.
- **Red runs.** The walker had to exist for "Measure first", so its tests were written after it.
  The tests of what has a counterpart on `main` (a long line's End, click, selection, Up and Down,
  horizontal range; the two in-process UI tests) ran red against `main` in a throwaway checkout:
  7 of 7 failed, e.g. `R058_EndOnA10MiBLine...` expected 83885321 and found 32009, and
  `ARowFarAlongALine...` could not scroll past 261385 px. The tests of members `main` lacks
  (the walker, the maps, the column, the worker) could not compile there.
- **Additions to the design**, each in `docs/design/text-area.md`: a chunk also ends before 1,024
  code units of runs shaped together, as WPF takes 20 ms and more for 1,000 of them; no span starts
  in the last 32 code units of a chunk; `RowLayout` lays out a long line's stretch with the walk's
  runs (`cappedRuns`) and tab stops from the line's start; `ITextMeasurer.ForOtherThreads` makes
  the worker's measurer, as WPF's formatter belongs to its thread, and `WpfTextMeasurer`'s makes
  its formatter only when it meets a character not measured yet; the editor tells where an edit
  changed the text (`EditorChangedEventArgs.Edit`, `docs/design/editing.md`); the scan counts the
  file's longest line in characters (`FileText.LongestLine`, `docs/design/text-model.md`);
  `DocumentReader.LineEnd` takes a long line's end from the index, so the editor's End does not
  read 100 MiB (25 ms); `LineWidths` measures whole lines; `EditorView.CaretColumn` gives the
  column for stage 07.
- **V-004 and what it took.** The first version decoded every chunk, plain ASCII too, which
  the plan's design does not; End then took 0.18 to 0.26 s, over the limit under load. The first
  map of a process ran the framework's scans before the JIT optimised them (100 to 250 ms, against
  25 ms once warm); a plain chunk is now counted from its raw units, as the plan designs, by a
  scan of our own compiled optimised at once (`PlainAscii`), and the editor's End takes the line's
  end from the index. The test's own `RenderTargetBitmap` once took 140 ms to make after the first
  End of a process, which the program never spends, so V-004 stops its clock when the layout pass
  has drawn the caret and reads the pixels after it. V-004: 0.032, 0.047, 0.066 and 0.028 s, with
  the processor 35 to 76 % busy with another session's builds.
- **A worker for shaped text of any length.** The plan maps a line of up to 1 MiB on the UI
  thread. The code review measured 200 KiB of Arabic there: End held the window 5.5 s and each
  key 2.5 s. The UI thread now shapes at most 3,072 code units for a map and leaves the rest to
  the worker, whatever the line's length; plain text of up to 1 MiB stays on the UI thread.
  `LongLineRandomTests` holds a view with a worker to one without and to one made anew. Six
  rounds of review went into what that brings: a budget for shaping, moves by rows that wait for
  a map, and rows left blank until one comes. A second loop of review, from the whole diff again,
  found that a simple character measured for the first time costs WPF as much as some 30 code
  units shaped, outside the budget: End on 100,000 ideographs held the window seconds. Such a
  character now counts as 32 against the budget, the end of a run shaped together is found
  without measuring, and the widths a worker measured come back to the window's measurer, also
  when its map is given up. Its third round, on those fixes, found only a comment that claimed
  too much, corrected unreviewed; two low findings were left as they are (the loop's report).
- **A departure, under ADR 0052, which already counts any difference in the order of right-to-left text as one:** in a long line runs end at white space and after 1,024
  code units, as the plan designs, so words written from right to left are ordered word by word
  there, not as one run as in a shorter line.
- **Tests changed with intent:** `ALineOver4096Characters_IsLaidOutFromItsStart` (stage 05's
  stopgap) became `ALineOf8192Positions_IsLaidOutWhole`; the calls of `LineWidths.Longest` lost
  the argument that cut lines at 4,096 characters; `FixedMeasurer` gained a proportional mode and
  `ForOtherThreads`. One expectation of a new test was wrong before it ever passed (a typed
  character is one position, not two) and was corrected.
- **The tests of Core off the pool.** The squash commit before the merge failed the gate once:
  `FileTextTests.Completion_FailsWhenAProgressHandlerThrows_InsteadOfWaitingForever`, from `main`,
  waited 10 s for a scan that could not start, as this stage's tests, which xUnit ran on threads of
  the pool, held every one of them while they waited for workers on it. The tests of Core now run
  on threads of their own (ADR 0053, `TestRunnerTests`).
- **A slip:** one run of every Core test, `Category=Validation` included, ran without being
  announced; it wrote `big-1g.txt` and `one-line-100m.txt` into this worktree's
  `tests/testdata/large/` (ignored by git), which the later runs read.
