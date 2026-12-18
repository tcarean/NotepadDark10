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

(filled at wrap-up)
