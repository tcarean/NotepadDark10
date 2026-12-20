# 0051. Text is placed where WPF draws it, asking WPF once a glyph run

Date: 2026-12-21
Status: accepted 2026-12-21

## Context

A run of characters that are not simple (`docs/design/text-area.md`) is formatted by WPF as one
line, and the layout needs the edges of each character: where the caret stands, what a selection
covers, where a click goes. WPF answers a question about one place (`GetDistanceFromCharacterHit`)
by walking the line, so asking about each character costs 200 to 480 ms for a row of 4,000
characters. A line's glyph runs give each sign's width without a question, but not where each run
starts. The code review of stage 05 measured two ways to find that, on 2026-12-20 and 2026-12-21:

- Adding up the widths of the runs before it asks WPF nothing, and in a row of right-to-left words
  a question only where the direction changes. But at 175, 225 and 350 % scaling WPF now and then
  draws a run a pixel away from that sum, and the error carries on along the row. In a 1,000-character
  Arabic row at 350 %, 650 of 999 characters were a pixel or more off, and a click at the left end of
  a long Arabic row could put the caret at its right end.
- Asking WPF where each run starts, and among right-to-left words where a run of an even level ends,
  gives where WPF draws the text. It costs 40 to 75 ms for a 4,000-character row of words, 200 for
  a row of emoji, and 750 to 820 for right-to-left letters each followed by a digit.

The test of how many questions WPF is asked, added in the review's third round, bounded them at a
tenth of the words; asking once a run needs half the characters. The owner chose exact places, in
chat on 2026-12-21.

## Decision

`WpfTextMeasurer.MeasureComplex` asks WPF where each glyph run starts, and among right-to-left words
where a run of an even level ends; it never adds up the widths of runs to place the next one. The
test `ALongRow_IsMeasuredWithoutAskingWpfForEachCharacter` bounds the questions below half the
characters of the row, which still fails when each character is asked about, and
`ALongRow_HasTheEdgesWpfDrawsItWith` checks the edges at 175, 225 and 350 %.

## Alternatives rejected

- **Adding up the widths of the runs.** Faster, but wrong by a pixel or more at three common display
  scalings, and the caret, the selection and clicks would follow the wrong places.
- **One `GetTextBounds` for the whole line.** It walks the line too, and measured slower than a
  question a run: 84 to 206 ms for 4,000 characters, 410 for a row of emoji.
- **Reading the run origins from a drawing of the line.** The drawn glyph runs could not be paired
  with the line's runs in many short rows, which would still have to be asked about.

## Consequences

- A key in a row of up to 1,000 characters takes at most about 32 ms in the scripts measured; rows
  of 4,000 characters take about 100 ms in Hebrew, Arabic and Hindi, and rows of many short runs up
  to 820 ms. Stage 06, which lays out only what is on the screen of a long line, may make them faster.
- A character that falls on a half pixel can still round to the other side of it; the test allows
  that for 1 % of the characters.
