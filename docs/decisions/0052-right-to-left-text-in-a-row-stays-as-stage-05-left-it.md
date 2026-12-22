# 0052. Right-to-left text in a row stays as stage 05 left it

Date: 2026-12-21
Status: accepted 2026-12-21; the list of departures superseded by 0054
Supersedes: 0050 in part (the list of departures)

## Context

ADR 0042 left out Notepad's right-to-left reading order, its Unicode control characters and inline
input method composition, since the program's own text area would need its own bidirectional layout
for features the owner does not use. It said nothing of Hebrew or Arabic words inside a row written
from left to right, which any file can hold. The code review of stage 05 treated their places as
defects: a number or an emoji drawn on the wrong side of such a word, the caret at the far end of
the row, a click landing on another character. They were fixed and checked against Windows' own
layout, in five of the review's six rounds, without the owner being asked whether that work was
wanted. What is left differs from Windows where WPF's own order does
(`docs/design/text-area.md`, "Where it differs from Notepad"). Asked on 2026-12-21, the owner
chose to keep the code as it is and to do no more on such text, in chat.

## Decision

Right-to-left text inside a row is shown as stage 05 left it: in the order WPF gives it, with the
run rules of `RowLayout` for numbers, emoji and U+200F, and the caret, the selection and clicks
where WPF draws each character. No further work goes into matching Windows' order. A difference
in the order of such text, or in where its caret stands, is a departure from Notepad and not a
bug, added to the lists of ADR 0042, ADR 0045, ADR 0047, ADR 0049 and ADR 0050, which otherwise
stay as they are. What must still hold for any text, right-to-left included: the program does not
crash, the text is not changed, and the caret, the selection and a click follow what is drawn.

## Alternatives rejected

- **Removing the run rules and keeping WPF's order of the whole run.** Less code, but another round
  of changes and reviews, for an order that differs from Windows in more rows, emoji among them.
- **Going on until the order is Windows' in every row.** It would need the program's own
  bidirectional layout, which ADR 0042 left out.

## Consequences

- A review does not report a difference from Windows' order of right-to-left text as a defect;
  a crash, a changed text, or a caret, a selection or a click away from what is drawn still is.
- Stage 19 does not settle these differences: the item stays in the design note's list as a
  departure.
- The code that places such text stays tested, by `RowLayoutTests` and `TextMetricsTests`, and
  changes like any other code.
