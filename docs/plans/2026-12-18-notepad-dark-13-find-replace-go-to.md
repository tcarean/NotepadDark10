# 2026-12-18 Notepad Dark, stage 13: Find, Replace and Go To

Branch: `feature/Add-Find-Replace-and-Go-To`. Needs: 12. Closes: R-035, R-036, R-037, R-038,
R-046; builds toward R-006, R-015 and R-055.
Read first: R-035 to R-038, R-046, R-055; in `docs/notepad-reference.md`: the templates "Go To
Line", "Find", "Replace", "Find, Replace and Go To", "Status bar" and stage 01's facts 14 to
17; `docs/design/text-model.md`, `docs/design/window-model.md`, `docs/design/app-windows.md`.

## Goal

Find, Find Next, Find Previous, Replace and Go To work as Notepad's, in dialogs the program
draws from the reference's templates, and they stay quick on a 1 GiB text.

## Measure first

1. In Notepad, what stage 01 did not need: what a letter typed into `Line number` shows;
   whether Replace opens while Find is open and what happens to Find; whether the dialog moves
   when it covers the match; what Enter and Esc do in each dialog; what Find Next, Find
   Previous, Replace and Replace All do with a search text the comparison ignores whole (a
   lone soft hyphen).
2. On `big-1g.txt`, with the search below: `zzz` not found (R-055's 5 s) and the 1,000,000
   `needle` replaced (20 s), warm, without and with Match case. If the plain way (decode a
   window, search it) misses a figure, try searching the raw bytes for the encoded text when
   Match case is on or the text has no letters, and say what was gained.

## Design

Core, `NotepadDark10.Core.Search`:

- `SearchQuery`: the text and Match case. Without Match case two characters match as stage 01's
  fact 15 measured (ordinal, case ignored, is expected).
- `TextSearcher.FindNext(document, from, query, direction, wrapAround, cancel)`: decodes the
  document window by window (up to 1,048,576 code units, consecutive windows overlapping by
  the text's length less one), searches each with the span search of the framework, and turns
  a hit's index in the window into a document position by walking the window's bytes with the
  codec from the last position turned, never by encoding the characters back (an invalid
  sequence decodes to one U+FFFD and is longer in the file). Up searches the windows backward.
  With Wrap around it goes on from the other end to where it started.
- `TextSearcher.ReplaceAll(document, query, replacement, range)`: one pass, in the range fact
  16 measured; it appends the replacement to the add buffer once and builds the new tree with
  `PieceTree.FromPieces` from slices of the old pieces and that one piece, repeated. It
  returns the tree and the count; `Editor.ReplaceAll` makes it one edit with one undo step
  (R-037).

Core, `NotepadDark10.Core.Shell`:

- `FindState`: the Find text, the Replace text, Match case, Wrap around, the direction; from
  the settings and back into them (R-050).
- `WindowModel`: `Find`, `Replace` and `GoTo` ask `IDialogs` to show their dialog;
  `FindNext(direction)` searches from the selection's end going down, its start going up,
  selects the hit and brings it into view, or shows string 6; with no search text yet it opens
  Find (R-036). `ReplaceOne`: when the selection is a match, replaces it; then finds the next.
  `ReplaceAllMatches`. `GoToLine(text)`: empty and 0 as fact 17 measured; a number past the
  last line shows string 31 under the caption of string 30 and leaves the dialog open (R-038).
  A search in a document over 16 MiB runs on the runner, the model busy and the window live
  (R-055); Go To waits the same way for the scan to know the line.
- `IDialogs`: `ShowFind`, `ShowReplace`, `ShowGoTo`; later stages add theirs.

App:

- `Controls/DluCanvas`: a panel whose children carry a rectangle in dialog units; it turns
  them into pixels as Windows does (`MulDiv` by the font's base units, edge by edge), for the
  two dialog fonts of the reference. A test checks it on the reference's own example (the Go
  To Line client area: 166 x 60 DLU is 249 x 98 px).
- `FindWindow` and `ReplaceWindow`: `ThemedWindow`s, modeless, owned by the main window and
  above it, laid out from the templates with the hidden controls left out as fact 14 measured,
  prefilled as it measured, the buttons enabled only with a search text. `GoToWindow`: modal,
  `Line number` holding the caret's line and taking digits only.
- Templates for `TextBox`, `CheckBox`, `RadioButton`, `GroupBox` and a label whose access key
  moves the focus to its box, in `Themes/Controls/`; their Light colours from fact 7.
- `DialogService` implements `IDialogs`.

## Steps

1. `docs/validation.json`: V-005 (`zzz` in `big-1g.txt` ends within 5 s) and V-006 (Replace
   All of `needle`: 1,000,000 replaced within 20 s), figures `null`.
2. Core tests first, red: `R035_` R-035's example, step by step, with and without Wrap around,
   up and down; `R036_` F3 and Shift+F3 after `Alpha` without Match case, and with no search
   yet; `R037_` R-037's example, its Undo, Replace on a matching and on a non-matching
   selection; `R038_` R-038's example, the message's caption, 0 and empty; `R046_` string 55
   after a Find Next that wrapped and string 54 after a Find Previous that did, in the status
   bar's first part, kept while typing and cleared by the next search that does not wrap,
   as the reference's "Status bar" says; the pairs of fact
   15; a hit across two pieces, across two windows, after a multi-byte character, after an
   invalid sequence, in UTF-16 BE; `ReplaceAll` against a naive string on seeded random texts,
   with the summaries of the new tree checked; the busy state during a long search.
3. In-process UI tests, red: `R006_` Find, Replace and Go To Line within 2 px of their
   fixtures, in Light; their access keys, tab order, default and cancel buttons; in Slate, the
   Find dialog's background `#242F3D`, its box `#1B2430` with a `#77818D` border (R-015's
   example).
4. The code.
5. `Category=Desktop`: Ctrl+F, `alpha`, Enter three times, the box reads `Cannot find "alpha"`
   (R-035); the main window takes a typed character while Find is open; Ctrl+H, Replace All;
   Ctrl+G, 5, the box's caption (R-003); changing the theme with Find open recolours it.
6. Run V-005 and V-006; paste; record.
7. `docs/design/search.md` with its row; `docs/design/app-windows.md`: `DluCanvas` and the
   modeless dialogs. `README.md`, `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- V-001 to V-006 within their limits, pasted.
- By hand, beside Notepad: the three dialogs side by side in Light; Find in two dark themes.
- The five requirements set to `implemented`.

## What deviated

(filled at wrap-up)
