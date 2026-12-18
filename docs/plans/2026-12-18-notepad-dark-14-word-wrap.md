# 2026-12-18 Notepad Dark, stage 14: Word Wrap

Branch: `feature/Add-Word-Wrap`. Needs: 13. Closes: R-011, R-043, R-057.
Read first: R-011, R-043, R-057; stage 01's fact 18 (what `Ln` and `Col` count, where a line
breaks) and fact 4 (the scroll bars with Word Wrap on); `docs/design/text-area.md`.

## Goal

Format > Word Wrap wraps the text at the text area's width as Notepad does, for a text of up
to the size R-057 names, and refuses above it with string 15.

## Measure first

On two texts of 67,108,864 characters made in the scratch folder (lines of 78 characters; one
single line), with Consolas 11 and with Arial 11, at a width of 80 characters:

1. The time to count every line's rows, and the memory the counts take.
2. The time to wrap again after the width changes by one character.
3. The time from the command to the first wrapped page on screen.

Put the figures to the owner with a recommendation: R-057's 64 Mi stands if turning Word Wrap
on shows the page within 1 s and finishes counting within 5 s in the background, under 400 MB
of private memory; otherwise the largest size that does. A changed figure changes R-057's row
and ADR 0042's line, by the owner's answer (ADR 0024 says how an accepted record changes).

## Design

Core, `NotepadDark10.Core.Layout`:

- `LineWrapper`: cuts one line into rows at a width, walking it with stage 06's
  `LineMeasurer`, so a long line is never decoded whole. Where a row ends is fact 18's rule
  (after the spaces that follow a word; inside a word longer than the width, before the
  character that does not fit; a row holds at least one character).
- `RowIndex`: the number of rows of every line, in chunks of 1,024 lines with their totals;
  it answers total rows, the line and row-in-line of a row number, and the first row of a
  line; it takes a changed count for one line and inserted or removed lines. For a line of
  more than 256 rows it also keeps the offset of every 256th row, so a row far along a long
  line is found without wrapping the line from its start.
- Building it: the visible page is wrapped at once; the counts of the whole text come from a
  worker and replace an estimate (one row a line) as they arrive, the vertical bar following.
  A change of width, font or zoom starts it again; while the window is being resized only the
  visible page is wrapped until the resize rests.
- `EditorView` with wrap on: the vertical unit is the row. Up, Down and the page keys move by
  rows; Home and End go to the row's ends; the caret at a break remembers which row it is on
  (the end of one or the start of the next). The horizontal offset stays 0 and its bar is
  hidden (fact 4). An edit wraps its line again and updates the index.
- `Ln` and `Col` count as fact 18 measured.

Core, `NotepadDark10.Core.Shell`:

- `WindowModel`: the Word Wrap command and its check mark; Go To is grey while it is on
  (R-011). The setting is saved (R-050).
- The limit (R-057), on the text's length in UTF-16 code units, which waits for the scan when
  it is not known yet: turning Word Wrap on above it shows string 15 and leaves it off; a file
  opened above it while the setting is on shows unwrapped, the menu unchecked, the setting
  left on; an edit that takes a wrapped text above it turns the wrap off and shows string 15.

App: `TextAreaHost` hides and shows the horizontal bar; nothing else is new.

## Steps

1. `docs/validation.json`: V-007, the two texts above: the first wrapped page within 1 s of
   the command and the counts complete within 5 s (or the owner's figures), `null` for now.
2. Core tests first, red, with the fake measurer: `R043_` R-043's example (`word ` written 40
   times at 80 characters is 3 rows); each rule of fact 18; a tab at a row's end; a word
   longer than the width; `RowIndex` against a naive list under seeded random edits and width
   changes; a row found far along a 10 MiB line; Up, Down, Home and End on a wrapped line and
   the caret on either side of a break; `Ln` and `Col`; `R011_` the whole table again with
   Word Wrap on and off; `R057_` the three cases, with a fake length in place of 64 Mi
   characters, and R-057's example.
3. In-process UI tests, red: a wrapped page drawn where `RowLayout` says; the horizontal bar
   gone; a narrower window wraps again.
4. The code.
5. `Category=Desktop`: Alt+O, W on a long paragraph: the row count seen through the caret's
   moves; Go To grey in the Edit menu; the setting kept across a restart.
6. Run V-007; paste; record. `docs/design/text-area.md`: wrap, the index and its rebuild.
   `README.md`, `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- V-001 to V-007 within their limits, pasted.
- By hand, beside Notepad at the same width, the same paragraph: the rows break at the same
  characters; resize both; say what differs.
- The three requirements set to `implemented`, R-057 with the figure the owner confirmed.

## What deviated

(filled at wrap-up)
